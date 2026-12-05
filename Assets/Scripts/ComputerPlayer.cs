using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A computer opponent. It plays MatchManager's computer team using
// exactly the same flicks a person would (PlayerFlick.FlickFromCode),
// so it follows all the same rules - it just picks the direction and
// power itself, with some error depending on Computer Skill.
public class ComputerPlayer : MonoBehaviour
{
    [Header("Feel")]
    public float minThinkTime = 0.8f;
    public float maxThinkTime = 1.6f;

    [Header("Physics Estimates")]
    // How fast a sliding player slows down (friction 0.6 x gravity)
    public float slideDeceleration = 5.9f;

    // Share of the player's speed the ball picks up when hit
    public float ballSpeedShare = 0.8f;

    // The ball rolls roughly this far for each unit of speed
    public float ballRollPerSpeed = 2f;

    [Header("Tactics")]
    public float shootingRange = 13f;

    private class Piece
    {
        public PlayerFlick flick;
        public Rigidbody body;
        public PlayerTurnTracker tracker;
        public TeamTagging.Team team;

        public Vector3 Position => flick.transform.position;
    }

    private class Plan
    {
        public Piece piece;
        public Vector3 direction;
        public float power;
        public float score;
    }

    private readonly List<Piece> outfield = new List<Piece>();
    private GoalkeeperController[] keepers;
    private GoalZone[] goals;

    private BallController ball;
    private Rigidbody ballRb;

    private float playerRadius = 0.3f;
    private float ballRadius = 0.2f;

    private int lastTurnHandled = -1;
    private bool busy;
    private Plan best;

    bool Active =>
        MatchManager.Instance != null &&
        MatchManager.Instance.playAgainstComputer &&
        TurnManager.Instance != null &&
        ball != null;

    TeamTagging.Team MyTeam => MatchManager.Instance.computerTeam;

    float Skill => Mathf.Clamp01(MatchManager.Instance.computerSkill);

    void Start()
    {
        ball = FindAnyObjectByType<BallController>();

        if (ball != null)
        {
            ballRb = ball.GetComponent<Rigidbody>();

            Collider ballCollider = ball.GetComponent<Collider>();

            if (ballCollider != null)
                ballRadius = ballCollider.bounds.extents.x;
        }

        // Outfield players only - keepers are handled separately
        foreach (PlayerFlick flick in FindObjectsByType<PlayerFlick>())
        {
            TeamTagging tag = flick.GetComponent<TeamTagging>();

            if (tag == null ||
                flick.GetComponent<GoalkeeperController>() != null)
            {
                continue;
            }

            Piece piece = new Piece
            {
                flick = flick,
                body = flick.GetComponent<Rigidbody>(),
                tracker = flick.GetComponent<PlayerTurnTracker>(),
                team = tag.team
            };

            if (piece.body == null)
                continue;

            outfield.Add(piece);

            Collider playerCollider = flick.GetComponent<Collider>();

            if (playerCollider != null)
                playerRadius = playerCollider.bounds.extents.x;
        }

        keepers = FindObjectsByType<GoalkeeperController>();
        goals = FindObjectsByType<GoalZone>();
    }

    void Update()
    {
        if (!Active)
            return;

        DriveKeeper();

        if (busy)
            return;

        TurnManager turns = TurnManager.Instance;

        bool myTurn =
            (turns.phase == TurnManager.Phase.Attack ||
             turns.phase == TurnManager.Phase.Defend) &&
            turns.TeamToAct == MyTeam;

        if (myTurn && turns.turnNumber != lastTurnHandled)
        {
            lastTurnHandled = turns.turnNumber;
            StartCoroutine(TakeTurn(turns.turnNumber));
        }
    }

    IEnumerator TakeTurn(int turn)
    {
        busy = true;

        // A short pause so it feels like someone is thinking
        yield return new WaitForSeconds(
            Random.Range(minThinkTime, maxThinkTime));

        TurnManager turns = TurnManager.Instance;

        if (Active && turns.turnNumber == turn)
        {
            if (turns.phase == TurnManager.Phase.Defend)
                DefensiveFlick();
            else if (turns.restartPending)
                yield return StartCoroutine(TakeRestart(turn));
            else
                AttackingFlick();
        }

        busy = false;
    }

