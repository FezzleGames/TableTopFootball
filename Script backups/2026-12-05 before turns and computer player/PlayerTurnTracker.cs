using UnityEngine;

public class PlayerTurnTracker : MonoBehaviour
{
    public bool hitBallThisTurn = false;

    // True from the moment this player is flicked until
    // the miss check a second later. Lets the ball tell a
    // real flick apart from the ball just bumping into us.
    public bool flickInProgress = false;

    // Set by the ball if this flick was one touch too many
    public bool touchFoulThisTurn = false;

    [Header("Restart Positioning")]
    public bool restartPositioningMode = false;

    private bool draggingPlayer = false;
    private bool restartPositionLocked = false;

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
        draggingPlayer = false;

        Debug.Log(
            gameObject.name +
            " RESTART POSITIONING ENABLED");
    }

    public bool IsReadyToRestart()
    {
        return restartPositionLocked;
    }

    public void CompleteRestart()
    {
        restartPositioningMode = false;
        restartPositionLocked = false;
        draggingPlayer = false;
    }

    // Called when this player is flicked
    public void StartTurn()
    {
        hitBallThisTurn = false;
        touchFoulThisTurn = false;
        flickInProgress = true;
    }

    // Called by the miss check a second after the flick
    public void EndTurn()
    {
        flickInProgress = false;
    }

    public void BallHit()
    {
        hitBallThisTurn = true;
    }
}
