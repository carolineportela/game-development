using UnityEngine;

namespace SugarRushGirl
{
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float smoothTime = 0.15f;
        [SerializeField] Vector2 offset = new Vector2(0f, 1.2f);
        [SerializeField] float lookAhead = 1.5f;
        [SerializeField] float lookAheadSpeed = 4f;
        [SerializeField] Vector2 minBounds;
        [SerializeField] Vector2 maxBounds;

        static CameraFollow instance;

        Vector3 basePosition, velocity;
        float currentLookAhead, shakeTimer, shakeMagnitude;

        void Awake()
        {
            instance = this;
            basePosition = transform.position;
        }

        void Start() => SnapToTarget();

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void LateUpdate()
        {
            if (!TryResolveTarget()) return;

            var player = PlayerController.Instance;
            float facing = player != null ? player.Facing : 1f;
            currentLookAhead = Mathf.MoveTowards(currentLookAhead, facing * lookAhead, lookAheadSpeed * Time.deltaTime);

            Vector3 desired = DesiredPosition(currentLookAhead);
            basePosition = Vector3.SmoothDamp(basePosition, desired, ref velocity, smoothTime);
            transform.position = basePosition + ShakeOffset();
        }

        Vector3 ShakeOffset()
        {
            if (shakeTimer <= 0f) return Vector3.zero;
            shakeTimer -= Time.unscaledDeltaTime;
            return Random.insideUnitCircle * shakeMagnitude;
        }

        Vector3 DesiredPosition(float extraX)
        {
            float x = Mathf.Clamp(target.position.x + offset.x + extraX, minBounds.x, Mathf.Max(minBounds.x, maxBounds.x));
            float y = Mathf.Clamp(target.position.y + offset.y, minBounds.y, Mathf.Max(minBounds.y, maxBounds.y));
            return new Vector3(x, y, transform.position.z);
        }

        bool TryResolveTarget()
        {
            if (target == null && PlayerController.Instance != null) target = PlayerController.Instance.transform;
            return target != null;
        }

        public void SnapToTarget()
        {
            if (!TryResolveTarget()) return;
            basePosition = DesiredPosition(0f);
            velocity = Vector3.zero;
            transform.position = basePosition;
        }

        public static void SnapNow()
        {
            if (instance != null) instance.SnapToTarget();
        }

        public static void Shake(float duration, float magnitude)
        {
            if (instance == null) return;
            instance.shakeTimer = duration;
            instance.shakeMagnitude = magnitude;
        }
    }
}
