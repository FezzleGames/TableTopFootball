using UnityEngine;

// The choices made on the match setup screen. They last from one match
// to the next and are saved between sessions (in PlayerPrefs).
public static class MatchSettings
{
    public static readonly int[] MatchLengths = { 5, 10, 15, 20 };

    // Go straight into a match (Restart, Play Again) instead of the title screen
    public static bool SkipTitle;

    public static bool OnePlayer = true;

    // The side player 1 (and the home club) plays on
    public static TeamTagging.Team HumanTeam = TeamTagging.Team.Blue;

    // Player 1's club, and the opponent (the computer, or player 2)
    public static Club Home;
    public static Club Away;

    // Which kit each wears: home, or away (if the club has one)
    public static bool HomeInAway;
    public static bool AwayInAway;

    public static int MatchMinutes = 10;
    public static TacticsManager.FormationType Formation = TacticsManager.FormationType.F442;
    public static bool Replays = true;
    public static bool Sound = true;
    public static bool Scanlines = true;

    private const string Key = "TabletopFootball.";

    private static bool loaded;

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SkipTitle = false;
        loaded = false;
        Home = null;
        Away = null;
        Time.timeScale = 1f;
    }

    // How good the computer is: it plays the opponent, so that club's
    // stars decide
    public static float ComputerSkill => Clubs.OutfieldSkill(Away);

    public static float ComputerKeeperSkill => Clubs.KeeperSkill(Away);

    // Reads the saved choices. Until anything has been saved, the
    // Match Manager's settings in the Inspector are used.
    public static void Load(MatchManager defaults)
    {
        if (loaded)
            return;

        loaded = true;

        bool onePlayer = defaults == null || defaults.playAgainstComputer;

        TeamTagging.Team human =
            defaults != null
            ? TurnManager.Other(defaults.computerTeam)
            : TeamTagging.Team.Blue;

        int minutes =
            defaults != null
            ? Nearest(MatchLengths, defaults.matchLengthMinutes)
            : 10;

        bool replays = defaults == null || defaults.goalReplays;

        TacticsManager.FormationType formation =
            TacticsManager.Instance != null
            ? TacticsManager.Instance.currentFormation
            : TacticsManager.FormationType.F442;

        int formations =
            System.Enum.GetValues(typeof(TacticsManager.FormationType)).Length;

        OnePlayer = PlayerPrefs.GetInt(Key + "OnePlayer", onePlayer ? 1 : 0) == 1;

        // Player 1 is always on the Match Manager's human side; the clubs
        // decide what each side looks like
        HumanTeam = human;

        // Clubs that have gone from the list fall back to the first ones
        Home =
            Clubs.Find(PlayerPrefs.GetString(Key + "Home", "")) ??
            Clubs.All[0];

        Away =
            Clubs.Find(PlayerPrefs.GetString(Key + "Away", "")) ??
            Clubs.Step(Home, 1);

        // Kits as last chosen; the first time, the opponent changes only
        // if the shirts would clash
        HomeInAway = PlayerPrefs.GetInt(Key + "HomeInAway", 0) == 1;

        AwayInAway =
            PlayerPrefs.HasKey(Key + "AwayInAway")
            ? PlayerPrefs.GetInt(Key + "AwayInAway") == 1
            : Clubs.AwayShouldChange(Home, HomeInAway, Away);

        MatchMinutes = Nearest(
            MatchLengths, PlayerPrefs.GetInt(Key + "MatchMinutes", minutes));

        Formation = (TacticsManager.FormationType)Mathf.Clamp(
            PlayerPrefs.GetInt(Key + "Formation", (int)formation), 0, formations - 1);

        Replays = PlayerPrefs.GetInt(Key + "Replays", replays ? 1 : 0) == 1;
        Sound = PlayerPrefs.GetInt(Key + "Sound", 1) == 1;
        Scanlines = PlayerPrefs.GetInt(Key + "Scanlines", 1) == 1;
    }

    public static void Save()
    {
        PlayerPrefs.SetInt(Key + "OnePlayer", OnePlayer ? 1 : 0);
        PlayerPrefs.SetString(Key + "Home", Home != null ? Home.code : "");
        PlayerPrefs.SetString(Key + "Away", Away != null ? Away.code : "");
        PlayerPrefs.SetInt(Key + "HomeInAway", HomeInAway ? 1 : 0);
        PlayerPrefs.SetInt(Key + "AwayInAway", AwayInAway ? 1 : 0);
        PlayerPrefs.SetInt(Key + "MatchMinutes", MatchMinutes);
        PlayerPrefs.SetInt(Key + "Formation", (int)Formation);
        PlayerPrefs.SetInt(Key + "Replays", Replays ? 1 : 0);
        PlayerPrefs.SetInt(Key + "Sound", Sound ? 1 : 0);
        PlayerPrefs.SetInt(Key + "Scanlines", Scanlines ? 1 : 0);
        PlayerPrefs.Save();
    }

    // The option closest to value
    static int Nearest(int[] options, float value)
    {
        int best = options[0];

        foreach (int option in options)
        {
            if (Mathf.Abs(option - value) < Mathf.Abs(best - value))
                best = option;
        }

        return best;
    }
}
