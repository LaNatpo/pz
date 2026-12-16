using UnityEngine;

namespace Zaliczenie
{
    public class ChapterEnemy : MonoBehaviour
    {
        public float speed = 48f;
        public float patrolDistance = 90f;
        public int contactDamage = 100;
        public float damageInterval = 1.0f;
        public Stats stats = new Stats { maxHealth = 130, defence = 5, attack = 9 };

        SpriteRenderer sprite;
        Sprite[] frames;
        Rigidbody2D body;
        float animTime;
        float startX;
        float startY;
        float nextDamageTime;
        float patrolTimer = 3f;
        int direction = -1;
        bool flying;
        bool isDead;
        Color placeholder = new Color(0.55f, 0.16f, 0.18f);

        void Awake()
        {
            float floorY = transform.position.y;
            ApplyProfile(gameObject.name);

            tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
                gameObject.layer = enemyLayer;

            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = flying ? 3 : 2;

            string resourceName = gameObject.name;
            frames = Resources.LoadAll<Sprite>("Sprites/" + resourceName);
            if (frames != null && frames.Length > 0 && frames[0] != null)
            {
                sprite.sprite = frames[0];
                sprite.color = Color.white;
                if (sprite.sprite.pixelsPerUnit > 1f)
                    transform.localScale = Vector3.one * sprite.sprite.pixelsPerUnit;
            }
            else
            {
                frames = new Sprite[0];
                sprite.sprite = SpriteBank.Solid(Color.white);
                sprite.color = placeholder;
                transform.localScale = flying ? new Vector3(22f, 16f, 1f) : new Vector3(18f, 28f, 1f);
            }

            if (!flying && sprite.sprite != null)
            {
                BoxCollider2D box = GetComponent<BoxCollider2D>();
                if (box == null)
                    box = gameObject.AddComponent<BoxCollider2D>();
                box.isTrigger = false;
                box.size = new Vector2(
                    Mathf.Max(0.2f, sprite.sprite.bounds.size.x * 0.75f),
                    Mathf.Max(0.2f, sprite.sprite.bounds.size.y));
                box.offset = sprite.sprite.bounds.center;
            }

            CircleCollider2D hit = GetComponent<CircleCollider2D>();
            if (hit == null)
                hit = gameObject.AddComponent<CircleCollider2D>();
            hit.isTrigger = true;
            if (sprite.sprite != null)
            {
                float extent = Mathf.Max(sprite.sprite.bounds.extents.x, sprite.sprite.bounds.extents.y);
                hit.radius = Mathf.Max(0.25f, extent * (flying ? 1f : 1.05f));
                hit.offset = sprite.sprite.bounds.center;
            }
            else
            {
                hit.radius = 0.5f;
            }

            body = GetComponent<Rigidbody2D>();
            if (body == null)
                body = gameObject.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (flying)
            {
                body.bodyType = RigidbodyType2D.Kinematic;
                body.useFullKinematicContacts = true;
            }

            Health health = GetComponent<Health>();
            if (health == null)
                health = gameObject.AddComponent<Health>();

            float applied = Mathf.Abs(transform.localScale.y);
            if (applied < 0.01f)
                applied = 1f;

            Transform existingHp = transform.Find("HP");
            HealthBar bar;
            if (existingHp != null)
            {
                bar = existingHp.GetComponent<HealthBar>();
                if (bar == null)
                    bar = existingHp.gameObject.AddComponent<HealthBar>();
            }
            else
            {
                bar = new GameObject("HP").AddComponent<HealthBar>();
                bar.transform.SetParent(transform, false);
                existingHp = bar.transform;
            }

            existingHp.localScale = Vector3.one / applied;
            existingHp.localPosition = new Vector3(0f, (flying ? 20f : 34f) / applied, 0f);
            health.Init(stats.maxHealth);
            bar.Bind(health);
            health.Died += OnDied;

            if (!flying && sprite.sprite != null)
                SpriteBank.AlignSpriteBottom(transform, sprite.sprite, floorY);

            direction = ((int)Mathf.Abs(floorY + transform.position.x) / 48) % 2 == 0 ? -1 : 1;
        }

        void ApplyProfile(string enemyName)
        {
            switch (enemyName)
            {
                case "Ghost":
                    flying = true;
                    contactDamage = 80;
                    speed = 70f;
                    stats = new Stats { maxHealth = 110, defence = 4, attack = 8 };
                    placeholder = new Color(0.75f, 0.90f, 1f);
                    break;
                case "HauntedArmor":
                    flying = false;
                    contactDamage = 140;
                    speed = 32f;
                    stats = new Stats { maxHealth = 280, defence = 16, attack = 14 };
                    placeholder = new Color(0.45f, 0.55f, 0.72f);
                    break;
                case "Skull":
                    flying = true;
                    contactDamage = 100;
                    speed = 88f;
                    stats = new Stats { maxHealth = 140, defence = 6, attack = 10 };
                    placeholder = new Color(0.93f, 0.90f, 0.78f);
                    break;
                case "Spider":
                    flying = false;
                    contactDamage = 90;
                    speed = 48f;
                    stats = new Stats { maxHealth = 130, defence = 5, attack = 9 };
                    placeholder = new Color(0.55f, 0.16f, 0.18f);
                    break;
                default:
                    flying = false;
                    contactDamage = 90;
                    speed = 48f;
                    stats = new Stats { maxHealth = 130, defence = 5, attack = 9 };
                    placeholder = new Color(0.55f, 0.16f, 0.18f);
                    break;
            }
        }

