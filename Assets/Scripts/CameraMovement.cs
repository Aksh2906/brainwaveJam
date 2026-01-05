using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraMovement : MonoBehaviour
{
    [SerializeField] Transform player;

    const float MIN_X = 0f;
    const float MIN_Y = 0f;
    const float MAX_X = 512f;
    const float MAX_Y = 512f;

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();

        if (!cam.orthographic)
        {
            Debug.LogError("Camera must be orthographic.");
        }
    }

    void LateUpdate()
    {
        if (player == null) return;

        float camHeight = cam.orthographicSize;
        float camWidth = camHeight * cam.aspect;

        float minX = MIN_X + camWidth;
        float maxX = MAX_X - camWidth;
        float minY = MIN_Y + camHeight;
        float maxY = MAX_Y - camHeight;

        Vector3 targetPos = player.position;

        targetPos.x = Mathf.Clamp(targetPos.x, minX, maxX);
        targetPos.y = Mathf.Clamp(targetPos.y, minY, maxY);
        targetPos.z = transform.position.z; // keep camera Z

        transform.position = targetPos;
    }
}