    // ---------------- Attacking ----------------

    void AttackingFlick()
    {
        Vector3 ballPos = ball.transform.position;

        Vector3 goal = GoalMouth(true, out float halfWidth);
        float forward = Mathf.Sign(goal.x - ballPos.x);
        float toGoal = Mathf.Abs(goal.x - ballPos.x);

        best = null;

        // Option 1: shoot
        if (toGoal < shootingRange)
        {
            Vector3 target = ShotTarget(goal, halfWidth);
            float value = 3f + (shootingRange - toGoal) * 0.15f;

            if (BallPathBlocked(ballPos, target))
                value -= 2f;

            Consider(ballPos, target, 13f, value, null);
        }

        // Option 2: pass to a team-mate further forward
        foreach (Piece mate in outfield)
        {
            if (mate.team != MyTeam)
                continue;

            Vector3 matePos = mate.Position;
            float gain = (matePos.x - ballPos.x) * forward;
            float distance = Flat(matePos - ballPos).magnitude;

            if (gain < 1f || distance < 3f || distance > 16f)
                continue;

            if (BallPathBlocked(ballPos, matePos))
                continue;

            float ballSpeed = distance / ballRollPerSpeed + 1.5f;

            Consider(ballPos, matePos, ballSpeed, 1f + gain * 0.12f, mate);
        }

        // Option 3: push the ball on towards goal
        Vector3 push = new Vector3(
            ballPos.x + forward * 6f,
            ballPos.y,
            Mathf.Clamp(Mathf.Lerp(ballPos.z, goal.z, 0.3f), -14f, 14f));

        Consider(ballPos, push, 5f, 0.5f, null);

        if (best != null &&
            best.piece.flick.FlickFromCode(
                AddAimError(best.direction),
                AddPowerError(best.power)))
        {
            return;
        }

        FallbackFlick(ballPos);
    }

    // Finds the best player to send the ball to target, and keeps
    // the plan if it beats the best one so far
    void Consider(
        Vector3 ballPos,
        Vector3 target,
        float ballSpeed,
        float optionValue,
        Piece notThisPlayer)
    {
        foreach (Piece piece in outfield)
        {
            if (piece.team != MyTeam || piece == notThisPlayer)
                continue;

            // Don't make the same player touch it a 4th time in a row
            if (AtTouchLimit(piece))
                continue;

            if (!PlanStrike(piece, ballPos, target, ballSpeed,
                    out Vector3 direction, out float power, out float score))
            {
                continue;
            }

            score += optionValue;

            if (best == null || score > best.score)
            {
                best = new Plan
                {
                    piece = piece,
                    direction = direction,
                    power = power,
                    score = score
                };
            }
        }
    }

