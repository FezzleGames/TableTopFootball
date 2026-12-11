using System.Collections.Generic;
using UnityEngine;

// Patterns a shirt can have, in the kit's second colour
public enum KitPattern
{
    Plain,
    Stripes,
    Hoops,
    Halves
}

// What a team wears: a shirt (its sleeves can be another colour), shorts
// and socks
public class Kit
{
    public Color shirt;
    public Color shorts;
    public Color socks;

    // Only set when the sleeves aren't the shirt colour
    public Color? sleeves;

    // Stripes, hoops or halves, in the second colour
    public KitPattern pattern = KitPattern.Plain;
    public Color second = Color.white;

    public Kit(Color shirt, Color shorts, Color socks)
    {
        this.shirt = shirt;
        this.shorts = shorts;
        this.socks = socks;
    }

    public Color Sleeves => sleeves ?? shirt;
}

// Club badges (drawn by ClubBadge): an outline shape and an emblem; the
// colours come from the home kit
public enum BadgeShape
{
    Shield,
    Round,
    Crest,
    Diamond,
    Octagon
}

public enum BadgeEmblem
{
    Star,
    Stars,
    Ball,
    Crown,
    Tower,
    Anchor,
    Bolt,
    Sun
}

public class Badge
{
    public readonly BadgeShape shape;
    public readonly BadgeEmblem emblem;

    public Badge(BadgeShape shape, BadgeEmblem emblem)
    {
        this.shape = shape;
        this.emblem = emblem;
    }
}

// The kinds of stand a ground can have on each side (StadiumBuilder builds
// the home club's ground round the pitch)
public enum StandType
{
    // Open: just the advertising boards
    None,

    // A low standing terrace, open to the sky
    Terrace,

    // The same with a roof on posts
    CoveredTerrace,

    // Seated stands with a roof, one, two or three decks high. A big
    // single tier is one huge deck, like a famous home end. (Listed from
    // smallest to biggest: a filled corner takes the smaller of the two
    // stands it joins.)
    SingleTier,
    TwoTier,
    BigSingleTier,
    ThreeTier
}

// A club's ground: a stand along each touchline and behind each goal, and
// whether its corners are open (with floodlight pylons) or filled in
public class Ground
{
    // Written along the roof of the opposite stand; null: the club's name
    public readonly string name;

    // Main: behind the TV camera. Opposite: the one it looks across at.
    // The ends are behind the goals, left and right as seen from the main
    // stand.
    public readonly StandType main;
    public readonly StandType opposite;
    public readonly StandType left;
    public readonly StandType right;

    public readonly bool filledCorners;

    public Ground(
        StandType main = StandType.SingleTier,
        StandType opposite = StandType.SingleTier,
        StandType left = StandType.CoveredTerrace,
        StandType right = StandType.CoveredTerrace,
        bool filledCorners = false,
        string name = null)
    {
        this.main = main;
        this.opposite = opposite;
        this.left = left;
        this.right = right;
        this.filledCorners = filledCorners;
        this.name = string.IsNullOrWhiteSpace(name) ? null : name.Trim().ToUpperInvariant();
    }

    // For a club whose ground hasn't been described
    public static readonly Ground Plain = new Ground();
}

// A league: its name, as team select shows it, and its clubs in order
public class League
{
    public readonly string name;
    public readonly List<Club> clubs = new List<Club>();

    public League(string name, params Club[] clubs)
    {
        this.name = (name ?? "").ToUpperInvariant();

        if (clubs != null)
            this.clubs.AddRange(clubs);
    }
}

// One club: its name, a three-letter code for the scoreboard, how good the
// computer is with it (1 to 5 stars), its home and away kits and its badge
public class Club
{
    public readonly string name;
    public readonly string code;
    public readonly int stars;
    public readonly Kit home;

    // Can be left out (null)
    public readonly Kit away;

    public readonly Badge badge;

    // Its home ground (a plain one if it wasn't described)
    public readonly Ground ground;

    // The league it plays in (filled in when the clubs are loaded)
    public League league;

