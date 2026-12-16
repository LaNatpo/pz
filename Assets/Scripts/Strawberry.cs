using UnityEngine;

namespace Zaliczenie
{
    public class Strawberry : MonoBehaviour
    {
        public int heal = 1000;

        Sprite[] frames;
        SpriteRenderer sprite;
        float time;

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (sprite == null)
                sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 1;

            frames = Resources.LoadAll<Sprite>("Sprites/Heart_Heal");
            if (frames == null || frames.Length == 0 || frames[0] == null)
            {
                Sprite single = SpriteBank.LoadSingle("Heart_Heal");
                frames = single != null ? new Sprite[] { single } : null;
            }

            if (frames == null || frames.Length == 0)
                frames = SpriteBank.SliceHorizontal("Strawberry", 32, 32);
            if (frames == null)
                frames = new Sprite[0];

            if (frames.Length > 0 && frames[0] != null)
                sprite.sprite = frames[0];

            float spriteScale = 1f;
            if (sprite.sprite != null && sprite.sprite.pixelsPerUnit > 1f)
            {
                spriteScale = sprite.sprite.pixelsPerUnit;
                transform.localScale = Vector3.one * spriteScale;
            }

            CapsuleCollider2D capsule = GetComponent<CapsuleCollider2D>();
            if (capsule == null)
                capsule = gameObject.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(12f / spriteScale, 16f / spriteScale);
            capsule.isTrigger = true;
        }

        void Update()
        {
            if (sprite == null || frames == null || frames.Length == 0)
                return;

            time += Time.deltaTime;
            int index = (int)(time * 13f) % frames.Length;
            if (frames[index] != null)
                sprite.sprite = frames[index];
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || !other.CompareTag("Player"))
                return;

            Health health = other.GetComponent<Health>();
            if (health == null)
                return;

            health.Heal(heal);
            Destroy(gameObject);
        }
    }
}
