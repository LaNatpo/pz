using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zaliczenie
{
    public class ArenaBootstrap : MonoBehaviour
    {
        public static ArenaBootstrap Instance { get; private set; }

        const string DefaultBackgroundSpriteName = "IMG_1062";
        const string Level2BackgroundSpriteName = "IMG_1110";
        const int MaxLettersOnLevel = 10;

        static readonly string[] DecorNames =
        {
            "Bench",
            "Fence",
            "FenceLeftEmpty",
            "FenceRightEmpty",
            "Lamp",
            "Sign",
            "SignEmpty"
        };

        static int spawnedLettersCount;

        static string GetBackgroundSpriteName()
        {
            switch (LevelProgress.CurrentLevel)
            {
                case 2:
                    return Level2BackgroundSpriteName;
                default:
                    return DefaultBackgroundSpriteName;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartArena()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "MainMenu" || sceneName == "Level1" || sceneName == "lvl2" || sceneName == "lvl3")
                return;

            if (Object.FindAnyObjectByType<ArenaBootstrap>() != null)
                return;

            GameObject root = new GameObject("Arena");
            root.AddComponent<ArenaBootstrap>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LevelLayout.Completed = false;
            BuildWorld();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void RestartArena()
        {
            Time.timeScale = 1f;

            Transform oldLevel = transform.Find("Level");
            if (oldLevel == null)
            {
                GameObject foundLevel = GameObject.Find("Level");
                if (foundLevel != null)
                    DestroyImmediate(foundLevel);
            }
            else
            {
                DestroyImmediate(oldLevel.gameObject);
            }

            Player[] oldPlayers = Object.FindObjectsByType<Player>(FindObjectsSortMode.None);
            for (int i = 0; i < oldPlayers.Length; i++)
            {
                if (oldPlayers[i] != null)
                    DestroyImmediate(oldPlayers[i].gameObject);
            }

            Hud[] oldHuds = Object.FindObjectsByType<Hud>(FindObjectsSortMode.None);
            for (int i = 0; i < oldHuds.Length; i++)
            {
                if (oldHuds[i] != null)
                    DestroyImmediate(oldHuds[i].gameObject);
            }

            BuildWorld();
        }

        void BuildWorld()
        {
            spawnedLettersCount = 0;

            Physics2D.gravity = new Vector2(0f, -980f);
            int playerLayer = LayerMask.NameToLayer("Player");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (playerLayer >= 0 && enemyLayer >= 0)
            {
                Physics2D.IgnoreLayerCollision(playerLayer, playerLayer, true);
                Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);
                Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, false);
            }

            LevelConfig config = LevelConfig.ForLevel(LevelProgress.CurrentLevel);
            if (config.ScreenCount > 0)
                LevelLayout.ScreenCount = config.ScreenCount;

            Camera camera = PrepareCamera();
            LevelLayout.ScreenWidth = camera.orthographicSize * 2f * camera.aspect;
            LevelLayout.Completed = false;

            if (LetterBag.Instance == null)
                new GameObject("LetterBag").AddComponent<LetterBag>();
            else
                LetterBag.Instance.ResetBag();

            Transform level = new GameObject("Level").transform;
            BuildBackground(camera, level);

            for (int i = 0; i < LevelLayout.ScreenCount; i++)
                BuildScreen(level, i, config);

            BuildPlayer();
            BuildGoal(level);

            if (Object.FindAnyObjectByType<Hud>() == null)
                new GameObject("HUD").AddComponent<Hud>();

            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow != null)
            {
                follow.levelMinX = 0f;
                follow.levelMaxX = LevelLayout.Length;
                follow.ResetToStart();
            }
        }

        static void BuildScreen(Transform level, int index, LevelConfig config)
        {
            float width = LevelLayout.ScreenWidth;
            float x0 = index * width;
            int kind = config.KindFor(index);
            bool edge = index == 0 || index >= config.ScreenCount - 1;

            if (kind == 1)
            {
                float gap = LevelConfig.Range(index, 1, 85f, 125f);
                float leftMax = Mathf.Max(86f, width * 0.35f);
                float left = LevelConfig.Range(index, 2, 85f, leftMax);
                if (left + gap > width - 48f)
                {
                    gap = Mathf.Min(gap, width * 0.28f);
                    left = Mathf.Clamp(left, 48f, Mathf.Max(48f, width - gap - 48f));
                }

                float rightStart = left + gap;
                Floor(level, x0, left, config.Ground, config.Dirt);
                Floor(level, x0 + rightStart, Mathf.Max(0f, width - rightStart), config.Ground, config.Dirt);

                PlaceRole(
                    level,
                    config.EnemyAt(index, 1),
                    new Vector3(x0 + left + gap * 0.5f, 75f, 0f),
                    x0 + Mathf.Max(24f, left * 0.5f),
                    0f);

                if (LevelConfig.Passed(index, 3, 0.65f))
                    PlaceLetter(level, new Vector3(x0 + left + gap * 0.5f, 52f, 0f));

                if (!edge)
                {
                    PlaceDecorOnSpan(level, x0, left, index, 0);
                    PlaceDecorOnSpan(level, x0 + rightStart, width - rightStart, index, 1);
                }

                return;
            }

            if (kind == 3 || kind == 14 || kind == 16)
            {
                BuildGapScreen(level, index, config, kind, x0, width, edge);
                return;
            }

            Floor(level, x0, width, config.Ground, config.Dirt);

            if (kind == 2)
            {
                int count = 2 + LevelConfig.Mix(LevelProgress.CurrentLevel, index, 6) % 2;
                float startX = x0 + width * 0.42f;
                for (int i = 0; i < count; i++)
                    PlaceObstacle(level, new Vector3(startX + i * 32f, 0f, 0f), config.Obstacle);
                if (LevelConfig.Passed(index, 7, 0.7f))
                    PlaceLetter(level, new Vector3(startX + 32f, 68f, 0f));
            }
            else if (kind == 4)
            {
                PlaceRole(
                    level,
                    config.EnemyAt(index, 0),
                    new Vector3(x0 + width * 0.62f, 0f, 0f),
                    x0 + width * 0.62f,
                    0f);
                if (LevelConfig.Passed(index, 4, 0.5f))
                {
                    PlaceRole(
                        level,
                        config.EnemyAt(index, 1),
                        new Vector3(x0 + width * 0.5f, 82f, 0f),
                        x0 + width * 0.4f,
                        0f);
                }
            }
            else if (kind == 5)
            {
                PlaceBerry(level, new Vector3(x0 + width * 0.45f, 24f, 0f));
                PlaceObstacle(level, new Vector3(x0 + width * 0.72f, 0f, 0f), config.Obstacle);
            }
            else if (kind == 6)
            {
                PlaceTorch(level, new Vector3(x0 + 36f, 24f, 0f));
                Block(level, "step_platform", x0 + width * 0.52f, 48f, 72f, 10f, config.Platform);
                PlaceLetter(level, new Vector3(x0 + width * 0.52f, 76f, 0f));
            }
            else if (kind == 7)
            {
                float upperWidth = width * 0.68f;
                float upperCenterX = x0 + width * 0.56f;
                Block(level, "upper_floor", upperCenterX, 64f, upperWidth, 12f, config.Platform);
                Block(level, "deadend_wall", x0 + width * 0.86f, 30f, 16f, 60f, config.Dirt);
                PlaceRole(
                    level,
                    config.EnemyAt(index, 0),
                    new Vector3(x0 + width * 0.65f, 0f, 0f),
                    x0 + width * 0.65f,
                    0f);
                PlaceLetter(level, new Vector3(upperCenterX, 90f, 0f));
            }
            else if (kind == 8)
            {
                float upperWidth = width * 0.58f;
                float upperCenterX = x0 + width * 0.52f;
                Block(level, "upper_floor", upperCenterX, 64f, upperWidth, 12f, config.Platform);
                PlaceBerry(level, new Vector3(upperCenterX + 36f, 84f, 0f));
                PlaceLetter(level, new Vector3(upperCenterX - 24f, 90f, 0f));

                float startX = x0 + width * 0.36f;
                for (int i = 0; i < 3; i++)
                    PlaceObstacle(level, new Vector3(startX + i * 30f, 0f, 0f), config.Obstacle);
            }
            else if (kind == 9)
            {
                Block(level, "low_platform", x0 + width * 0.38f, 32f, 96f, 10f, config.Platform);
                PlaceLetter(level, new Vector3(x0 + width * 0.38f, 58f, 0f));
                PlaceRole(level, config.EnemyAt(index, 0), new Vector3(x0 + width * 0.7f, 70f, 0f), x0 + width * 0.72f, 0f);
            }
            else if (kind == 10)
            {
                float center = x0 + width * 0.58f;
                Block(level, "high_platform", center, 78f, width * 0.42f, 10f, config.Platform);
                PlaceLetter(level, new Vector3(center, 104f, 0f));
                PlaceObstacle(level, new Vector3(x0 + width * 0.28f, 0f, 0f), config.Obstacle);
                PlaceRole(level, config.EnemyAt(index, 0), new Vector3(center, 110f, 0f), x0 + width * 0.22f, 0f);
            }
            else if (kind == 11)
            {
                Block(level, "step_low", x0 + width * 0.3f, 28f, 70f, 10f, config.Platform);
                Block(level, "step_high", x0 + width * 0.62f, 58f, 78f, 10f, config.Platform);
                PlaceBerry(level, new Vector3(x0 + width * 0.3f, 52f, 0f));
                PlaceLetter(level, new Vector3(x0 + width * 0.62f, 84f, 0f));
            }
            else if (kind == 12)
            {
                PlaceBerry(level, new Vector3(x0 + width * 0.34f, 24f, 0f));
                PlaceObstacle(level, new Vector3(x0 + width * 0.55f, 0f, 0f), config.Obstacle);
                PlaceObstacle(level, new Vector3(x0 + width * 0.68f, 0f, 0f), config.Obstacle);
            }
            else if (kind == 13)
            {
                float center = x0 + width * 0.5f;
                Block(level, "heal_perch", center, 96f, width * 0.36f, 10f, config.Platform);
                PlaceBerry(level, new Vector3(center - 18f, 122f, 0f));
                PlaceLetter(level, new Vector3(center + 18f, 122f, 0f));
                PlaceObstacle(level, new Vector3(x0 + width * 0.24f, 0f, 0f), config.Obstacle);
                PlaceObstacle(level, new Vector3(x0 + width * 0.76f, 0f, 0f), config.Obstacle);
            }
            else if (kind == 15)
            {
                float upperCenterX = x0 + width * 0.48f;
                Block(level, "upper_floor", upperCenterX, 70f, width * 0.5f, 12f, config.Platform);
                Block(level, "deadend_wall", x0 + width * 0.78f, 36f, 16f, 72f, config.Dirt);
                PlaceRole(level, config.EnemyAt(index, 0), new Vector3(x0 + width * 0.4f, 100f, 0f), x0 + width * 0.32f, 0f);
                PlaceRole(level, config.EnemyAt(index, 1), new Vector3(x0 + width * 0.55f, 108f, 0f), x0 + width * 0.58f, 0f);
                PlaceLetter(level, new Vector3(upperCenterX, 96f, 0f));
            }

            if (!edge)
            {
                PlaceDecorOnSpan(level, x0, width, index, 0);
                PlaceDecorOnSpan(level, x0, width, index, 1);
            }
        }

        static void BuildGapScreen(Transform level, int index, LevelConfig config, int kind, float x0, float width, bool edge)
        {
            if (kind == 3)
            {
                float narrowGap = width * 0.12f;
                float left = width * 0.4f;
                Floor(level, x0, left, config.Ground, config.Dirt);
                Floor(level, x0 + left + narrowGap, width - left - narrowGap, config.Ground, config.Dirt);
                PlaceObstacle(level, new Vector3(x0 + left - 16f, 0f, 0f), config.Obstacle);
                PlaceObstacle(level, new Vector3(x0 + left + narrowGap + 16f, 0f, 0f), config.Obstacle);
                PlaceRole(level, config.EnemyAt(index, 1), new Vector3(x0 + left + narrowGap * 0.5f, 70f, 0f), x0 + left * 0.5f, 0f);
                PlaceDecorOnSpan(level, x0, left, index, 0);
                return;
            }

            if (kind == 14)
            {
                float leftW = width * 0.2f;
                float islandW = width * 0.18f;
                float rightStart = width * 0.62f;
                Floor(level, x0, leftW, config.Ground, config.Dirt);
                Floor(level, x0 + width * 0.38f, islandW, config.Ground, config.Dirt);
                Floor(level, x0 + rightStart, width - rightStart, config.Ground, config.Dirt);
                PlaceRole(level, config.EnemyAt(index, 0), new Vector3(x0 + width * 0.47f, 72f, 0f), x0 + width * 0.47f, 0f);
                PlaceObstacle(level, new Vector3(x0 + width * 0.78f, 0f, 0f), config.Obstacle);
                if (!edge)
                    PlaceDecorOnSpan(level, x0 + rightStart, width - rightStart, index, 1);
                return;
            }

            float seg = width * 0.22f;
            float gap = width * 0.14f;
            Floor(level, x0, seg, config.Ground, config.Dirt);
            Floor(level, x0 + seg + gap, seg, config.Ground, config.Dirt);
            float tail = seg + gap + seg + gap;
            Floor(level, x0 + tail, Mathf.Max(24f, width - tail), config.Ground, config.Dirt);
            PlaceRole(
                level,
                config.EnemyAt(index, 1),
                new Vector3(x0 + seg + gap * 0.5f, 78f, 0f),
                x0 + seg * 0.5f,
                0f);
            PlaceRole(
                level,
                config.EnemyAt(index, 0),
                new Vector3(x0 + tail - gap * 0.5f, 92f, 0f),
                x0 + tail + 24f,
                0f);
            if (!edge)
                PlaceDecorOnSpan(level, x0 + tail, width - tail, index, 0);
        }

        static void BuildBackground(Camera camera, Transform level)
        {
            string backgroundSpriteName = GetBackgroundSpriteName();
            Sprite bgSprite = SpriteBank.LoadSingle(backgroundSpriteName);
            if (bgSprite == null)
                return;

            float worldHeight = camera != null ? camera.orthographicSize * 2f : 240f;
            float spriteHeight = bgSprite.bounds.size.y > 0f ? bgSprite.bounds.size.y : 1f;
            float spriteWidth = bgSprite.bounds.size.x > 0f ? bgSprite.bounds.size.x : 1f;

            float scaleY = (worldHeight * 1.35f) / spriteHeight;
            float scaleX = scaleY;
            float tileWidth = spriteWidth * scaleX;
            float centerY = worldHeight * 0.12f;

            float startX = -tileWidth;
            float endX = Mathf.Max(LevelLayout.Length + tileWidth, tileWidth);

            GameObject bgRoot = new GameObject("Background");
            bgRoot.transform.SetParent(level, false);

            int index = 0;
            for (float x = startX; x < endX; x += tileWidth)
            {
                GameObject tile = new GameObject("bg_tile_" + index++);
                tile.transform.SetParent(bgRoot.transform, false);
                tile.transform.position = new Vector3(x + tileWidth * 0.5f, centerY, 5f);
                tile.transform.localScale = new Vector3(scaleX, scaleY, 1f);

                SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();
                renderer.sprite = bgSprite;
                renderer.sortingOrder = -10;
            }
        }

        static Camera PrepareCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            camera.orthographic = true;
            camera.orthographicSize = 120f;
            camera.backgroundColor = new Color(0.10f, 0.07f, 0.16f);
            if (camera.GetComponent<CameraFollow>() == null)
                camera.gameObject.AddComponent<CameraFollow>();
            return camera;
        }

        static void BuildGoal(Transform level)
        {
            float x = LevelLayout.Length - 48f;
            GameObject block = new GameObject("flag");
            block.transform.SetParent(level, false);
            block.transform.position = new Vector3(x, 48f, 0f);
            block.transform.localScale = new Vector3(16f, 96f, 1f);
            SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteBank.Solid(Color.white);
            renderer.color = new Color(0.85f, 0.75f, 0.2f);
            renderer.sortingOrder = 1;
            block.AddComponent<GoalFlag>();

            PlaceTorch(level, new Vector3(x, 110f, 0f));
        }

        static void BuildPlayer()
        {
            GameObject player = new GameObject("main_character");
            player.transform.position = new Vector3(80f, 40f, 0f);
            player.AddComponent<Player>();
        }

        static void Floor(Transform level, float x0, float width, Color top, Color dirt)
        {
            if (width <= 4f)
                return;

            Block(level, "ground", x0 + width * 0.5f, -8f, width, 16f, top);
            Block(level, "dirt", x0 + width * 0.5f, -36f, width, 40f, dirt);
        }

        static void PlaceLetter(Transform parent, Vector3 position)
        {
            if (LetterBag.Instance == null || spawnedLettersCount >= MaxLettersOnLevel)
                return;

            spawnedLettersCount++;
            char glyph = LetterBag.Instance.NextSpawnLetter();
            GameObject pickup = new GameObject("letter_" + glyph);
            pickup.transform.SetParent(parent, false);
            pickup.transform.position = position;
            LetterPickup letter = pickup.AddComponent<LetterPickup>();
            letter.letter = glyph;
            letter.tossOnSpawn = false;
        }

        static void PlaceBerry(Transform parent, Vector3 position)
        {
            GameObject berry = new GameObject("truskawka");
            berry.transform.SetParent(parent, false);
            berry.transform.position = position;
            berry.AddComponent<Strawberry>();
        }

        static void PlaceEnemy(Transform parent, Vector3 position, bool throwing)
        {
            GameObject enemy = new GameObject(throwing ? "skeleton_throwing" : "small_skeleton");
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = position;
            enemy.AddComponent<SkeletonEnemy>();

            SpriteRenderer renderer = enemy.GetComponent<SpriteRenderer>();
            if (renderer != null && renderer.sprite != null)
                SpriteBank.AlignSpriteBottom(enemy.transform, renderer.sprite, position.y);
        }

        static void PlaceTrent(Transform parent, Vector3 position)
        {
            GameObject trent = new GameObject("trent_purple");
            trent.transform.SetParent(parent, false);
            trent.transform.position = position;
            trent.AddComponent<TrentEnemy>();
        }

        static void PlaceBat(Transform parent, Vector3 position)
        {
            GameObject bat = new GameObject("bat_enemy");
            bat.transform.SetParent(parent, false);
            bat.transform.position = position;
            bat.AddComponent<BatEnemy>();
        }

        static void PlaceChapter(Transform parent, string enemyName, Vector3 position)
        {
            GameObject enemy = new GameObject(enemyName);
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = position;
            enemy.AddComponent<ChapterEnemy>();
        }

        static void PlaceRole(Transform parent, LevelEnemy enemy, Vector3 airPosition, float floorX, float floorY)
        {
            Vector3 position = LevelConfig.Flies(enemy)
                ? airPosition
                : new Vector3(floorX, floorY, 0f);

            switch (enemy)
            {
                case LevelEnemy.Bat:
                    PlaceBat(parent, position);
                    break;
                case LevelEnemy.Trent:
                    PlaceTrent(parent, position);
                    break;
                case LevelEnemy.Skeleton:
                    PlaceEnemy(parent, position, false);
                    break;
                case LevelEnemy.SkeletonThrowing:
                    PlaceEnemy(parent, position, true);
                    break;
                default:
                    PlaceChapter(parent, enemy.ToString(), position);
                    break;
            }
        }

        static void PlaceObstacle(Transform parent, Vector3 position, LevelObstacle obstacle)
        {
            if (obstacle == LevelObstacle.Spikes)
                PlaceSpikes(parent, position);
            else
                PlaceTentacle(parent, position);
        }

        static void PlaceTorch(Transform parent, Vector3 position)
        {
            Sprite[] frames = SpriteBank.SliceHorizontal("Pochodnia_001", 16, 16);
            if (frames.Length == 0)
                return;

            GameObject torch = new GameObject("pochodnia");
            torch.transform.SetParent(parent, false);
            torch.transform.position = position;
            SpriteRenderer renderer = torch.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingOrder = 1;
        }

        static void Block(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            GameObject block = new GameObject(name);
            block.transform.SetParent(parent, false);
            block.tag = "Map";
            int map = LayerMask.NameToLayer("Map");
            if (map >= 0)
                block.layer = map;
            block.transform.position = new Vector3(x, y, 0f);
            block.transform.localScale = new Vector3(width, height, 1f);
            SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteBank.Solid(Color.white);
            renderer.color = color;
            renderer.sortingOrder = name == "flag" ? 1 : 0;
            block.AddComponent<BoxCollider2D>();
        }

        static void PlaceTentacle(Transform parent, Vector3 position)
        {
            GameObject tentacle = new GameObject("Tentacle");
            tentacle.transform.SetParent(parent, false);
            tentacle.transform.position = new Vector3(position.x, 0f, 0f);
            tentacle.AddComponent<TentacleHazard>();
        }

        static void PlaceSpikes(Transform parent, Vector3 position)
        {
            GameObject spikes = new GameObject("Spikes");
            spikes.transform.SetParent(parent, false);
            spikes.transform.position = position;
            spikes.AddComponent<SpikesHazard>();
        }

        static void PlaceDecorOnSpan(Transform level, float x0, float span, int screen, int slot)
        {
            if (span < 48f)
                return;

            int levelNumber = LevelProgress.CurrentLevel;
            if (LevelConfig.Mix(levelNumber, screen, 80 + slot) % 3 == 0)
                return;

            string name = DecorNames[LevelConfig.Mix(levelNumber, screen, 90 + slot) % DecorNames.Length];
            Sprite sprite = LoadDecor(name);
            if (sprite == null)
                return;

            int alongSteps = LevelConfig.Mix(levelNumber, screen, 100 + slot) % 30;
            float along = slot == 0
                ? 0.15f + alongSteps / 100f
                : 0.55f + alongSteps / 100f;
            SpawnDecor(level, name, sprite, x0 + span * along);
        }

        static Sprite LoadDecor(string name)
        {
            Sprite sprite = LoadDecorAsset(name);
            if (sprite != null)
                return sprite;

            if (name == "Bench")
                return LoadDecorAsset("Bench (1)");

            return null;
        }

        static Sprite LoadDecorAsset(string name)
        {
            Sprite sprite = SpriteBank.LoadSingle(name);
            if (sprite != null)
                return sprite;

            Sprite[] frames = Resources.LoadAll<Sprite>("Sprites/" + name);
            if (frames != null && frames.Length > 0 && frames[0] != null)
                return frames[0];

            return null;
        }

        static void SpawnDecor(Transform level, string name, Sprite sprite, float x)
        {
            GameObject prop = new GameObject("decor_" + name);
            prop.transform.SetParent(level, false);
            prop.transform.position = new Vector3(x, 0f, 0f);

            SpriteRenderer renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 1;
            if (sprite.pixelsPerUnit > 1f)
                prop.transform.localScale = Vector3.one * sprite.pixelsPerUnit;

            SpriteBank.AlignSpriteBottom(prop.transform, sprite, 0f);
        }
    }
}