    public Club(string name, string code, int stars, Kit home, Kit away = null, Badge badge = null, Ground ground = null)
    {
        this.name = name.ToUpperInvariant();
        this.code = code.ToUpperInvariant();
        this.stars = Mathf.Clamp(stars, 1, 5);
        this.home = home;
        this.away = away;
        this.ground = ground ?? Ground.Plain;

        // No badge given: one picked from the code, so it's always the same
        if (badge == null)
        {
            int pick = 0;

            foreach (char c in this.code)
                pick = pick * 31 + c;

            pick &= 0x7fffffff;

            badge = new Badge(
                (BadgeShape)(pick % 5),
                (BadgeEmblem)(pick / 5 % 8));
        }

        this.badge = badge;
    }
}

// All the clubs (listed in ClubList.cs) and the two playing this match:
// which side each is on, which kit it wears and what its keeper wears.
// Inside the game the sides are still called Red and Blue; this is what
// they look like and what they're called on screen.
public static partial class Clubs
{
    // Goalkeeper colours to choose from. No greens: they'd vanish on the cloth.
    private static readonly Color[] KeeperColours =
    {
        new Color(0.98f, 0.84f, 0.1f, 1f),
        new Color(0.45f, 0.75f, 1f, 1f),
        new Color(1f, 0.5f, 0.12f, 1f),
        new Color(0.1f, 0.1f, 0.11f, 1f),
        new Color(0.62f, 0.62f, 0.66f, 1f),
        new Color(0.58f, 0.28f, 0.78f, 1f)
    };

    // Shirts closer than this (see Distance) count as a clash
    private const float ClashBelow = 0.6f;

    private static List<League> leagues;
    private static List<Club> all;

    // This match
    private static bool matchSet;
    private static Club blueClub;
    private static Club redClub;
    private static Kit blueKit;
    private static Kit redKit;
    private static Color blueKeeper;
    private static Color redKeeper;