    // Works out how to flick this player so it hits the ball
    // towards target. To send the ball that way, the player must
    // reach the spot just behind the ball, on the far side from target.
    bool PlanStrike(
        Piece piece,
        Vector3 ballPos,
        Vector3 target,
        float ballSpeed,
        out Vector3 direction,
        out float power,
        out float score)
    {
        direction = Vector3.zero;
        power = 0f;
        score = 0f;

        Vector3 pos = piece.Position;
        Vector3 ballDirection = Flat(target - ballPos).normalized;

        if (ballDirection == Vector3.zero)
            return false;

        // Already up against the ball: a flick can only push it
        // straight away from this player, so only do that when it
        // sends the ball roughly where we want
        Vector3 toBall = Flat(ballPos - pos);

        if (toBall.magnitude < playerRadius + ballRadius + 0.05f)
        {
            direction = toBall.normalized;

            if (Vector3.Angle(direction, ballDirection) > 25f)
                return false;

            // Someone right behind the ball would stop the push
            if (PathBlocked(piece, pos, direction, 1.2f, true))
                return false;

            power = Mathf.Min(
                ballSpeed / ballSpeedShare * piece.body.mass,
                piece.flick.maxPower);

            score = 1.5f;

            return true;
        }

        Vector3 hitPoint =
            ballPos - ballDirection * (playerRadius + ballRadius);

        Vector3 toHit = Flat(hitPoint - pos);
        float distance = toHit.magnitude;

        if (distance < 0.05f)
        {
            direction = ballDirection;
            distance = 0.05f;
        }
        else
        {
            direction = toHit / distance;
        }

        // How far off a straight-on hit this is
        float cut = Vector3.Angle(direction, ballDirection);

        if (cut > 65f || distance > 16f)
            return false;

        if (PathBlocked(piece, pos, direction, distance, false))
            return false;

        // A glancing hit passes on less speed
        float straightness =
            Mathf.Max(Mathf.Cos(cut * Mathf.Deg2Rad), 0.4f);

        float arriveSpeed =
            ballSpeed / (ballSpeedShare * straightness);

        float launch = LaunchSpeed(
            distance,
            arriveSpeed,
            piece.body.linearDamping);

        power = launch * piece.body.mass;

        bool cannotReach = power > piece.flick.maxPower * 1.05f;

        power = Mathf.Min(power, piece.flick.maxPower);

        score =
            straightness * 2f -
            distance * 0.12f -
            (cannotReach ? 1.5f : 0f);

        return true;
    }

    // Last resort: hit the ball with the nearest player.
    // If even that isn't possible, hand the ball over so the
    // game can never get stuck waiting for the computer.
    void FallbackFlick(Vector3 ballPos)
    {
        Piece nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (Piece piece in outfield)
        {
            // Never use a player who'd be making a 4th touch in a row
            if (piece.team != MyTeam || AtTouchLimit(piece))
                continue;

            float distance = Flat(ballPos - piece.Position).magnitude;

            if (distance < nearestDistance)
            {
                nearest = piece;
                nearestDistance = distance;
            }
        }

        if (nearest != null &&
            nearest.flick.FlickFromCode(
                Flat(ballPos - nearest.Position),
                nearest.flick.maxPower * 0.7f))
        {
            return;
        }

        Debug.LogWarning(
            "COMPUTER COULD NOT FLICK - HANDING OVER");

        TurnManager.Instance.HandBallTo(
            TurnManager.Other(MyTeam));
    }

    // ---------------- Defending ----------------

    void DefensiveFlick()
    {
        TurnManager turns = TurnManager.Instance;

        // Weaker computers often don't bother
        if (Random.value > Mathf.Lerp(0.4f, 0.9f, Skill))
        {
            turns.SkipDefensiveFlick();
            return;
        }

        Vector3 ballPos = ball.transform.position;
        Vector3 ownGoal = GoalMouth(false, out _);
        Vector3 ballToGoal = Flat(ownGoal - ballPos);

        if (ballToGoal.magnitude < 3f)
        {
            turns.SkipDefensiveFlick();
            return;
        }

        // Get a player in the way, between the ball and our goal
        Vector3 blockPoint =
            ballPos + ballToGoal.normalized * 2.2f;

        Piece chosen = null;
        float chosenDistance = float.MaxValue;
        Vector3 chosenDirection = Vector3.zero;

        foreach (Piece piece in outfield)
        {
            if (piece.team != MyTeam)
                continue;

            Vector3 pos = piece.Position;
            Vector3 toBlock = Flat(blockPoint - pos);
            float distance = toBlock.magnitude;

            if (distance < 0.5f || distance > 10f)
                continue;

            // A defensive flick must not touch the ball
            if (DistanceToSegment(ballPos, pos, blockPoint) <
                playerRadius + ballRadius + 0.25f)
            {
                continue;
            }

            Vector3 direction = toBlock / distance;

            if (PathBlocked(piece, pos, direction, distance, false))
                continue;

            if (distance < chosenDistance)
            {
                chosen = piece;
                chosenDistance = distance;
                chosenDirection = direction;
            }
        }

        if (chosen == null)
        {
            turns.SkipDefensiveFlick();
            return;
        }

        // Just enough to slide there and stop
        float launch = LaunchSpeed(
            chosenDistance,
            0f,
            chosen.body.linearDamping);

        float power = Mathf.Min(
            launch * chosen.body.mass,
            chosen.flick.maxPower);

        if (!chosen.flick.FlickFromCode(
                AddAimError(chosenDirection),
                AddPowerError(power)))
        {
            turns.SkipDefensiveFlick();
        }
    }

