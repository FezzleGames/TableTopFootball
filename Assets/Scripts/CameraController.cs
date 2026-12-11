using UnityEngine;

// A camera that follows play. It looks at a point on the pitch that
// glides after the ball. You can still take over:
//   WASD / arrow keys - look around (it drifts back once play moves)
//   mouse wheel       - zoom in and out
//   right-drag        - rotate and tilt around the point it's looking at
// It holds still while the left mouse button is down, so the view never
// shifts while you're aiming a flick or sliding your keeper.
// Behind the title screen (and at half and full time) it slowly circles
// the pitch, then swings back to its normal view for the match.
public class CameraController : MonoBehaviour
{
    [Header("Follow Play")]
    public bool followPlay = true;

    // How quickly the camera catches up with the ball (seconds)
    public float followSmoothTime = 0.35f;

    // Looks this many seconds ahead of a moving ball
    public float lookAhead = 0.25f;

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

    [Header("Replays")]
    // How much closer the camera gets during goal replays
    [Range(0.3f, 1f)]
    public float replayZoom = 0.65f;

    [Header("Menus")]
    // Set by the menus: slowly circle the pitch
    public bool attractMode = false;

    // Degrees a second while circling
    public float attractSpinSpeed = 5f;

    // How steeply it looks down while circling
    public float attractTilt = 35f;

    private float pitch;
    private float yaw;

    private float height;
    private float targetHeight;
    private float zoomFactor = 1f;

    // The point on the pitch the camera looks at
    private Vector3 focus;
    private Vector3 focusVelocity;

    // How far you've panned away from the ball
    private Vector3 panOffset;

    // Where you've steered the camera when not following play
    private Vector3 manualFocus;
    private bool wasFollowing;

    private Transform ball;
    private Rigidbody ballBody;
    private Vector3 lastBallPosition;

    // The normal match view, which it returns to after circling
    private float homeYaw;
    private float homePitch;
    private float homeHeight;
    private bool goingHome;
    private bool wasCircling;

    void Start()
    {
        pitch = transform.eulerAngles.x;

        if (pitch > 180f)
            pitch -= 360f;

        pitch = Mathf.Clamp(pitch, minTilt, maxTilt);
        yaw = transform.eulerAngles.y;

        // Start by looking at whatever is in the middle of the screen
        Plane pitchPlane = new Plane(Vector3.up, Vector3.zero);
        Ray centre = new Ray(transform.position, transform.forward);

        focus =
            pitchPlane.Raycast(centre, out float distance)
            ? centre.GetPoint(distance)
            : new Vector3(transform.position.x, 0f, transform.position.z);

        height = Mathf.Clamp(
            transform.position.y - focus.y,
            minHeight,
            maxHeight);

        targetHeight = height;

        homeYaw = yaw;
        homePitch = pitch;
        homeHeight = height;

        manualFocus = focus;
        wasFollowing = followPlay;

        BallController foundBall = FindAnyObjectByType<BallController>();

        if (foundBall != null)
        {
            ball = foundBall.transform;
            ballBody = foundBall.GetComponent<Rigidbody>();
            lastBallPosition = ball.position;
        }
    }

    // After everything else has moved this frame
    void LateUpdate()
    {
        if (attractMode)
        {
            CircleThePitch();
            PlaceCamera();

            wasCircling = true;
            return;
        }

        // Menus closed: swing back to the match view
        if (wasCircling)
        {
            wasCircling = false;
            goingHome = true;
            panOffset = Vector3.zero;
        }

        // The menus use the same keys, so the camera leaves them alone
        bool menuOpen =
            MenuManager.Instance != null &&
            MenuManager.Instance.IsMenuOpen;

        if (!menuOpen)
            RotateCamera();

        if (goingHome)
            GoHome();

        ZoomCamera(menuOpen);
        PanCamera(menuOpen);
        FollowFocus(menuOpen);
        PlaceCamera();
    }

    bool Replaying =>
        ReplayManager.Instance != null &&
        ReplayManager.Instance.IsPlaying;

    // A slow circle around the middle of the pitch
    void CircleThePitch()
    {
        float step = Time.unscaledDeltaTime;
        float ease = 1f - Mathf.Exp(-1.5f * step);

        yaw = Mathf.Repeat(yaw + attractSpinSpeed * step, 360f);
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(attractTilt, minTilt, maxTilt), ease);

        height = Mathf.Lerp(height, homeHeight, ease);
        targetHeight = height;
        zoomFactor = Mathf.Lerp(zoomFactor, 1f, ease);