    // The side the home club plays on (player 1's side)
    public static TeamTagging.Team HomeSide { get; private set; } = TeamTagging.Team.Blue;

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        leagues = null;
        all = null;
        matchSet = false;
        KitsClash = false;
        HomeSide = TeamTagging.Team.Blue;
    }

    // Every club, league after league
    public static IReadOnlyList<Club> All
    {
        get
        {
            if (all == null)
                Load();

            return all;
        }
    }

    // The leagues in order, none of them empty
    public static IReadOnlyList<League> Leagues
    {
        get
        {
            if (leagues == null)
                Load();

            return leagues;
        }
    }

    static void Load()
    {
        leagues = new List<League>();
        all = new List<Club>();

        // Clubs are picked out by their codes, so no two can share one
        HashSet<string> codes = new HashSet<string>();

        foreach (League league in BuiltIn())
            AddLeague(league, codes);

        // Until there are two clubs, the game's original red and blue
        // sides make up the numbers
        if (all.Count < 2)
            AddLeague(Classic(), codes);
    }

    // Adds a league's clubs (leaving out any whose code is taken), unless
    // that leaves it empty
    static void AddLeague(League league, HashSet<string> codes)
    {
        if (league == null)
            return;

        List<Club> kept = new List<Club>();

        foreach (Club club in league.clubs)
        {
            if (club != null && codes.Add(club.code))
            {
                club.league = league;
                kept.Add(club);
            }
        }

        league.clubs.Clear();
        league.clubs.AddRange(kept);

        if (kept.Count == 0)
            return;

        leagues.Add(league);
        all.AddRange(kept);
    }

    static League Classic()
    {
        Color red = new Color(0.8f, 0.06f, 0.06f, 1f);
        Color blue = new Color(0.08f, 0.24f, 0.82f, 1f);
        Color black = new Color(0.06f, 0.06f, 0.07f, 1f);
        Color white = new Color(0.94f, 0.94f, 0.94f, 1f);

        return new League("CLASSIC",
            new Club("RED", "RED", 3, new Kit(red, black, red)),
            new Club("BLUE", "BLU", 3, new Kit(blue, white, blue)));
    }

    // The club with this code, or null
    public static Club Find(string code)
    {
        if (string.IsNullOrEmpty(code))
            return null;

        foreach (Club club in All)
        {
            if (club.code == code)
                return club;
        }

        return null;
    }

    // The club before or after this one in its league, wrapping round
    public static Club Step(Club club, int change)
    {
        IReadOnlyList<Club> list =
            club != null && club.league != null && club.league.clubs.Count > 0
            ? club.league.clubs
            : All;

        int index = IndexOf(list, club);

        if (index < 0)
            return All[0];

        return list[Wrap(index + change, list.Count)];
    }

    // The first club of the league before or after this club's, wrapping
    // round
    public static Club StepLeague(Club club, int change)
    {
        IReadOnlyList<League> list = Leagues;
        int index = club != null ? IndexOf(list, club.league) : -1;

        if (index < 0)
            return All[0];

        return list[Wrap(index + change, list.Count)].clubs[0];
    }

    static int IndexOf<T>(IReadOnlyList<T> list, T item) where T : class
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == item)
                return i;
        }

        return -1;
    }

    static int Wrap(int index, int count)
    {
        return (index % count + count) % count;
    }

    // ---------------- This match ----------------

    // True when the chosen kits would make the two teams look alike (only
    // possible when SetMatch was told not to fix it)
    public static bool KitsClash { get; private set; }

    // The home club plays on homeSide. Each club wears the kit chosen for
    // it (its away kit if inAway and it has one). With no choice for the
    // away club, it changes kit only if the shirts would clash. fixClash:
    // if the chosen kits clash anyway, the away club changes; otherwise
    // they're left as chosen and KitsClash says so (the team select screen
    // shows a warning). Each keeper gets a colour that stands out from
    // both teams.
    public static void SetMatch(
        Club home,
        Club away,
        TeamTagging.Team homeSide,
        bool homeInAway = false,
        bool? awayInAway = null,
        bool fixClash = true)
    {
        IReadOnlyList<Club> list = All;

        if (home == null)
            home = list[0];

        if (away == null)
            away = Step(home, 1);

        Kit homeKit = homeInAway && home.away != null ? home.away : home.home;

        Kit awayKit =
            awayInAway.HasValue
            ? (awayInAway.Value && away.away != null ? away.away : away.home)
            : AwayKitFor(away, homeKit);

        if (fixClash && Clash(awayKit, homeKit))
            awayKit = AwayKitFor(away, homeKit);

        KitsClash = Clash(awayKit, homeKit);

        Color homeKeeper = KeeperColour(homeKit, awayKit, null);
        Color awayKeeper = KeeperColour(homeKit, awayKit, homeKeeper);

        bool homeIsBlue = homeSide == TeamTagging.Team.Blue;

        HomeSide = homeSide;

        blueClub = homeIsBlue ? home : away;
        redClub = homeIsBlue ? away : home;
        blueKit = homeIsBlue ? homeKit : awayKit;
        redKit = homeIsBlue ? awayKit : homeKit;
        blueKeeper = homeIsBlue ? homeKeeper : awayKeeper;
        redKeeper = homeIsBlue ? awayKeeper : homeKeeper;

        matchSet = true;
    }

    // Before the menus pick the clubs: the first two in the list
    static void EnsureMatch()
    {
        if (!matchSet)
            SetMatch(null, null, HomeSide);
    }

    public static Club ClubOn(TeamTagging.Team side)
    {
        EnsureMatch();
        return side == TeamTagging.Team.Blue ? blueClub : redClub;
    }

    public static Kit KitOn(TeamTagging.Team side)
    {
        EnsureMatch();
        return side == TeamTagging.Team.Blue ? blueKit : redKit;
    }

    public static Color KeeperColourOn(TeamTagging.Team side)
    {
        EnsureMatch();
        return side == TeamTagging.Team.Blue ? blueKeeper : redKeeper;
    }

    public static string NameOf(TeamTagging.Team side)
    {
        return ClubOn(side).name;
    }

    // From the side names some scripts use ("Red" or "Blue")
    public static string NameOf(string side)
    {
        return NameOf(side == "Red" ? TeamTagging.Team.Red : TeamTagging.Team.Blue);
    }

    public static string CodeOf(TeamTagging.Team side)
    {
        return ClubOn(side).code;
    }

    // The side's shirt colour, lightened if need be so it reads well as
    // text on the dark blue panels
    public static Color TextColour(TeamTagging.Team side)
    {
        return Readable(KitOn(side).shirt);
    }

    // How well the computer plays a club, from its stars. 3 stars is how
    // the game was first tuned.
    public static float OutfieldSkill(Club club)
    {
        return OutfieldSkill(club != null ? club.stars : 3f);
    }

    public static float KeeperSkill(Club club)
    {
        return KeeperSkill(club != null ? club.stars : 3f);
    }

    // The same from a rating between the stars (career mode's ratings)
    public static float OutfieldSkill(float stars)
    {
        return Mathf.Clamp01(0.6f + (stars - 3f) * 0.15f);
    }

    public static float KeeperSkill(float stars)
    {
        return Mathf.Clamp01(0.35f + (stars - 3f) * 0.1f);
    }

    // ---------------- Colours ----------------

    // Whether the away club should start in its away kit against the home
    // club's chosen kit: only if its home shirt would clash and it has one
    public static bool AwayShouldChange(Club home, bool homeInAway, Club away)
    {
        if (home == null || away == null || away.away == null)
            return false;

        Kit homeKit = homeInAway && home.away != null ? home.away : home.home;

        return Clash(away.home, homeKit);
    }

    // The away club's kit: its home kit unless the shirts clash, then its
    // away kit - or, if it has none (or that clashes too), a plain one
    static Kit AwayKitFor(Club away, Kit homeKit)
    {
        if (!Clash(away.home, homeKit))
            return away.home;

        if (away.away != null && !Clash(away.away, homeKit))
            return away.away;

        foreach (Kit change in ChangeKits())
        {
            if (!Clash(change, homeKit))
                return change;
        }

        return away.away ?? away.home;
    }

    static Kit[] ChangeKits()
    {
        return new[]
        {
            new Kit(White, White, White),
            new Kit(Navy, Navy, Navy),
            new Kit(Black, Black, Black)
        };
    }

    public static bool Clash(Kit a, Kit b)
    {
        return Distance(a.shirt, b.shirt) < ClashBelow;
    }

    // The keeper colour that stands out most from both teams' shirts (and
    // from the other keeper)
    static Color KeeperColour(Kit a, Kit b, Color? otherKeeper)
    {
        Color best = KeeperColours[0];
        float bestScore = -1f;

        foreach (Color colour in KeeperColours)
        {
            float score = Mathf.Min(Distance(colour, a.shirt), Distance(colour, b.shirt));

            if (otherKeeper.HasValue)
                score = Mathf.Min(score, Distance(colour, otherKeeper.Value));

            if (score > bestScore)
            {
                bestScore = score;
                best = colour;
            }
        }

        return best;
    }

    // How different two colours look: 0 the same, about 3 for black and
    // white (a "redmean" distance, which weights the colours like the eye)
    public static float Distance(Color a, Color b)
    {
        float red = (a.r + b.r) * 0.5f;
        float dr = a.r - b.r;
        float dg = a.g - b.g;
        float db = a.b - b.b;

        return Mathf.Sqrt((2f + red) * dr * dr + 4f * dg * dg + (3f - red) * db * db);
    }

    public static Color Readable(Color colour)
    {
        for (int i = 0; i < 12 && Luminance(colour) < 0.45f; i++)
            colour = Color.Lerp(colour, Color.white, 0.15f);

        colour.a = 1f;
        return colour;
    }

    static float Luminance(Color colour)
    {
        return 0.2126f * colour.r + 0.7152f * colour.g + 0.0722f * colour.b;
    }
}