    // ---------------- Throw-ins, corners, goal kicks ----------------

    IEnumerator TakeRestart(int turn)
    {
        Vector3 ballPos = ball.transform.position;
        Vector3 attackGoal = GoalMouth(true, out _);
        float forward = Mathf.Sign(attackGoal.x - ballPos.x);

        GoalkeeperController keeper = KeeperOf(MyTeam);

        // Goal kick: a long ball up the pitch
        if (keeper != null && keeper.goalKickMode)
        {
            Vector3 target = new Vector3(
                ballPos.x + forward * Random.Range(14f, 20f),
                0f,
                Random.Range(-9f, 9f));

            Vector3 direction = Flat(target - ballPos).normalized;

            Collider keeperCollider = keeper.GetComponent<Collider>();

            float keeperRadius =
                keeperCollider != null
                ? keeperCollider.bounds.extents.x
                : playerRadius;

            keeper.LockGoalKickPosition(
                ballPos - direction * (keeperRadius + ballRadius + 0.15f));

            yield return new WaitForSeconds(0.4f);

            // Half time (or anything else) may have happened meanwhile
            if (!StillMyTurn(turn))
                yield break;

            PlayerFlick keeperFlick = keeper.GetComponent<PlayerFlick>();
            Rigidbody keeperBody = keeper.GetComponent<Rigidbody>();

            if (keeperFlick == null || keeperBody == null)
            {
                GiveUpRestart();
                yield break;
            }

            float launch = LaunchSpeed(
                0.15f,
                12f / ballSpeedShare,
                keeperBody.linearDamping);

            float power = Mathf.Min(
                launch * keeperBody.mass,
                keeperFlick.maxPower);

            if (!keeperFlick.FlickFromCode(
                    AddAimError(direction),
                    AddPowerError(power)))
            {
                GiveUpRestart();
            }

            yield break;
        }

        // Throw-in or corner: the player picked to take it
        Piece taker = null;

        foreach (Piece piece in outfield)
        {
            if (piece.team == MyTeam &&
                piece.tracker != null &&
                piece.tracker.restartPositioningMode)
            {
                taker = piece;
                break;
            }
        }

        if (taker == null)
        {
            GiveUpRestart();
            yield break;
        }

        bool corner =
            RestartManager.Instance != null &&
            RestartManager.Instance.currentRestart ==
                RestartManager.RestartType.Corner;

        // Corner: into the area in front of goal.
        // Throw-in: forward and in from the touchline.
        Vector3 aim = corner
            ? new Vector3(
                attackGoal.x - forward * Random.Range(3f, 6f),
                0f,
                attackGoal.z + Random.Range(-3f, 3f))
            : new Vector3(
                ballPos.x + forward * Random.Range(4f, 8f),
                0f,
                ballPos.z * 0.6f);

        Vector3 aimDirection = Flat(aim - ballPos).normalized;

        // Stand just behind the ball, in line with the target
        Vector3 stand =
            ballPos - aimDirection * (playerRadius + ballRadius + 0.15f);

        stand.y = taker.Position.y;

        taker.flick.transform.position = stand;
        taker.body.linearVelocity = Vector3.zero;
        taker.body.angularVelocity = Vector3.zero;
        taker.tracker.LockRestartPosition();

        yield return new WaitForSeconds(0.4f);

        if (!StillMyTurn(turn))
            yield break;

        float aimDistance = Flat(aim - ballPos).magnitude;
        float ballSpeed = aimDistance / ballRollPerSpeed + 1.5f;

        float takerLaunch = LaunchSpeed(
            0.15f,
            ballSpeed / ballSpeedShare,
            taker.body.linearDamping);

        float takerPower = Mathf.Min(
            takerLaunch * taker.body.mass,
            taker.flick.maxPower);

        if (!taker.flick.FlickFromCode(
                AddAimError(aimDirection),
                AddPowerError(takerPower)))
        {
            GiveUpRestart();
        }
    }

