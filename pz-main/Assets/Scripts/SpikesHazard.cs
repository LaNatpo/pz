using UnityEngine;

namespace Zaliczenie
{
    public class SpikesHazard : MonoBehaviour
    {
        public int damage = 50;
        public float damageInterval = 1.0f;
        public float fps = 8f;

        Sprite[] frames;
        SpriteRenderer sprite;
        float animTime;
        float nextDamageTime;

        void Awake()
        {
            float floorY = transform.position.y;

            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 2;

            frames = Resources.LoadAll<Sprite>("Sprites/Spikes");
            if (frames != null && frames.Length > 0)
                sprite.sprite = frames[0];
            else
                sprite.sprite = SpriteBank.LoadSingle("Spikes");

            if (sprite.sprite != null && sprite.sprite.pixelsPerUnit > 1f)
                transform.localScale = Vector3.one * sprite.sprite.pixelsPerUnit;

            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;

            if (sprite.sprite != null)
            {
                Vector3 boundsSize = sprite.sprite.bounds.size;
                Vector3 boundsCenter = sprite.sprite.bounds.center;
                box.size = new Vector2(boundsSize.x * 0.8f, boundsSize.y * 0.7f);
                box.offset = new Vector2(boundsCenter.x, boundsCenter.y);
                SpriteBank.AlignSpriteBottom(transform, sprite.sprite, floorY);
            }
            else
            {
                box.size = new Vector2(20f, 28f);
                box.offset = new Vector2(0f, 14f);
            }
        }

        void Update()
        {
            if (sprite == null || frames == null || frames.Length <= 1)
                return;

            animTime += Time.deltaTime;
            int index = Mathf.FloorToInt(animTime * fps) % frames.Length;
            if (frames[index] != null)
                sprite.sprite = frames[index];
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
