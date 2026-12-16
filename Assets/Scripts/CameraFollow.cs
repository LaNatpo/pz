using UnityEngine;

namespace Zaliczenie
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float levelMinX;
        public float levelMaxX = 1000f;
        public float fixedY = 80f;

        Camera view;

        void Awake()
        {
            view = GetComponent<Camera>();
        }

        public void ResetToStart()
        {
            if (view == null)
                view = GetComponent<Camera>();

            float halfWidth = view != null ? view.orthographicSize * view.aspect : 180f;
            transform.position = new Vector3(levelMinX + halfWidth, fixedY, -10f);
        }

        void LateUpdate()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    target = player.transform;
            }

            if (target == null || view == null)
                return;

            float halfWidth = view.orthographicSize * view.aspect;
            float minCameraX = levelMinX + halfWidth;
            float maxCameraX = levelMaxX - halfWidth;
            if (maxCameraX < minCameraX)
                maxCameraX = minCameraX;

            // Kamera podąża za graczem zarówno w prawo, jak i w lewo (wstecz)
            float cameraX = Mathf.Clamp(target.position.x, minCameraX, maxCameraX);
            transform.position = new Vector3(cameraX, fixedY, -10f);

            // Blokujemy gracza tylko na samym początku poziomu (lewa krawędź mapy)
            float leftEdge = levelMinX + 10f;
            if (target.position.x < leftEdge)
            {
                Vector3 stuck = target.position;
                stuck.x = leftEdge;
                target.position = stuck;
                Rigidbody2D body = target.GetComponent<Rigidbody2D>();
                if (body != null && body.linearVelocity.x < 0f)
                {
                    Vector2 velocity = body.linearVelocity;
                    velocity.x = 0f;
                    body.linearVelocity = velocity;
                }
            }
        }
    }
}
