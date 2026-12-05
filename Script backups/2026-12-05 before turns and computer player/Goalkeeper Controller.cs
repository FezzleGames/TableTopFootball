using UnityEngine;

public class GoalkeeperController : MonoBehaviour
{
    [Header("Keeper Movement")]
    // How fast the keeper slides along his line,
    // in units per second
    public float movementSpeed = 8f;
    public float movementRange = 3.2f;

    [Header("Goal Kick")]
    public bool goalKickMode = false;

    private bool keeperSelected = false;
    private bool draggingKeeper = false;
    private bool keeperPositionLocked = false;

    private Camera gameCamera;

    private float fixedX;
    private float fixedY;
    private float homeZ;

    private Vector3 homePosition;

    void Awake()
    {
        // Remember the keeper's spot on his line. Done in Awake
        // so it is ready before the first kick-off resets him.
        fixedX = transform.position.x;
        fixedY = transform.position.y;
        homeZ = transform.position.z;

        homePosition = transform.position;
    }

    void Start()
    {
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
        // Normal keeper movement: slide along the goal
        // line, following the mouse pointer
        if (!goalKickMode)
        {
            if (!keeperSelected)
                return;

            if (!GetMousePointOnPitch(
                out Vector3 mousePoint))
            {
                return;
            }

            float targetZ = Mathf.Clamp(
                mousePoint.z,
                homeZ - movementRange,
                homeZ + movementRange
            );

            float newZ = Mathf.MoveTowards(
                transform.position.z,
                targetZ,
                movementSpeed * Time.deltaTime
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
            if (GetMousePointOnPitch(
                out Vector3 point))
            {
                transform.position =
                    new Vector3(
                        point.x,
                        fixedY,
                        point.z
                    );
            }
        }
    }

    // Where the mouse pointer is on the pitch,
    // at the keeper's height
    bool GetMousePointOnPitch(out Vector3 point)
    {
        point = Vector3.zero;

        if (gameCamera == null)
            return false;

        Ray ray =
            gameCamera.ScreenPointToRay(
                Input.mousePosition
            );

        Plane plane =
            new Plane(
                Vector3.up,
                new Vector3(0f, fixedY, 0f)
            );

        if (!plane.Raycast(
            ray,
            out float distance))
        {
            return false;
        }

        point = ray.GetPoint(distance);

        return true;
    }

    public void EnableGoalKickMode()
    {
        goalKickMode = true;

        draggingKeeper = false;
        keeperPositionLocked = false;
        keeperSelected = false;

        Debug.Log(
            gameObject.name +
            " GOAL KICK MODE ENABLED"
        );
    }

    public bool IsReadyToKick()
    {
        return keeperPositionLocked;
    }

    // Puts the keeper back on his line, standing still, and
    // cancels any goal kick or slide that was in progress
    public void ReturnToGoal()
    {
        goalKickMode = false;

        draggingKeeper = false;
        keeperPositionLocked = false;
        keeperSelected = false;

        transform.position = homePosition;

        Rigidbody rb =
            GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public void GoalKickCompleted()
    {
        ReturnToGoal();

        Debug.Log(
            gameObject.name +
            " RETURNED TO GOAL"
        );
    }
}
