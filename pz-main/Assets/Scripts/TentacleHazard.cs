using UnityEngine;

namespace Zaliczenie
{
    public class TentacleHazard : MonoBehaviour
    {
        public string animatedResource = "Sprites/Tentacle_idle"; // Ścieżka do pliku Aseprite z 17 klatkami
        public string fallbackSprite = "tentacle";                // Zapasowy pojedynczy sprite .png
        public float fps = 12f;                                   // Prędkość animacji klatkowej
        public int damage = 100;                                  // Obrażenia na uderzenie (gracz ma 1000 HP)
        public float damageInterval = 1.0f;                       // Przerwa między uderzeniami (w sekundach)

        Sprite[] frames;
        SpriteRenderer sprite;
        float animTime;
        float nextDamageTime;
        Vector3 baseScale = Vector3.one;

        void Awake()
        {
            sprite = gameObject.AddComponent<SpriteRenderer>();
            sprite.sortingOrder = 2;

            // Ładujemy wszystkie klatki bezpośrednio z pliku Aseprite
            frames = Resources.LoadAll<Sprite>(animatedResource);
            if (frames != null && frames.Length > 0)
            {
                sprite.sprite = frames[0];
            }
            else
            {
                // Jeśli nie znaleziono klatek, ładujemy pojedynczy obrazek tentacle.png
                sprite.sprite = SpriteBank.LoadSingle(fallbackSprite);
            }

            if (sprite.sprite != null)
            {
                // Automatyczne skalowanie, jeśli plik ma Pixels Per Unit = 100 zamiast 1
                float ppu = sprite.sprite.pixelsPerUnit > 1f ? sprite.sprite.pixelsPerUnit : 1f;
                baseScale = Vector3.one * ppu;
                transform.localScale = baseScale;

                BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                // Dopasowujemy hitbox w lokalnych współrzędnych sprite'a
                box.size = new Vector2(sprite.sprite.bounds.size.x * 0.65f, sprite.sprite.bounds.size.y * 0.85f);
                box.offset = new Vector2(0f, sprite.sprite.bounds.center.y);
            }
        }

               void Update()
        {
            if (frames != null && frames.Length > 1)
            {
                // Odtwarzamy animację poklatkową bez zmiany skali, aby macka nie podskakiwała
                animTime += Time.deltaTime;
                int index = Mathf.FloorToInt(animTime * fps) % frames.Length;
                sprite.sprite = frames[index];
            }
            else
            {
                // Delikatne falowanie tylko wtedy, gdy jest 1 statyczna klatka
                animTime += Time.deltaTime;
                float wave = Mathf.Sin(animTime * 4f) * 0.06f;
                transform.localScale = new Vector3(
                    baseScale.x * (1f - wave * 0.5f),
                    baseScale.y * (1f + wave),
                    1f);
            }
        }


        void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || Time.time < nextDamageTime)
                return;

            nextDamageTime = Time.time + damageInterval;

            // Pobieramy komponent Health gracza i zadajemy obrażenia
            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth != null)
            {
                playerHealth.DamageTaken(damage);
            }
        }
    }
}
