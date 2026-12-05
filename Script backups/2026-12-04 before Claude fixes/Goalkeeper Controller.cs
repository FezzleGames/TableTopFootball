using UnityEngine;

public class GoalkeeperController : MonoBehaviour
{
    [Header("Keeper Movement")]
    public float movementSpeed = 8f;
    public float movementRange = 3.2f;

    [Header("Goal Kick")]
    public bool goalKickMode = false;

    private bool keeperSelected = false;
    private bool draggingKeeper = false;
    private bool keeperPositionLocked = false;
    private bool justPositioned = false;

    private Camera gameCamera;

    private float fixedX;
    private float fixedY;
    private float homeZ;

    private Vector3 homePosition;

    void Start()
    {
        fixedX = transform.position.x;
        fixedY = transform.position.y;
        homeZ = transform.position.z;

        homePosition = transform.position;

        gameCamera = FindAnyObjectByType<Camera>();
    }

    void OnMouseDown()
    {
        // Goal kick positioning phase
        if (goalKickMode && !keeperPositionLocked)
        {
            draggingKeeper = true;

            Debug.Log(
                gameObject.name +
                " GOAL KICK DRAG STARTED"
            );

            return;
        }

        // Goal kick ready to flick
        if (goalKickMode && keeperPositionLocked)
        {
            return;
        }

        keeperSelected = true;
    }

    void OnMouseUp()
    {
        // Finished positioning
        if (goalKickMode && draggingKeeper)
        {
            draggingKeeper = false;

            keeperPositionLocked = true;
            justPositioned = true;

            Debug.Log(
                gameObject.name +
                " POSITION LOCKED"
            );

            return;
        }

        keeperSelected = false;
    }

    void Update()
    {
        // Normal keeper movement
        if (!goalKickMode)
        {
            if (!keeperSelected)
                return;

            float move =
                Input.GetAxis("Mouse X");

            float newZ =
                transform.position.z +
                (move * movementSpeed);

            newZ = Mathf.Clamp(
                newZ,
                homeZ - movementRange,
                homeZ + movementRange
            );

            transform.position =
                new Vector3(
                    fixedX,
                    fixedY,
                    newZ
                );

            return;
        }

        // Goal kick positioning
        if (draggingKeeper)
        {
            Ray ray =
                gameCamera.ScreenPointToRay(
                    Input.mousePosition
                );

            Plane plane =
                new Plane(
                    Vector3.up,
                    Vector3.zero
                );

            if (plane.Raycast(
                ray,
                out float distance))
            {
                Vector3 point =
                    ray.GetPoint(distance);

                transform.position =
                    new Vector3(
                        point.x,
                        fixedY,
                        point.z
                    );
            }
        }
    }

    public void EnableGoalKickMode()
    {
        goalKickMode = true;

        draggingKeeper = false;
        keeperPositionLocked = false;
        justPositioned = false;

        Debug.Log(
            gameObject.name +
            " GOAL KICK MODE ENABLED"
        );
    }

    public bool IsReadyToKick()
    {
        return keeperPositionLocked;
    }

    public bool ConsumePositionedFlag()
    {
        if (justPositioned)
        {
            justPositioned = false;
            return true;
        }

        return false;
    }

    public void GoalKickCompleted()
    {
        goalKickMode = false;

        draggingKeeper = false;
        keeperPositionLocked = false;
        keeperSelected = false;
        justPositioned = false;

        transform.position = homePosition;

        Rigidbody rb =
            GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        Debug.Log(
            gameObject.name +
            " RETURNED TO GOAL"
        );
    }
}