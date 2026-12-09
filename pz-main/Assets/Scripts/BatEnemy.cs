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

            sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 3;

            // Ładujemy 15 klatek lotu nietoperza z pliku Bat_idle 1.ase
                       // Ładujemy 15 klatek lotu nietoperza z pliku Bat_idle.ase
            flyFrames = Resources.LoadAll<Sprite>("Sprites/Bat_idle");
            if (flyFrames != null && flyFrames.Length > 0)
            {
                sprite.sprite = flyFrames[0];
            }
            else
            {
                Sprite[] fallback = Resources.LoadAll<Sprite>("Sprites/Bat_front");
                sprite.sprite = (fallback != null && fallback.Length > 0)
                    ? fallback[0]
                    : SpriteBank.LoadSingle("Bat_front");
            }


            if (sprite.sprite != null && sprite.sprite.pixelsPerUnit > 1f)
            {
                spriteScale = sprite.sprite.pixelsPerUnit;
                transform.localScale = Vector3.one * spriteScale;
            }

            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 10f / spriteScale;
            circle.offset = new Vector2(0f, 12f / spriteScale);

            Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;

            // Pasek życia nad nietoperzem
            Health health = gameObject.AddComponent<Health>();
            HealthBar bar = new GameObject("HP").AddComponent<HealthBar>();
            bar.transform.SetParent(transform, false);
            bar.transform.localScale = Vector3.one / spriteScale;
            bar.transform.localPosition = new Vector3(0f, 28f / spriteScale, 0f);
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

            // Ruch poziomy wzdłuż trasy patrolu oraz falowanie w pionie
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
            if (isDead || !other.CompareTag("Player") || Time.time < nextDamageTime)
                return;

            nextDamageTime = Time.time + damageInterval;

            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth != null)
                playerHealth.DamageTaken(contactDamage);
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
