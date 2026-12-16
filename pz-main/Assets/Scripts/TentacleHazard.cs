using UnityEngine;

namespace Zaliczenie
{
    public class TentacleHazard : MonoBehaviour
    {
        public float fps = 12f;
        public int damage = 100;
        public float damageInterval = 1.0f;

        Sprite[] frames;
        SpriteRenderer sprite;
        float animTime;
        float nextDamageTime;
        Vector3 baseScale = Vector3.one;

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 2;

            frames = Resources.LoadAll<Sprite>("Sprites/Tentacle_idle");
            if (frames != null && frames.Length > 0 && frames[0] != null)
                sprite.sprite = frames[0];
            else
                sprite.sprite = SpriteBank.LoadSingle("tentacle");

            if (frames == null)
                frames = new Sprite[0];

            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;

            if (sprite.sprite != null)
            {
                float ppu = sprite.sprite.pixelsPerUnit > 1f ? sprite.sprite.pixelsPerUnit : 1f;
                baseScale = Vector3.one * ppu;
                transform.localScale = baseScale;

                box.size = new Vector2(sprite.sprite.bounds.size.x * 0.65f, sprite.sprite.bounds.size.y * 0.85f);
                box.offset = new Vector2(sprite.sprite.bounds.center.x, sprite.sprite.bounds.center.y);
            }
            else
            {
                box.size = new Vector2(20f, 28f);
                box.offset = new Vector2(0f, 14f);
            }
        }

        void Update()
        {
            if (sprite != null && frames != null && frames.Length > 1)
            {
                animTime += Time.deltaTime;
                int index = Mathf.FloorToInt(animTime * fps) % frames.Length;
                if (frames[index] != null)
                    sprite.sprite = frames[index];
                return;
            }

            if (sprite == null || sprite.sprite == null)
                return;

            animTime += Time.deltaTime;
            float wave = Mathf.Sin(animTime * 4f) * 0.06f;
            transform.localScale = new Vector3(baseScale.x * (1f + wave), baseScale.y, 1f);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (other == null || !other.CompareTag("Player") || Time.time < nextDamageTime)
                return;

            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth == null || playerHealth.Current <= 0)
                return;

            nextDamageTime = Time.time + damageInterval;
            PlayerHurt.Hit(playerHealth, 1, 4);
        }
    }
}