        void Start()
        {
            startX = transform.position.x;
            startY = transform.position.y;
        }

        void Update()
        {
            if (isDead || sprite == null)
                return;

            animTime += Time.deltaTime;
            if (frames != null && frames.Length > 0)
            {
                float fps = flying ? 10f : 8f;
                int index = (int)(animTime * fps) % frames.Length;
                if (frames[index] != null)
                    sprite.sprite = frames[index];
            }

            sprite.flipX = direction < 0;
            if (!flying)
                return;

            if (TryDiveAtPlayer())
                return;

            float nextX = transform.position.x + direction * speed * Time.deltaTime;
            if (nextX > startX + patrolDistance)
            {
                nextX = startX + patrolDistance;
                direction = -1;
            }
            else if (nextX < startX - patrolDistance)
            {
                nextX = startX - patrolDistance;
                direction = 1;
            }

            float nextY = startY + Mathf.Sin(animTime * 3f) * 10f;
            transform.position = new Vector3(nextX, nextY, 0f);
        }

        void FixedUpdate()
        {
            if (flying || body == null)
                return;

            if (isDead)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            bool grounded = IsGrounded();
            Vector2 velocity = body.linearVelocity;
            if (!grounded)
                velocity.y -= 980f * Time.fixedDeltaTime;
            else if (velocity.y < 0f)
                velocity.y = 0f;

            float move = speed;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                float dx = player.transform.position.x - transform.position.x;
                float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
                if (Mathf.Abs(dx) < 110f && dy < 46f)
                {
                    direction = dx >= 0f ? 1 : -1;
                    move = speed * 1.75f;
                    patrolTimer = 1.2f;
                }
            }

            if (move <= speed + 0.01f)
            {
                patrolTimer -= Time.fixedDeltaTime;
                if (patrolTimer <= 0f || !HasFloorAhead() || HasWallAhead())
                {
                    direction *= -1;
                    patrolTimer = 3f;
                }
            }
            else if (!HasFloorAhead() || HasWallAhead())
            {
                direction *= -1;
            }

            velocity.x = direction * move;
            body.linearVelocity = velocity;
            if (sprite != null)
                sprite.flipX = direction < 0;
        }

        bool IsGrounded()
        {
            float drop = 48f;
            if (sprite != null && sprite.sprite != null)
            {
                float scaleY = Mathf.Abs(transform.lossyScale.y);
                drop = sprite.sprite.bounds.extents.y * scaleY + 12f;
            }

            Vector2 origin = (Vector2)transform.position + Vector2.up * 2f;
            return Physics2D.Raycast(origin, Vector2.down, drop, Player.MapMask()).collider != null;
        }

        bool HasFloorAhead()
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(direction * 18f, 4f);
            return Physics2D.Raycast(origin, Vector2.down, 80f, Player.MapMask()).collider != null;
        }

        bool HasWallAhead()
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, 6f);
            return Physics2D.Raycast(origin, Vector2.right * direction, 18f, Player.MapMask()).collider != null;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (isDead || other == null || !other.CompareTag("Player") || Time.time < nextDamageTime)
                return;

            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth == null || playerHealth.Current <= 0)
                return;

            nextDamageTime = Time.time + damageInterval;
            int numerator = 1;
            int denominator = 3;
            if (gameObject.name == "Ghost")
                denominator = 2;
            else if (gameObject.name == "HauntedArmor")
            {
                numerator = 3;
                denominator = 4;
            }

            PlayerHurt.Hit(playerHealth, numerator, denominator);
        }

        bool TryDiveAtPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return false;

            float dx = player.transform.position.x - transform.position.x;
            float dy = player.transform.position.y - transform.position.y;
            if (Mathf.Abs(dx) > 160f || Mathf.Abs(dy) > 100f)
                return false;

            direction = dx >= 0f ? 1 : -1;
            float step = speed * 1.3f * Time.deltaTime;
            float nextX = Mathf.MoveTowards(transform.position.x, player.transform.position.x, step);
            float nextY = Mathf.MoveTowards(transform.position.y, player.transform.position.y + 18f, step * 0.55f);
            transform.position = new Vector3(nextX, nextY, 0f);
            if (sprite != null)
                sprite.flipX = direction < 0;
            return true;
        }

        void OnDied()
        {
            if (isDead)
                return;

            isDead = true;
            foreach (Collider2D col in GetComponents<Collider2D>())
                col.enabled = false;

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
            }

            Destroy(gameObject, 0.35f);
        }
    }
}
