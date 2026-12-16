using UnityEngine;

namespace Zaliczenie
{
    public class GoalFlag : MonoBehaviour
    {
        void Awake()
        {
            BoxCollider2D trigger = gameObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.8f, 1.5f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
                return;

            Hud hud = FindObjectOfType<Hud>();
            if (hud != null)
                hud.OpenRiddleAtFinish();
        }
    }
}
