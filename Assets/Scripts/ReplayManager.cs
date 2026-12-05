using System;
using System.Collections;
using UnityEngine;

// Records the last few seconds of play and, after a goal, plays the
// scoring flick back - slowing down around the moment the ball goes in.
// Space, Esc or the Skip Replay button ends it early.
// Added in code by MatchManager, so nothing needs adding to the scene.
public class ReplayManager : MonoBehaviour
{
    public static ReplayManager Instance;

    [Header("Goal Replays")]
    // Longest replay, in seconds of play
    public float maxReplaySeconds = 5f;

    // Play runs on this long after a goal so the replay shows it go in
    public float afterGoalSeconds = 1.2f;

    // Slow motion either side of the goal
    public float slowMotionSpeed = 0.35f;
    public float slowMotionWindow = 0.8f;

    public bool IsPlaying { get; private set; }

    private const float BufferSeconds = 8f;

    private Transform[] tracked;
    private Rigidbody[] bodies;
    private Rigidbody ballBody;

    // Ring buffer of recorded frames
    private float[] times;
    private Vector3[,] positions;
    private Quaternion[,] rotations;
    private int capacity;
    private int head;
    private int frameCount;
    private int cursor;

    private bool recording = true;
    private bool skipRequested;

    private CollisionDetectionMode ballDetectionMode;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        PlayerFlick[] players = FindObjectsByType<PlayerFlick>();
        BallController ball = FindAnyObjectByType<BallController>();

        int count = players.Length + (ball != null ? 1 : 0);

        tracked = new Transform[count];
        bodies = new Rigidbody[count];

        for (int i = 0; i < players.Length; i++)
        {
            tracked[i] = players[i].transform;
            bodies[i] = players[i].GetComponent<Rigidbody>();
        }

        if (ball != null)
        {
            tracked[count - 1] = ball.transform;
            ballBody = ball.GetComponent<Rigidbody>();
            bodies[count - 1] = ballBody;
        }

        capacity =
            Mathf.CeilToInt(BufferSeconds / Time.fixedDeltaTime) + 1;

        times = new float[capacity];
        positions = new Vector3[capacity, count];
        rotations = new Quaternion[capacity, count];
    }

    // Records one frame per physics step
    void FixedUpdate()
    {
        if (!recording || IsPlaying || tracked == null)
            return;

        times[head] = Time.time;

        for (int i = 0; i < tracked.Length; i++)
        {
            if (tracked[i] == null)
                continue;

            positions[head, i] = tracked[i].position;
            rotations[head, i] = tracked[i].rotation;
        }

        head = (head + 1) % capacity;
        frameCount = Mathf.Min(frameCount + 1, capacity);
    }

    void Update()
    {
        if (IsPlaying &&
            (Input.GetKeyDown(KeyCode.Space) ||
             Input.GetKeyDown(KeyCode.Escape)))
        {
            Skip();
        }
    }

    public void Skip()
    {
        skipRequested = true;
    }

    // Runs the whole goal moment: a pause while the ball settles in the
    // goal, then the replay (if switched on), then calls onFinished
    public void PlayGoalSequence(
        float goalTime,
        float flickTime,
        bool showReplay,
        Action onFinished)
    {
        StartCoroutine(GoalSequence(goalTime, flickTime, showReplay, onFinished));
    }

    IEnumerator GoalSequence(
        float goalTime,
        float flickTime,
        bool showReplay,
        Action onFinished)
    {
        // There's no net, so slow the ball right down as if it hit one
        float normalDamping = 0f;

        if (ballBody != null)
        {
            normalDamping = ballBody.linearDamping;
            ballBody.linearDamping = 8f;
        }

        yield return new WaitForSeconds(afterGoalSeconds);

        if (showReplay)
            yield return StartCoroutine(PlayBack(goalTime, flickTime));

        if (ballBody != null)
            ballBody.linearDamping = normalDamping;

        onFinished?.Invoke();
    }

    IEnumerator PlayBack(float goalTime, float flickTime)
    {
        if (frameCount < 10)
            yield break;

        float oldest = times[Physical(0)];
        float newest = times[Physical(frameCount - 1)];

        // From just before the scoring flick, but not too long
        float start = Mathf.Max(
            oldest,
            goalTime - maxReplaySeconds,
            flickTime - 0.5f);

        float end = newest;

        if (end - start < 0.5f)
            yield break;

        recording = false;
        skipRequested = false;
        IsPlaying = true;

        SetReplayPhysics(true);

        if (UIManager.Instance != null)
            UIManager.Instance.HideBanner();

        Debug.Log("REPLAY STARTED");

        cursor = 0;
        float clock = start;

        while (clock < end && !skipRequested)
        {
            ApplyFrame(clock);

            bool nearGoal =
                Mathf.Abs(clock - goalTime) < slowMotionWindow;

            clock +=
                Time.unscaledDeltaTime *
                (nearGoal ? slowMotionSpeed : 1f);

            yield return null;
        }

        ApplyFrame(end);

        SetReplayPhysics(false);

        IsPlaying = false;
        recording = true;

        Debug.Log(skipRequested ? "REPLAY SKIPPED" : "REPLAY FINISHED");
    }

    // Puts everything where it was at this moment of play
    void ApplyFrame(float time)
    {
        while (cursor < frameCount - 2 &&
               times[Physical(cursor + 1)] <= time)
        {
            cursor++;
        }

        int a = Physical(cursor);
        int b = Physical(Mathf.Min(cursor + 1, frameCount - 1));

        float span = times[b] - times[a];

        float t = span > 0f
            ? Mathf.Clamp01((time - times[a]) / span)
            : 0f;

        for (int i = 0; i < tracked.Length; i++)
        {
            if (tracked[i] == null)
                continue;

            tracked[i].SetPositionAndRotation(
                Vector3.Lerp(positions[a, i], positions[b, i], t),
                Quaternion.Slerp(rotations[a, i], rotations[b, i], t));
        }
    }

    // During a replay physics must leave everything alone, so the
    // bodies are made kinematic (and switched back afterwards)
    void SetReplayPhysics(bool replaying)
    {
        foreach (Rigidbody body in bodies)
        {
            if (body == null)
                continue;

            if (replaying)
            {
                // Kinematic bodies can't use continuous collision detection
                if (body == ballBody)
                {
                    ballDetectionMode = body.collisionDetectionMode;
                    body.collisionDetectionMode =
                        CollisionDetectionMode.ContinuousSpeculative;
                }

                body.isKinematic = true;
            }
            else
            {
                body.isKinematic = false;

                if (body == ballBody)
                    body.collisionDetectionMode = ballDetectionMode;
            }
        }
    }

    // Recorded frame k (0 = oldest) to its slot in the ring buffer
    int Physical(int k)
    {
        return (head - frameCount + k + capacity * 2) % capacity;
    }
}