    bool StillMyTurn(int turn)
    {
        return Active &&
               TurnManager.Instance.turnNumber == turn;
    }

    void GiveUpRestart()
    {
        Debug.LogWarning(
            "COMPUTER COULD NOT TAKE THE RESTART - HANDING OVER");

        if (MatchManager.Instance != null)
            MatchManager.Instance.CancelRestarts();

        TurnManager.Instance.HandBallTo(
            TurnManager.Other(MyTeam));
    }

    // ---------------- Keeper ----------------

    // Slides the computer's keeper to cover shots
    void DriveKeeper()
    {
        GoalkeeperController keeper = KeeperOf(MyTeam);

        if (keeper == null || keeper.goalKickMode)
            return;

        Vector3 ballPos = ball.transform.position;

        Vector3 velocity =
            ballRb != null
            ? ballRb.linearVelocity
            : Vector3.zero;

        float keeperX = keeper.transform.position.x;

        // Normally drift towards the ball's side of the goal
        float targetZ = ballPos.z * 0.5f;

        // Ball heading our way: get to where it will cross the line
        bool comingAtUs =
            Mathf.Abs(velocity.x) > 0.5f &&
            Mathf.Sign(velocity.x) == Mathf.Sign(keeperX - ballPos.x);

        if (comingAtUs)
        {
            float time = (keeperX - ballPos.x) / velocity.x;
            targetZ = ballPos.z + velocity.z * time;
        }

        keeper.SlideTowards(
            targetZ,
            Mathf.Lerp(0.5f, 1.25f, Skill));
    }

    // ---------------- Helpers ----------------

    GoalkeeperController KeeperOf(TeamTagging.Team team)
    {
        if (keepers == null)
            return null;

        foreach (GoalkeeperController keeper in keepers)
        {
            if (keeper != null && keeper.HasTeam && keeper.Team == team)
                return keeper;
        }

        return null;
    }

    // Middle of a goal mouth on the goal line. attacking = the
    // goal we shoot at, otherwise the goal we defend.
    Vector3 GoalMouth(bool attacking, out float halfWidth)
    {
        // Red shoots at the blue goal, Blue at the red goal
        bool blueGoal =
            attacking
            ? MyTeam == TeamTagging.Team.Red
            : MyTeam == TeamTagging.Team.Blue;

        BallBoundaries lines = BallBoundaries.Instance;

        float lineX =
            blueGoal
            ? (lines != null ? lines.blueGoalLineX : -22.6f)
            : (lines != null ? lines.redGoalLineX : 22.6f);

        if (goals != null)
        {
            foreach (GoalZone goal in goals)
            {
                if (goal == null || goal.blueGoal != blueGoal)
                    continue;

                Collider area = goal.GetComponent<Collider>();

                if (area == null)
                    continue;

                halfWidth = area.bounds.extents.z;

                return new Vector3(lineX, 0f, area.bounds.center.z);
            }
        }

        halfWidth = 3f;

        return new Vector3(lineX, 0f, 0f);
    }

    // Aim inside a post, on the side away from their keeper
    Vector3 ShotTarget(Vector3 goal, float halfWidth)
    {
        GoalkeeperController keeper =
            KeeperOf(TurnManager.Other(MyTeam));

        float keeperZ =
            keeper != null
            ? keeper.transform.position.z
            : goal.z;

        float side = keeperZ > goal.z ? -1f : 1f;

        float offset =
            Random.Range(0.45f, 0.8f) *
            Mathf.Max(halfWidth - 0.6f, 0.5f);

        return new Vector3(goal.x, 0f, goal.z + side * offset);
    }

