using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 20f;

    [Header("Zoom")]
    public float zoomSpeed = 5f;
    public float minHeight = 5f;
    public float maxHeight = 50f;

    [Header("Rotation")]
    public float rotateSpeed = 3f;
    public float minTilt = 15f;
    public float maxTilt = 80f;

    [Header("Pitch Limits")]
    public float minX = -100f;
    public float maxX = 100f;
    public float minZ = -100f;
    public float maxZ = 100f;

    private float pitch;

    void Start()
    {
        pitch = transform.eulerAngles.x;

        if (pitch > 180f)
        {
            pitch -= 360f;
        }
    }

    void Update()
    {
        MoveCamera();
        ZoomCamera();
        RotateCamera();
    }

    void MoveCamera()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 moveDirection =
            transform.forward * vertical +
            transform.right * horizontal;

        moveDirection.y = 0f;

        transform.position +=
            moveDirection.normalized *
            moveSpeed *
            Time.deltaTime;

        transform.position = new Vector3(
            Mathf.Clamp(transform.position.x, minX, maxX),
            transform.position.y,
            Mathf.Clamp(transform.position.z, minZ, maxZ)
        );
    }

    void ZoomCamera()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        Vector3 position = transform.position;

        // Faster zoom
        position.y -= scroll * zoomSpeed;

        position.y = Mathf.Clamp(
            position.y,
            minHeight,
            maxHeight
        );

        transform.position = position;
    }

    void RotateCamera()
    {
        if (Input.GetMouseButton(1))
        {
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");

            // Rotate left/right
            transform.Rotate(
                Vector3.up,
                mouseX * rotateSpeed,
                Space.World
            );

            // Tilt up/down
            pitch -= mouseY * rotateSpeed;

            pitch = Mathf.Clamp(
                pitch,
                minTilt,
                maxTilt
            );

            transform.eulerAngles = new Vector3(
                pitch,
                transform.eulerAngles.y,
                0f
            );
        }
    }
}