using UnityEngine;

/// <summary>
/// Câmera que segue a Lila com suavização (SmoothDamp), olha um pouco à frente
/// na direção do movimento, respeita os limites da fase e treme ao levar dano.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothTime = 0.15f;
    public Vector2 offset = new Vector2(0f, 1.2f);
    public float lookAhead = 1.5f;
    public float minX, maxX, minY, maxY;

    static CameraFollow instance;
    Vector3 basePosition, velocity;
    float currentLook, shakeTime, shakeMagnitude;

    void Awake()
    {
        instance = this;
        basePosition = transform.position;
    }

    void Start() => SnapToTarget();

    void LateUpdate()
    {
        if (!FindTarget()) return;
        var player = PlayerController.Instance;
        float facing = player != null ? player.Facing : 1f;
        currentLook = Mathf.MoveTowards(currentLook, facing * lookAhead, 4f * Time.deltaTime);

        Vector3 desired = Clamp(new Vector3(target.position.x + offset.x + currentLook, target.position.y + offset.y, transform.position.z));
        basePosition = Vector3.SmoothDamp(basePosition, desired, ref velocity, smoothTime);

        Vector3 shake = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            shake = (Vector3)Random.insideUnitCircle * shakeMagnitude;
        }
        transform.position = basePosition + shake;
    }

    bool FindTarget()
    {
        if (target == null && PlayerController.Instance != null) target = PlayerController.Instance.transform;
        return target != null;
    }

    Vector3 Clamp(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, minX, Mathf.Max(minX, maxX));
        p.y = Mathf.Clamp(p.y, minY, Mathf.Max(minY, maxY));
        return p;
    }

    public void SnapToTarget()
    {
        if (!FindTarget()) return;
        basePosition = Clamp(new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z));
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
        instance.shakeTime = duration;
        instance.shakeMagnitude = magnitude;
    }
}
