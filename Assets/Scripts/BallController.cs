using UnityEngine;

public class BallController : MonoBehaviour
{
    public string possessionTeam = "None";
    public string lastTouchTeam = "None";

    [Header("Three Touch Rule")]
    public int maxConsecutiveTouches = 3;

    // The player on a run of touches in a row, and how many.
    // Visible in the Inspector so you can watch it in play.
    public PlayerTurnTracker touchStreakPlayer;
    public int touchStreakCount = 0;

    // A throw-in on its way: the player who took it, until the ball
    // touches anyone else or the flick has played out. A goal can't
    // be scored straight from a throw-in (see GoalZone).
    private GameObject throwInTaker;

    public bool StraightFromThrowIn => throwInTaker != null;

    [Header("Feel")]
    [Tooltip("How lively the ball comes off players and posts: 0 is dead, 1 is a full bounce")]
    [Range(0f, 1f)]
    public float bounce = 0.6f;

    [Tooltip("The cloth's steady drag on the rolling ball (speed lost each second). It keeps its pace, then stops cleanly.")]
    public float rollingResistance = 2.8f;

    [Tooltip("Used in place of the Rigidbody's Linear and Angular Damping")]
    public float damping = 0.15f;

    // Knocks gentler than this (the speed they meet at) don't
    // bounce, like Unity's own Bounce Threshold
    private const float BounceFrom = 2f;

    private Rigidbody body;

    // Height of the ball's centre when it sits on the cloth
    private float restHeight = 0.2f;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        ApplyDamping();

        SphereCollider sphere = GetComponent<SphereCollider>();

        if (sphere != null)
            restHeight = sphere.radius * Mathf.Abs(transform.lossyScale.y);
    }

    // Changes made in the Inspector during play take effect at once
    void OnValidate()
    {
        if (Application.isPlaying)
            ApplyDamping();
    }

    void ApplyDamping()
    {
        if (body == null)
            return;

        body.linearDamping = damping;
        body.angularDamping = damping;
    }

    // Rolling resistance: a steady slowing, as the cloth drags on the
    // ball. Damping alone halves the speed every second or so, which
    // leaves the ball creeping along for ages before it stops.
    void FixedUpdate()
    {
        if (body == null || body.isKinematic || rollingResistance <= 0f)
            return;

        // Only on the cloth, not in the air
        if (transform.position.y > restHeight + 0.05f)
            return;

        Vector3 velocity = body.linearVelocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;

        if (speed < 0.0001f)
            return;

        float keep =
            Mathf.Max(0f, speed - rollingResistance * Time.fixedDeltaTime) / speed;

        body.linearVelocity = new Vector3(velocity.x * keep, velocity.y, velocity.z * keep);
        body.angularVelocity *= keep;
    }

    private void OnCollisionEnter(Collision collision)
    {
        BounceOff(collision);

        TeamTagging teamTag =
            collision.gameObject.GetComponent<TeamTagging>();

        if (teamTag != null)
        {
            possessionTeam =
                teamTag.team.ToString();

            lastTouchTeam =
                teamTag.team.ToString();

            Debug.Log(
                "POSSESSION = " +
                possessionTeam
            );
        }

        PlayerTurnTracker tracker =
            collision.gameObject.GetComponent<PlayerTurnTracker>();

        // Someone other than the thrower has touched a throw-in,
        // so it can go in now
        if ((tracker != null || teamTag != null) &&
            collision.gameObject != throwInTaker)
        {
            throwInTaker = null;
        }

        bool flickTouch = false;

        if (tracker != null)
        {
            // The player who was just flicked, reaching the
            // ball for the first time on this flick
            flickTouch =
                tracker.flickInProgress &&
                !tracker.hitBallThisTurn;

            tracker.BallHit();
        }

        if (flickTouch)
        {
            RegisterFlickTouch(tracker);

            // Lets the turn system spot a foul right here, so the
            // ball can be brought back to this spot for the free kick
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnFlickTouchedBall(
                    tracker,
                    transform.position);
            }
        }
        else if ((tracker != null || teamTag != null) &&
                 tracker != touchStreakPlayer)
        {
            // The ball hit a different player, so the
            // run of touches is broken
            ResetTouchStreak();
        }
    }

    void RegisterFlickTouch(
        PlayerTurnTracker player)
    {
        if (player == touchStreakPlayer)
        {
            touchStreakCount++;
        }
        else
        {
            touchStreakPlayer = player;
            touchStreakCount = 1;
        }

        Debug.Log(
            player.name +
            " TOUCH COUNT = " +
            touchStreakCount
        );

        if (touchStreakCount > maxConsecutiveTouches)
        {
            // One touch too many. The ball is handed over a
            // second later, once this flick has finished (see
            // PlayerFlick.CheckMissedBall) - doing it now would
            // just be undone by the next bump from this player.
            player.touchFoulThisTurn = true;

            Debug.Log(
                player.name +
                " TOUCHED IT TOO MANY TIMES IN A ROW"
            );

            ResetTouchStreak();
        }
    }

    public void ResetTouchStreak()
    {
        touchStreakPlayer = null;
        touchStreakCount = 0;
    }

    // The taker has just flicked a throw-in
    public void ThrowInTaken(GameObject taker)
    {
        throwInTaker = taker;
    }

    // The throw-in's flick has played out (or play was stopped)
    public void ThrowInOver()
    {
        throwInTaker = null;
    }

    // The bounce off players and posts. Unity's own bounce isn't used:
    // a player hitting the ball also pushes it down into the cloth, so
    // the ball would hop. Instead the physics stops the ball dead against
    // what it hit (there's no bounce in the materials) and this adds back
    // a share of that, sideways only. What it hit gets the equal and
    // opposite push.
    void BounceOff(Collision collision)
    {
        if (bounce <= 0f ||
            body == null ||
            body.isKinematic ||
            (body.constraints & RigidbodyConstraints.FreezePosition) != 0 ||
            collision.contactCount == 0)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);

        // Landing on the cloth, not a knock from the side
        if (Mathf.Abs(contact.normal.y) > 0.7f)
            return;

        Vector3 away = transform.position - contact.point;
        away.y = 0f;

        if (away.sqrMagnitude < 0.000001f)
            return;

        away.Normalize();

        Rigidbody other = collision.rigidbody;

        bool otherMoves =
            other != null &&
            !other.isKinematic &&
            (other.constraints & RigidbodyConstraints.FreezePosition) == 0;

        // The push that stopped them closing tells how hard they met
        float push = collision.impulse.magnitude;

        float sharedMass =
            otherMoves
            ? body.mass * other.mass / (body.mass + other.mass)
            : body.mass;

        if (push <= 0f || push / sharedMass < BounceFrom)
            return;

        Vector3 kick = away * (push * bounce);

        body.AddForce(kick, ForceMode.Impulse);

        if (otherMoves)
            other.AddForce(-kick, ForceMode.Impulse);
    }
}
