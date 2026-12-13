using UnityEngine;

namespace SugarRushGirl
{
    [DefaultExecutionOrder(100)]
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float factorX = 0.5f;
        [SerializeField, Range(0f, 1f)] float factorY = 0.9f;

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
}