        focus = Vector3.SmoothDamp(
            focus,
            PitchCentre(),
            ref focusVelocity,
            1f,
            Mathf.Infinity,
            step);
    }

    // Eases back to the view the camera started with
    void GoHome()
    {
        float ease = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime);

        yaw = Mathf.LerpAngle(yaw, homeYaw, ease);
        pitch = Mathf.Lerp(pitch, homePitch, ease);
        targetHeight = Mathf.Lerp(targetHeight, homeHeight, ease);

        if (Mathf.Abs(Mathf.DeltaAngle(yaw, homeYaw)) < 0.2f &&
            Mathf.Abs(pitch - homePitch) < 0.2f)
        {
            yaw = homeYaw;
            pitch = homePitch;
            goingHome = false;
        }
    }

    Vector3 PitchCentre()
    {
        BallBoundaries lines = BallBoundaries.Instance;

        if (lines == null)
            return Vector3.zero;

        return new Vector3(
            (lines.blueGoalLineX + lines.redGoalLineX) / 2f,
            0f,
            (lines.topTouchlineZ + lines.bottomTouchlineZ) / 2f);
    }

    void RotateCamera()
    {
        if (!Input.GetMouseButton(1))
            return;

        // Taking over stops the swing back
        goingHome = false;

        yaw += Input.GetAxis("Mouse X") * rotateSpeed;

        pitch = Mathf.Clamp(
            pitch - Input.GetAxis("Mouse Y") * rotateSpeed,
            minTilt,
            maxTilt);
    }

    void ZoomCamera(bool menuOpen)
    {
        float scroll =
            menuOpen
            ? 0f
            : Input.GetAxis("Mouse ScrollWheel");

        if (scroll != 0f)
            goingHome = false;

        targetHeight = Mathf.Clamp(
            targetHeight - scroll * zoomSpeed,
            minHeight,
            maxHeight);

        // Smooth rather than jumping a notch at a time
        float smoothing = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);

        height = Mathf.Lerp(height, targetHeight, smoothing);

        // Closer in for replays
        zoomFactor = Mathf.Lerp(
            zoomFactor,
            Replaying ? replayZoom : 1f,
            1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
    }

    void PanCamera(bool menuOpen)
    {
        float horizontal = menuOpen ? 0f : Input.GetAxis("Horizontal");
        float vertical = menuOpen ? 0f : Input.GetAxis("Vertical");

        // Pan along the ground, relative to the way the camera faces
        Vector3 forward = Flat(transform.forward).normalized;
        Vector3 right = Flat(transform.right).normalized;

        Vector3 move = forward * vertical + right * horizontal;

        if (move.sqrMagnitude > 1f)
            move.Normalize();

        panOffset += move * moveSpeed * Time.unscaledDeltaTime;

        if (!followPlay || ball == null)
            return;

        // The ball jumped (kick-off, restart, free kick): look at it again
        if ((ball.position - lastBallPosition).sqrMagnitude > 9f)
        {
            panOffset = Vector3.zero;
        }

        // Once play is moving, drift back to the ball
        bool ballMoving =
            ballBody != null &&
            !ballBody.isKinematic &&
            ballBody.linearVelocity.sqrMagnitude > 1f;

        if (ballMoving || Replaying)
        {
            panOffset = Vector3.Lerp(
                panOffset,
                Vector3.zero,
                1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        }

        lastBallPosition = ball.position;
    }

    void FollowFocus(bool menuOpen)
    {
        Vector3 target;

        if (followPlay && ball != null)
        {
            Vector3 ahead =
                ballBody != null && !ballBody.isKinematic
                ? Flat(ballBody.linearVelocity) * lookAhead
                : Vector3.zero;

            target = Flat(ball.position) + ahead + panOffset;
            target = ClampToPitch(target, 2f);
        }
        else
        {
            // Just switched off following: carry on from here
            if (wasFollowing)
                manualFocus = focus;

            manualFocus += panOffset;
            panOffset = Vector3.zero;

            manualFocus.x = Mathf.Clamp(manualFocus.x, minX, maxX);
            manualFocus.z = Mathf.Clamp(manualFocus.z, minZ, maxZ);

            target = manualFocus;
        }

        wasFollowing = followPlay && ball != null;

        // Hold still while aiming or sliding the keeper
        if (Input.GetMouseButton(0) && !Replaying && !menuOpen)
            return;

        focus = Vector3.SmoothDamp(
            focus,
            target,
            ref focusVelocity,
            followSmoothTime,
            Mathf.Infinity,
            Time.unscaledDeltaTime);
    }

    void PlaceCamera()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        float viewHeight = height * zoomFactor;

        float distance =
            viewHeight / Mathf.Sin(pitch * Mathf.Deg2Rad);

        transform.SetPositionAndRotation(
            focus - rotation * Vector3.forward * distance,
            rotation);
    }

    // Keeps the camera looking at (or just beyond) the pitch
    Vector3 ClampToPitch(Vector3 point, float margin)
    {
        BallBoundaries lines = BallBoundaries.Instance;

        if (lines == null)
        {
            point.x = Mathf.Clamp(point.x, minX, maxX);
            point.z = Mathf.Clamp(point.z, minZ, maxZ);
            return point;
        }

        point.x = Mathf.Clamp(
            point.x,
            lines.blueGoalLineX - margin,
            lines.redGoalLineX + margin);

        point.z = Mathf.Clamp(
            point.z,
            lines.topTouchlineZ - margin,
            lines.bottomTouchlineZ + margin);

        return point;
    }

    static Vector3 Flat(Vector3 v)
    {
        return new Vector3(v.x, 0f, v.z);
    }
}
