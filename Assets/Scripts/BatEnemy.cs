using System.Collections;
using UnityEngine;

namespace Zaliczenie
{
    public class BatEnemy : MonoBehaviour
    {
        public float speed = 95f;
        public float patrolDistance = 90f;
        public float hoverAmplitude = 12f;
        public float hoverFrequency = 3.5f;
        public int contactDamage = 100;
        public float damageInterval = 1.0f;
        public Stats stats = new Stats { maxHealth = 120, defence = 5, attack = 10 };

        SpriteRenderer sprite;
        Sprite[] flyFrames;
        float animTime;
        float startX;
        float startY;
        int direction = -1;
        float nextDamageTime;
        bool isDead;
        float spriteScale = 1f;

        void Awake()
        {
            tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
                gameObject.layer = enemyLayer;

            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 3;

            flyFrames = Resources.LoadAll<Sprite>("Sprites/Bat_idle");
            if (flyFrames == null || flyFrames.Length == 0)
                flyFrames = Resources.LoadAll<Sprite>("Sprites/Bat_front");

            if (flyFrames != null && flyFrames.Length > 0)
                sprite.sprite = flyFrames[0];
            else
                sprite.sprite = SpriteBank.LoadSingle("Bat_front");

            if (sprite.sprite != null && sprite.sprite.pixelsPerUnit > 1f)
            {
                spriteScale = sprite.sprite.pixelsPerUnit;
                transform.localScale = Vector3.one * spriteScale;
            }

            CircleCollider2D circle = GetComponent<CircleCollider2D>();
            if (circle == null)
                circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 10f / spriteScale;
            circle.offset = new Vector2(0f, 12f / spriteScale);

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body == null)
                body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;

            Health health = GetComponent<Health>();
            if (health == null)
                health = gameObject.AddComponent<Health>();

            Transform existingHp = transform.Find("HP");
            HealthBar bar;
            if (existingHp != null)
            {
                bar = existingHp.GetComponent<HealthBar>();
                if (bar == null)
                    bar = existingHp.gameObject.AddComponent<HealthBar>();
                existingHp.localScale = Vector3.one / spriteScale;
                existingHp.localPosition = new Vector3(0f, 28f / spriteScale, 0f);
            }
            else
            {
                bar = new GameObject("HP").AddComponent<HealthBar>();
                bar.transform.SetParent(transform, false);
                bar.transform.localScale = Vector3.one / spriteScale;
                bar.transform.localPosition = new Vector3(0f, 28f / spriteScale, 0f);
            }

            health.Init(stats.maxHealth);
            bar.Bind(health);
            health.Died += OnDied;
        }

        void Start()
        {
            startX = transform.position.x;
            startY = transform.position.y;
        }

        void Update()
        {
            if (isDead)
                return;

            animTime += Time.deltaTime;

            if (flyFrames != null && flyFrames.Length > 0)
            {
                sprite.sprite = flyFrames[(int)(animTime * 14f) % flyFrames.Length];
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                float dx = player.transform.position.x - transform.position.x;
                float dy = player.transform.position.y - transform.position.y;
                if (Mathf.Abs(dx) < 150f && Mathf.Abs(dy) < 90f)
                {
                    direction = dx >= 0f ? 1 : -1;
                    float step = speed * 1.25f * Time.deltaTime;
                    float diveX = Mathf.MoveTowards(transform.position.x, player.transform.position.x, step);
                    float aimY = Mathf.Max(56f, player.transform.position.y + 20f);
                    float diveY = Mathf.MoveTowards(transform.position.y, aimY, step * 0.7f);
                    transform.position = new Vector3(diveX, diveY, 0f);
                    sprite.flipX = direction < 0;
                    return;
                }
            }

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

            float nextY = startY + Mathf.Sin(animTime * hoverFrequency) * hoverAmplitude;
            transform.position = new Vector3(nextX, nextY, 0f);
            sprite.flipX = direction < 0;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (isDead || other == null || !other.CompareTag("Player") || Time.time < nextDamageTime)
                return;

            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth == null || playerHealth.Current <= 0)
                return;

            nextDamageTime = Time.time + damageInterval;
            PlayerHurt.Hit(playerHealth, 1, 3);
        }

        void OnDied()
        {
            if (isDead)
                return;

            isDead = true;
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
                col.enabled = false;

            StartCoroutine(DropCoin());
        }

                IEnumerator DropCoin()
        {
            yield return new WaitForSeconds(0.25f);
            // Nietoperz upuszcza literę z szansą 65%
            if (Random.value <= 0.65f && LetterBag.Instance != null)
            {
                GameObject drop = new GameObject("letter_drop");
                drop.transform.position = transform.position + Vector3.up * 8f;
                LetterPickup pickup = drop.AddComponent<LetterPickup>();
                pickup.letter = LetterBag.Instance.NextSpawnLetter();
                pickup.tossOnSpawn = true;
            }
            Destroy(gameObject);
        }

    }
}
