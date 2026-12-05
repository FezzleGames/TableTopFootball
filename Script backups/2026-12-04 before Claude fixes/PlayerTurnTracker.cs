using UnityEngine;

public class PlayerTurnTracker : MonoBehaviour
{
    public bool hitBallThisTurn = false;
    public int touchCount = 0;

    [Header("Restart Positioning")]
    public bool restartPositioningMode = false;

    private bool draggingPlayer = false;
    private bool restartPositionLocked = false;
    private bool justPositioned = false;

    private Camera gameCamera;

    void Start()
    {
        gameCamera =
            FindAnyObjectByType<Camera>();
    }

    void OnMouseDown()
    {
        if (restartPositioningMode &&
            !restartPositionLocked)
        {
            draggingPlayer = true;

            Debug.Log(
                gameObject.name +
                " RESTART DRAG STARTED");
        }
    }

    void OnMouseUp()
    {
        if (draggingPlayer)
        {
            draggingPlayer = false;

            restartPositionLocked = true;
            justPositioned = true;

            Debug.Log(
                gameObject.name +
                " RESTART POSITION LOCKED");

            if (RestartManager.Instance != null)
            {
                RestartManager.Instance
                    .CompleteMove();
            }
        }
    }

    void Update()
    {
        if (!draggingPlayer)
            return;

        Ray ray =
            gameCamera.ScreenPointToRay(
                Input.mousePosition);

        Plane plane =
            new Plane(
                Vector3.up,
                Vector3.zero);

        if (plane.Raycast(
            ray,
            out float distance))
        {
            Vector3 point =
                ray.GetPoint(distance);

            transform.position =
                new Vector3(
                    point.x,
                    transform.position.y,
                    point.z);
        }
    }

    public void EnableRestartPositioning()
    {
        restartPositioningMode = true;
        restartPositionLocked = false;
        justPositioned = false;

        Debug.Log(
            gameObject.name +
            " RESTART POSITIONING ENABLED");
    }

    public bool IsReadyToRestart()
    {
        return restartPositionLocked;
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

    public void CompleteRestart()
    {
        restartPositioningMode = false;
        restartPositionLocked = false;
        justPositioned = false;
    }

    public void StartTurn()
    {
        hitBallThisTurn = false;
    }

    public void BallHit()
    {
        hitBallThisTurn = true;
    }

    public void RegisterTouch()
    {
        touchCount++;

        Debug.Log(
            gameObject.name +
            " TOUCH COUNT = " +
            touchCount);
    }

    public void ResetTouches()
    {
        touchCount = 0;
    }
}