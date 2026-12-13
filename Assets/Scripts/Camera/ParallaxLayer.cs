using UnityEngine;

/// <summary>
/// Efeito parallax: camadas do fundo andam mais devagar que a câmera,
/// dando sensação de profundidade. factor = 1 acompanha a câmera (bem longe), 0 fica parada.
/// </summary>
[DefaultExecutionOrder(100)]   // roda depois da câmera se mover
public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)] public float factorX = 0.5f;
    [Range(0f, 1f)] public float factorY = 0.9f;

    Transform cam;
    Vector3 startPosition, cameraStart;

    void Start()
    {
        cam = Camera.main.transform;
        startPosition = transform.position;
        cameraStart = cam.position;
    }

    void LateUpdate()
    {
        Vector3 delta = cam.position - cameraStart;
        transform.position = new Vector3(startPosition.x + delta.x * factorX, startPosition.y + delta.y * factorY, startPosition.z);
    }
}
