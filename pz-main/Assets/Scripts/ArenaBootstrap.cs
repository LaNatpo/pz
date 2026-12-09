using UnityEngine;

namespace Zaliczenie
{
    public class ArenaBootstrap : MonoBehaviour
    {
        public static ArenaBootstrap Instance { get; private set; }

        const string BackgroundSpriteName = "IMG_1062";
        const int MaxLettersOnLevel = 10;

        static int spawnedLettersCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartArena()
        {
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
                Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);
                Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);
            }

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
            {
                if (LevelProgress.CurrentLevel == 2)
                    BuildLevel2Screen(level, i);
                else
                    BuildLevel1Screen(level, i);
            }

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

        static void BuildBackground(Camera camera, Transform level)
        {
            Sprite bgSprite = SpriteBank.LoadSingle(BackgroundSpriteName);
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

        static void BuildLevel1Screen(Transform level, int index)
        {
            float width = LevelLayout.ScreenWidth;
            float x0 = index * width;
            int kind = PickLevel1Kind(index);

            Color ground = new Color(0.32f, 0.20f, 0.48f);
            Color dirt = new Color(0.14f, 0.08f, 0.22f);
            Color upperPlatformColor = new Color(0.38f, 0.24f, 0.56f);

            if (kind == 1)
            {
                float gap = Random.Range(85f, 125f);
                float left = Random.Range(85f, width * 0.35f);
                float rightStart = left + gap;
                Floor(level, x0, left, ground, dirt);
                Floor(level, x0 + rightStart, width - rightStart, ground, dirt);
                PlaceBat(level, new Vector3(x0 + left + gap * 0.5f, 75f, 0f));
                if (Random.value > 0.65f)
                    PlaceLetter(level, new Vector3(x0 + left + gap * 0.5f, 52f, 0f));

                return;
            }

            Floor(level, x0, width, ground, dirt);

            if (kind == 2)
            {
                int count = Random.Range(2, 4);
                float startX = x0 + width * 0.42f;
                for (int i = 0; i < count; i++)
                    PlaceTentacle(level, new Vector3(startX + i * 32f, 0f, 0f));
                if (Random.value > 0.7f)
                    PlaceLetter(level, new Vector3(startX + 32f, 68f, 0f));
            }
            else if (kind == 3)
            {
                if (Random.value > 0.35f)
                    PlaceLetter(level, new Vector3(x0 + width * 0.48f, 76f, 0f));
                PlaceBat(level, new Vector3(x0 + width * 0.6f, 88f, 0f));
            }
            else if (kind == 4)
            {
                PlaceTrent(level, new Vector3(x0 + width * 0.62f, 0f, 0f));
                if (Random.value > 0.5f)
                    PlaceBat(level, new Vector3(x0 + width * 0.5f, 82f, 0f));
            }
            else if (kind == 5)
            {
                PlaceBerry(level, new Vector3(x0 + width * 0.45f, 24f, 0f));
                PlaceTentacle(level, new Vector3(x0 + width * 0.72f, 0f, 0f));
            }
            else if (kind == 6)
            {
                PlaceTorch(level, new Vector3(x0 + 36f, 24f, 0f));
                Block(level, "step_platform", x0 + width * 0.52f, 48f, 72f, 10f, upperPlatformColor);
                PlaceLetter(level, new Vector3(x0 + width * 0.52f, 76f, 0f));
            }
            else if (kind == 7)
            {
                float upperWidth = width * 0.68f;
                float upperCenterX = x0 + width * 0.56f;
                Block(level, "upper_floor", upperCenterX, 64f, upperWidth, 12f, upperPlatformColor);
                Block(level, "deadend_wall", x0 + width * 0.86f, 30f, 16f, 60f, dirt);
                PlaceTrent(level, new Vector3(x0 + width * 0.65f, 0f, 0f));
                PlaceLetter(level, new Vector3(upperCenterX, 90f, 0f));
            }
            else if (kind == 8)
            {
                float upperWidth = width * 0.58f;
                float upperCenterX = x0 + width * 0.52f;
                Block(level, "upper_floor", upperCenterX, 64f, upperWidth, 12f, upperPlatformColor);
                PlaceBerry(level, new Vector3(upperCenterX + 36f, 84f, 0f));
                PlaceLetter(level, new Vector3(upperCenterX - 24f, 90f, 0f));

                float startX = x0 + width * 0.36f;
                for (int i = 0; i < 3; i++)
                    PlaceTentacle(level, new Vector3(startX + i * 30f, 0f, 0f));
            }
        }

        static int PickLevel1Kind(int index)
        {
            if (index == 0 || index == LevelLayout.ScreenCount - 1)
                return 0;

            if (index == 6 || index == 24)
                return 8;
            if (index == 11 || index == 19 || index == 29 || index == 37)
                return 7;

            int[] pool = { 1, 2, 2, 3, 3, 4, 5, 6, 7, 8 };
            return pool[Random.Range(0, pool.Length)];
        }

        static void BuildLevel2Screen(Transform level, int index)
        {
            float width = LevelLayout.ScreenWidth;
            float x0 = index * width;
            int kind = PickLevel2Kind(index);

            Color ground = new Color(0.32f, 0.20f, 0.48f);
            Color dirt = new Color(0.14f, 0.08f, 0.22f);
            Color upperPlatformColor = new Color(0.38f, 0.24f, 0.56f);

            if (kind == 1)
            {
                float gap = Random.Range(85f, 125f);
                float left = Random.Range(85f, width * 0.35f);
                float rightStart = left + gap;
                Floor(level, x0, left, ground, dirt);
                Floor(level, x0 + rightStart, width - rightStart, ground, dirt);
                PlaceBat(level, new Vector3(x0 + left + gap * 0.5f, 75f, 0f));
                if (Random.value > 0.65f)
                    PlaceLetter(level, new Vector3(x0 + left + gap * 0.5f, 52f, 0f));

                return;
            }

            Floor(level, x0, width, ground, dirt);

            if (kind == 2)
            {
                int count = Random.Range(2, 4);
                float startX = x0 + width * 0.42f;
                for (int i = 0; i < count; i++)
                    PlaceTentacle(level, new Vector3(startX + i * 32f, 0f, 0f));
                if (Random.value > 0.7f)
                    PlaceLetter(level, new Vector3(startX + 32f, 68f, 0f));
            }
            else if (kind == 3)
            {
                if (Random.value > 0.35f)
                    PlaceLetter(level, new Vector3(x0 + width * 0.48f, 76f, 0f));
                PlaceBat(level, new Vector3(x0 + width * 0.6f, 88f, 0f));
            }
            else if (kind == 4)
            {
                PlaceTrent(level, new Vector3(x0 + width * 0.62f, 0f, 0f));
                if (Random.value > 0.5f)
                    PlaceBat(level, new Vector3(x0 + width * 0.5f, 82f, 0f));
            }
            else if (kind == 5)
            {
                PlaceBerry(level, new Vector3(x0 + width * 0.45f, 24f, 0f));
                PlaceTentacle(level, new Vector3(x0 + width * 0.72f, 0f, 0f));
            }
            else if (kind == 6)
            {
                PlaceTorch(level, new Vector3(x0 + 36f, 24f, 0f));
                Block(level, "step_platform", x0 + width * 0.52f, 48f, 72f, 10f, upperPlatformColor);
                PlaceLetter(level, new Vector3(x0 + width * 0.52f, 76f, 0f));
            }
            else if (kind == 7)
            {
                float upperWidth = width * 0.68f;
                float upperCenterX = x0 + width * 0.56f;
                Block(level, "upper_floor", upperCenterX, 64f, upperWidth, 12f, upperPlatformColor);
                Block(level, "deadend_wall", x0 + width * 0.86f, 30f, 16f, 60f, dirt);
                PlaceTrent(level, new Vector3(x0 + width * 0.65f, 0f, 0f));
                PlaceLetter(level, new Vector3(upperCenterX, 90f, 0f));
            }
            else if (kind == 8)
            {
                float upperWidth = width * 0.58f;
                float upperCenterX = x0 + width * 0.52f;
                Block(level, "upper_floor", upperCenterX, 64f, upperWidth, 12f, upperPlatformColor);
                PlaceBerry(level, new Vector3(upperCenterX + 36f, 84f, 0f));
                PlaceLetter(level, new Vector3(upperCenterX - 24f, 90f, 0f));

                float startX = x0 + width * 0.36f;
                for (int i = 0; i < 3; i++)
                    PlaceTentacle(level, new Vector3(startX + i * 30f, 0f, 0f));
            }
        }

        static int PickLevel2Kind(int index)
        {
            if (index == 0 || index == LevelLayout.ScreenCount - 1)
                return 0;

            if (index == 6 || index == 24)
                return 8;
            if (index == 11 || index == 19 || index == 29 || index == 37)
                return 7;

            int[] pool = { 1, 2, 2, 3, 3, 4, 5, 6, 7, 8 };
            return pool[Random.Range(0, pool.Length)];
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

        static void PlaceEnemy(Transform parent, Vector3 position)
        {
            GameObject enemy = new GameObject("small_skeleton");
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = position;
            enemy.AddComponent<SkeletonEnemy>();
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
            tentacle.transform.position = position;
            tentacle.AddComponent<TentacleHazard>();
        }
    }
}