using UnityEngine;

// How the computer picks its own formation instead of copying yours. It
// thinks in how bold to be, from 0 (five at the back, 5-3-2) through 4-4-2
// and 3-5-2 to 3 (three up front, 4-3-3):
//  - Before kick-off: its club's habit (some clubs like to attack, some to
//    sit deep - always the same for a club, worked out from its code), how
//    many stars better or worse it is than you, and whether it's at home.
//  - At every later kick-off (after a goal, and at half time): the score and
//    the clock too. Behind, it pushes players forward, the more so the later
//    it gets; ahead in the second half, it sits deeper to hold on.
// Pure logic, so it can be tried out away from Unity.
public static class ComputerTactics
{
    // How bold a club is before a ball is kicked. stars and yourStars can be
    // in between (career ratings). venue: 1 at home, 0 on neutral ground,
    // -1 away.
    public static float Lean(string code, float stars, float yourStars, int venue)
    {
        return 1.5f + Habit(code) + 0.5f * (stars - yourStars) + 0.25f * venue;
    }

    // A club's own habit: -1 likes to sit deep, 0 neither, 1 likes to attack
    public static int Habit(string code)
    {
        int hash = 17;

        foreach (char c in code ?? "")
            hash = unchecked(hash * 131 + c);

        return (hash & 0x7fffffff) % 3 - 1;
    }

    // How bold to be at a kick-off, 0 to 3, from the club's lean, the goals
    // it's ahead (negative when behind) and how much of the match has gone
    // (0 to 1)
    public static int Boldness(float lean, int goalsAhead, float played)
    {
        float bold = lean;

        if (goalsAhead < 0)
            bold += Mathf.Min(-goalsAhead, 2) * (0.5f + played);
        else if (goalsAhead > 0)
            bold -= Mathf.Min(goalsAhead, 2) * Mathf.Max(0f, played - 0.4f) * 2f;

        return Mathf.Clamp(Mathf.FloorToInt(bold + 0.5f), 0, 3);
    }
}
