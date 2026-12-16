using System.Collections;
using UnityEngine;

namespace Zaliczenie
{
    public class TrentEnemy : MonoBehaviour
    {
        public float speed = 38f;
        public int contactDamage = 150;
        public float attackInterval = 1.2f;
        public float attackRange = 36f;
        public Stats stats = new Stats { maxHealth = 350, defence = 15, attack = 15 };

        Rigidbody2D body;
        SpriteRenderer sprite;
        Sprite[] idleFrames;
        Sprite[] attackFrames;
        float animTime;
        int direction = -1;
        float patrolTimer;
        float nextAttackTime;
        bool isAttacking;
        bool isDead;
        float spriteScale = 1f;

        void Awake()
        {
            tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
                gameObject.layer = enemyLayer;

            sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 2;

            // Ładujemy klatki spoczynku (6 klatek) i ataku (12 klatek) z plików Aseprite
            idleFrames = Resources.LoadAll<Sprite>("Sprites/Trent_purple_idle");
            attackFrames = Resources.LoadAll<Sprite>("Sprites/Trent_purple_attack");

            if (idleFrames != null && idleFrames.Length > 0)
            {
                sprite.sprite = idleFrames[0];
            }
            else
            {
                Sprite[] fallback = Resources.LoadAll<Sprite>("Sprites/Trent_purple");
                sprite.sprite = (fallback != null && fallback.Length > 0)
                    ? fallback[0]
                    : SpriteBank.LoadSingle("Trent_purple");
            }

            if (sprite.sprite != null && sprite.sprite.pixelsPerUnit > 1f)
            {
                spriteScale = sprite.sprite.pixelsPerUnit;
                transform.localScale = Vector3.one * spriteScale;
            }

            // Konfiguracja kolizji w lokalnej skali obiektu
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(22f / spriteScale, 28f / spriteScale);
            box.offset = new Vector2(0f, 14f / spriteScale);

            // Dodatkowy trigger do wykrywania gracza w zasięgu ciosu
            CircleCollider2D hitZone = gameObject.AddComponent<CircleCollider2D>();
            hitZone.isTrigger = true;
            hitZone.radius = 22f / spriteScale;
            hitZone.offset = new Vector2(0f, 15f / spriteScale);

            body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Pasek życia nad Entem
            Health health = gameObject.AddComponent<Health>();
            HealthBar bar = new GameObject("HP").AddComponent<HealthBar>();
            bar.transform.SetParent(transform, false);
            bar.transform.localScale = Vector3.one / spriteScale;
            bar.transform.localPosition = new Vector3(0f, 34f / spriteScale, 0f);
            health.Init(stats.maxHealth);
            bar.Bind(health);
            health.Died += OnDied;

            patrolTimer = Random.Range(2f, 4f);
        }

        void Update()
        {
            if (isDead)
                return;

            animTime += Time.deltaTime;
            Sprite[] currentSet = (isAttacking && attackFrames != null && attackFrames.Length > 0)
                ? attackFrames
                : idleFrames;

            if (currentSet != null && currentSet.Length > 0)
            {
                float fps = isAttacking ? 12f : 7f;
                sprite.sprite = currentSet[(int)(animTime * fps) % currentSet.Length];
            }

            sprite.flipX = direction < 0;
        }

        void FixedUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            if (!IsGrounded())
                velocity.y -= 980f * Time.fixedDeltaTime;
            else if (velocity.y < 0f)
                velocity.y = 0f;

            if (isDead)
            {
                velocity.x = 0f;
                body.linearVelocity = velocity;
                return;
            }

            // Sprawdzamy, czy gracz jest blisko, aby odwrócić się w jego stronę i zaatakować
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                float dx = player.transform.position.x - transform.position.x;
                float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
                if (Mathf.Abs(dx) <= attackRange * 1.4f && dy <= 40f)
                {
                    direction = dx >= 0f ? 1 : -1;
                    isAttacking = true;
                    velocity.x = direction * speed * 1.6f;
                    body.linearVelocity = velocity;
                    return;
                }
            }

            isAttacking = false;
            patrolTimer -= Time.fixedDeltaTime;
            if (patrolTimer <= 0f || !HasFloorAhead() || HasWallAhead())
            {
                direction *= -1;
                patrolTimer = Random.Range(2.5f, 4.5f);
            }

            velocity.x = direction * speed;
            body.linearVelocity = velocity;
        }

        bool HasFloorAhead()
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(direction * 18f, 4f);
            return Physics2D.Raycast(origin, Vector2.down, 24f, Player.MapMask()).collider != null;
        }

        bool HasWallAhead()
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, 12f);
            return Physics2D.Raycast(origin, Vector2.right * direction, 22f, Player.MapMask()).collider != null;
        }

        bool IsGrounded()
        {
            float drop = 28f;
            if (sprite != null && sprite.sprite != null)
                drop = sprite.sprite.bounds.extents.y * Mathf.Abs(transform.lossyScale.y) + 12f;
            Vector2 origin = (Vector2)transform.position + Vector2.up * 4f;
            return Physics2D.Raycast(origin, Vector2.down, drop, Player.MapMask()).collider != null;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (isDead || !other.CompareTag("Player") || Time.time < nextAttackTime)
                return;

            isAttacking = true;
            nextAttackTime = Time.time + attackInterval;

            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth != null && isAttacking)
                PlayerHurt.Hit(playerHealth, 3, 4);
        }

        void OnDied()
        {
            if (isDead)
                return;

            isDead = true;
            foreach (Collider2D col in GetComponents<Collider2D>())
                col.enabled = false;

            StartCoroutine(DropReward());
        }

                IEnumerator DropReward()
        {
            yield return new WaitForSeconds(0.5f);
            // Silny Ent gwarantowanie upuszcza literę po pokonaniu
            if (LetterBag.Instance != null)
            {
                GameObject drop = new GameObject("letter_drop");
                drop.transform.position = transform.position + Vector3.up * 14f;
                LetterPickup pickup = drop.AddComponent<LetterPickup>();
                pickup.letter = LetterBag.Instance.NextSpawnLetter();
                pickup.tossOnSpawn = true;
            }
            Destroy(gameObject);
        }

    }
}