    // Has this player already touched the ball the most times in a row?
    bool AtTouchLimit(Piece piece)
    {
        return ball.touchStreakPlayer != null &&
               ball.touchStreakPlayer == piece.tracker &&
               ball.touchStreakCount >= ball.maxConsecutiveTouches;
    }

    // Would something block this player's slide? ignoreBall is for
    // a player already against the ball, who means to push it.
    bool PathBlocked(
        Piece piece,
        Vector3 from,
        Vector3 direction,
        float distance,
        bool ignoreBall)
    {
        float length = distance - 0.1f;

        if (length <= 0f)
            return false;

        RaycastHit[] hits = Physics.SphereCastAll(
            from + Vector3.up * 0.1f,
            playerRadius * 0.8f,
            direction,
            length,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            Rigidbody body = hit.rigidbody;

            if (body == null || body == piece.body)
                continue;

            // Already touching beside or behind us - not in the way
            if (hit.distance <= 0f &&
                Vector3.Dot(body.position - from, direction) <= 0f)
            {
                continue;
            }

            // Would clip the ball before reaching the right spot
            if (body == ballRb)
            {
                if (ignoreBall)
                    continue;

                return true;
            }

            if (body.GetComponent<PlayerFlick>() != null)
                return true;
        }

        return false;
    }

    // Is an opponent (other than their keeper) in the ball's way?
    bool BallPathBlocked(Vector3 ballPos, Vector3 target)
    {
        Vector3 toTarget = Flat(target - ballPos);
        float length = toTarget.magnitude - (playerRadius + ballRadius);

        if (length <= 0f)
            return false;

        RaycastHit[] hits = Physics.SphereCastAll(
            ballPos + Vector3.up * 0.05f,
            ballRadius,
            toTarget.normalized,
            length,
            ~0,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            Rigidbody body = hit.rigidbody;

            if (body == null || body == ballRb)
                continue;

            TeamTagging tag = body.GetComponent<TeamTagging>();

            if (tag != null &&
                tag.team != MyTeam &&
                body.GetComponent<GoalkeeperController>() == null)
            {
                return true;
            }
        }

        return false;
    }

    // Speed a player must be flicked at to still be moving at
    // arriveSpeed after sliding distance (friction + damping)
    float LaunchSpeed(
        float distance,
        float arriveSpeed,
        float damping)
    {
        float low = arriveSpeed;
        float high = 80f;

        for (int i = 0; i < 30; i++)
        {
            float middle = (low + high) * 0.5f;

            if (SlideDistance(middle, arriveSpeed, damping) < distance)
                low = middle;
            else
                high = middle;
        }

        return high;
    }

    // How far a player slides while slowing from one speed to another
    float SlideDistance(
        float fromSpeed,
        float toSpeed,
        float damping)
    {
        float a = slideDeceleration;

        if (damping < 0.001f)
        {
            return (fromSpeed * fromSpeed - toSpeed * toSpeed) / (2f * a);
        }

        return (fromSpeed - toSpeed) / damping -
               (a / (damping * damping)) *
               Mathf.Log((a + damping * fromSpeed) / (a + damping * toSpeed));
    }

    Vector3 AddAimError(Vector3 direction)
    {
        float maxError = Mathf.Lerp(9f, 1.5f, Skill);

        return Quaternion.AngleAxis(
            Random.Range(-maxError, maxError),
            Vector3.up) * direction;
    }

    float AddPowerError(float power)
    {
        float maxError = Mathf.Lerp(0.22f, 0.05f, Skill);

        return power * (1f + Random.Range(-maxError, maxError));
    }

    static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 p = Flat(point);
        Vector3 start = Flat(a);
        Vector3 end = Flat(b);
        Vector3 segment = end - start;

        float t = segment.sqrMagnitude > 0f
            ? Mathf.Clamp01(Vector3.Dot(p - start, segment) / segment.sqrMagnitude)
            : 0f;

        return Vector3.Distance(p, start + segment * t);
    }

    static Vector3 Flat(Vector3 v)
    {
        return new Vector3(v.x, 0f, v.z);
    }
}
