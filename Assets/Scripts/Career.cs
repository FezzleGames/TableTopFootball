using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Career mode: your own club, started in the bottom league, playing full
// seasons with cups, play-offs, promotion and relegation, money and a
// ground you build up between seasons. Everything here is plain game
// logic and data (no scene objects), so it can be tested outside Unity;
// CareerStore saves it and the menus show it. The agreed design is in
// Docs/Career Mode.md.

// ---------------- What's saved ----------------

[Serializable]
public class CareerKit
{
    public string shirt = "F0F0F0";

    // Blank: the same as the shirt
    public string sleeves = "";

    public int pattern;
    public string second = "F0F0F0";
    public string shorts = "F0F0F0";
    public string socks = "F0F0F0";

    public Kit ToKit()
    {
        Kit kit = new Kit(Career.FromHex(shirt), Career.FromHex(shorts), Career.FromHex(socks))
        {
            pattern = (KitPattern)Mathf.Clamp(pattern, 0, 3),
            second = Career.FromHex(second)
        };

        if (!string.IsNullOrEmpty(sleeves))
            kit.sleeves = Career.FromHex(sleeves);

        return kit;
    }

    public CareerKit Copy()
    {
        return (CareerKit)MemberwiseClone();
    }
}

[Serializable]
public class CareerClub
{
    public string code;
    public float rating;

    // Which league: 0 is the top one
    public int tier;

    // Points docked this season
    public int deduction;
}

[Serializable]
public class CareerFixture
{
    public int id;
    public float time;
    public int comp;
    public int tier;
    public int round;
    public int tie = -1;

    // Play-off legs (1, 2), and replays (counting up)
    public int leg;
    public bool replay;

    public string home;
    public string away;
    public bool neutral;

    public bool played;
    public bool simulated;
    public int homeGoals;
    public int awayGoals;
}

[Serializable]
public class CareerTie
{
    public int id;
    public int comp;
    public int tier;
    public int round;

    // a is at home first (in the play-offs, the higher-placed club)
    public string a;
    public string b;
    public string winner = "";
}

[Serializable]
public class CareerCup
{
    public int comp;
    public int tier;
    public int rounds;

    // The round being played (-1 before the first draw)
    public int round = -1;

    // Into the next draw, and (first round only) straight through to the
    // one after
    public List<string> entrants = new List<string>();
    public List<string> byes = new List<string>();

    public string winner = "";
}

[Serializable]
public class CareerSlot
{
    public float time;
    public int kind;
    public int comp;
    public int tier;
    public int round;
    public bool done;
}

[Serializable]
public class CareerTrophy
{
    public int season;
    public string name;
}

[Serializable]
public class CareerSeason
{
    public int season;
    public int tier;
    public int position;
    public string note;
}

[Serializable]
public class CareerData
{
    public int version = 1;

    // Your club
    public string name;
    public string code;
    public CareerKit homeKit = new CareerKit();
    public CareerKit awayKit = new CareerKit();
    public int badgeShape;
    public int badgeEmblem;

    // Your ground: a StandType for each side, and the corners
    public int main;
    public int opposite;
    public int left;
    public int right;
    public bool corners;

    public long money;
    public int season = 1;
    public int seed;
    public int matchMinutes = 10;
    public int formation;

    public List<CareerClub> clubs = new List<CareerClub>();
    public List<CareerSlot> slots = new List<CareerSlot>();
    public List<CareerFixture> fixtures = new List<CareerFixture>();
    public List<CareerTie> ties = new List<CareerTie>();
    public List<CareerCup> cups = new List<CareerCup>();
    public List<CareerTrophy> trophies = new List<CareerTrophy>();
    public List<CareerSeason> history = new List<CareerSeason>();
    public List<string> achievements = new List<string>();

    // Play-off winners this season, one per league (blank if none)
    public List<string> playOffWinners = new List<string>();

    public int nextId = 1;

    // A match you'd kicked off and not finished, the score in it when last
    // saved and how much of it was left (the rest is simulated when the
    // career is next loaded)
    public int inProgress = -1;
    public int inProgressHome;
    public int inProgressAway;
    public float inProgressLeft = 1f;

    // Between seasons (and before the first): time to build, then start
    // the season
    public bool summer = true;

    // All this season's matches are played
    public bool seasonDone;

    // Relegated out of the game: the career is over
    public bool over;

    // The season of the last administration (0: never)
    public int adminSeason;

    // A parachute payment due with this season's TV money
    public long parachute;

    // This season's money so far
    public long gate;
    public long wages;
    public long prizes;
    public long tv;
}

// ---------------- The game ----------------

public static class Career
{
    public const int League = 0;
    public const int NationalCup = 1;
    public const int LeagueCup = 2;
    public const int PlayOffs = 3;

    // Calendar slots
    const int LeagueRound = 0;
    const int CupRound = 1;
    const int CupReplay = 2;
    const int PlayOffFirstLeg = 3;
    const int PlayOffSecondLeg = 4;
    const int PlayOffReplay = 5;
    const int PlayOffFinal = 6;
    const int PlayOffFinalReplay = 7;

    // ---------------- Rules (agreed in Docs/Career Mode.md) ----------------

    public const string NationalCupName = "NATIONAL CUP";
    public const string NationalStadiumName = "NATIONAL STADIUM";

    public const long StartingMoney = 20000000;
    public const long CornerCost = 24000000;
    public const int CornerFans = 1000;
    public const float StartingRating = 1f;

    // Per StandType: None, Terrace, CoveredTerrace, SingleTier, TwoTier,
    // BigSingleTier, ThreeTier
    static readonly int[] StandFans = { 0, 2000, 3000, 5000, 10000, 12000, 18000 };
    static readonly long[] StandCosts = { 0, 2000000, 4000000, 12000000, 35000000, 45000000, 90000000 };

    // Per league, top first (the last figure carries on for any below)
    static readonly long[] TicketPrices = { 50, 28, 22 };
    static readonly long[] WageBills = { 90000000, 15000000, 3000000 };
    static readonly long[] TvMoney = { 100000000, 8000000, 1500000 };
    const long TopLeagueMeritPerPlace = 3000000;
    const long Parachute = 40000000;

    // Gate money for a win, a draw and a defeat, as a share of a full gate
    const float WinGate = 1.25f;
    const float DrawGate = 1f;
    const float LossGate = 0.5f;

    // National Cup prize money for winning each round, the final last
    static readonly long[] NationalCupPrizes = { 41000, 67000, 105000, 225000, 450000, 1000000, 2000000 };

    // League cups: what the winners get, per league; earlier rounds a share
    static readonly long[] LeagueCupWinners = { 1000000, 250000, 100000 };
    static readonly float[] LeagueCupShares = { 0.05f, 0.1f, 0.2f, 0.4f, 1f };

    // Administration: when debt passes this share of a season's wages
    const float AdministrationDebt = 0.5f;
    const int AdministrationPoints = 12;
    const int TopLeagueAdministrationPoints = 9;

    // Promotion and relegation
    const int AutomaticPromotion = 2;
    const int PlayOffPlaces = 4;
    const int Relegated = 3;
    const int CareerOverPlaces = 4;

    // Ratings: how much one match moves them, home advantage, and how far
    // the other clubs drift back to their set stars each summer
    const float RatingStep = 0.08f;
    const float RatingScale = 3f;
    const float HomeAdvantage = 0.15f;
    const float SummerDrift = 0.25f;

    // When the cups' rounds fall in the season (0 to 1; the league runs
    // from 0.02 to 0.88, the play-offs at 0.9)
    static readonly float[] NationalCupTimes = { 0.2f, 0.3f, 0.42f, 0.52f, 0.62f, 0.74f, 0.95f };
    static readonly float[] LeagueCupTimes = { 0.08f, 0.17f, 0.33f, 0.48f, 0.68f };

    public static readonly Ground NationalStadium = new Ground(
        StandType.ThreeTier, StandType.ThreeTier, StandType.ThreeTier, StandType.ThreeTier,
        filledCorners: true, name: NationalStadiumName);

    // Told when an achievement is unlocked (for Steam, when it's set up)
    public static event Action<string> AchievementUnlocked;

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        AchievementUnlocked = null;
    }

    // ---------------- Achievements ----------------

    public static readonly string[][] Achievements =
    {
        new[] { "FIRST_WIN", "FIRST WIN", "WIN YOUR FIRST CAREER MATCH" },
        new[] { "GIANT_KILLER", "GIANT KILLER", "BEAT A CLUB RATED 3 STARS ABOVE YOU" },
        new[] { "PROMOTED", "GOING UP", "WIN PROMOTION" },
        new[] { "PLAY_OFF_WINNERS", "PLAY-OFF WINNERS", "WIN A PLAY-OFF FINAL" },
        new[] { "TOP_FLIGHT", "THE BIG TIME", "REACH THE TOP LEAGUE" },
        new[] { "CHAMPIONS_0", "TOP OF THE TREE", "WIN THE TOP LEAGUE" },
        new[] { "CHAMPIONS_1", "CHAMPIONS", "WIN THE SECOND LEAGUE" },
        new[] { "CHAMPIONS_2", "FIRST TITLE", "WIN THE BOTTOM LEAGUE" },
        new[] { "NATIONAL_CUP", "CUP WINNERS", "WIN THE NATIONAL CUP" },
        new[] { "LEAGUE_CUP_0", "BIG CUP", "WIN THE TOP LEAGUE'S CUP" },
        new[] { "LEAGUE_CUP_1", "SILVERWARE", "WIN THE SECOND LEAGUE'S CUP" },
        new[] { "LEAGUE_CUP_2", "FIRST CUP", "WIN THE BOTTOM LEAGUE'S CUP" },
        new[] { "CUP_FINAL", "CUP FINAL", "REACH ANY CUP FINAL" },
        new[] { "DOUBLE", "THE DOUBLE", "WIN YOUR LEAGUE AND THE NATIONAL CUP" },
        new[] { "INVINCIBLES", "INVINCIBLES", "GO A LEAGUE SEASON UNBEATEN" },
        new[] { "THREE_TIERS", "THREE TIERS", "BUILD A THREE-TIER STAND" },
        new[] { "FULL_HOUSE", "FULL HOUSE", "A GROUND HOLDING 50,000" }
    };

    public static void Unlock(CareerData d, string id)
    {
        if (d.achievements.Contains(id))
            return;

        d.achievements.Add(id);
        AchievementUnlocked?.Invoke(id);
    }

    public static string AchievementName(string id)
    {
        foreach (string[] a in Achievements)
        {
            if (a[0] == id)
                return a[1];
        }

        return id;
    }

    // ---------------- Reports for the screens ----------------

    public class RoundReport
    {
        public CareerFixture yours;
        public readonly List<CareerFixture> others = new List<CareerFixture>();
        public long gate;
        public long wage;
        public long prize;
        public long tv;
        public float ratingBefore;
        public float ratingAfter;
        public readonly List<string> news = new List<string>();
    }

    public class SeasonReport
    {
        public int season;
        public int tier;
        public int position;
        public int clubsInLeague;
        public bool champions;
        public bool promoted;
        public bool viaPlayOffs;
        public bool relegated;
        public bool over;
        public int newTier;
        public long gate;
        public long wages;
        public long prizes;
        public long tv;
        public readonly List<string> trophies = new List<string>();

        // Every league's champions and every cup's winners
        public readonly List<string> honours = new List<string>();
    }

    public class TableRow
    {
        public string code;
        public int played;
        public int won;
        public int drawn;
        public int lost;
        public int scored;
        public int conceded;
        public int deduction;

        public int Points => won * 3 + drawn - deduction;
        public int Difference => scored - conceded;
    }

    // ---------------- Starting ----------------

    // A new career: your club in the bottom league with the starting money
    // and no ground yet (build one, then StartSeason)
    public static CareerData New(string name, string code, CareerKit home, CareerKit away,
        int badgeShape, int badgeEmblem, int matchMinutes, int seed)
    {
        CareerData d = new CareerData
        {
            name = name.Trim().ToUpperInvariant(),
            code = code.Trim().ToUpperInvariant(),
            homeKit = home.Copy(),
            awayKit = away.Copy(),
            badgeShape = badgeShape,
            badgeEmblem = badgeEmblem,
            money = StartingMoney,
            matchMinutes = matchMinutes,
            seed = seed & 0x7fffffff
        };

        IReadOnlyList<League> leagues = Clubs.Leagues;

        for (int tier = 0; tier < leagues.Count; tier++)
        {
            foreach (Club club in leagues[tier].clubs)
                d.clubs.Add(new CareerClub { code = club.code, rating = club.stars, tier = tier });
        }

        d.clubs.Add(new CareerClub { code = d.code, rating = StartingRating, tier = leagues.Count - 1 });

        return d;
    }

    public static int Tiers => Clubs.Leagues.Count;

    public static CareerClub You(CareerData d)
    {
        return Find(d, d.code);
    }

    public static CareerClub Find(CareerData d, string code)
    {
        foreach (CareerClub club in d.clubs)
        {
            if (club.code == code)
                return club;
        }

        return null;
    }

    public static bool IsYou(CareerData d, string code)
    {
        return code == d.code;
    }

    // Whether a new club could use this code (three letters, not taken)
    public static bool CodeFree(string code)
    {
        if (code == null || code.Length != 3)
            return false;

        code = code.ToUpperInvariant();

        foreach (char c in code)
        {
            if (c < 'A' || c > 'Z')
                return false;
        }

        return Clubs.Find(code) == null;
    }

    // A code for a new club's name, made the way the others were: the
    // initials of a long name, or the first three letters, then other
    // mixes of its letters until one's free. Blank if none is.
    public static string SuggestCode(string name)
    {
        List<string> words = new List<string>();

        foreach (string part in (name ?? "").ToUpperInvariant().Split(' ', '-', '.', '\'', '&'))
        {
            string letters = "";

            foreach (char c in part)
            {
                if (c >= 'A' && c <= 'Z')
                    letters += c;
            }

            if (letters.Length > 0)
                words.Add(letters);
        }

        if (words.Count == 0)
            return "";

        List<string> tries = new List<string>();

        if (words.Count >= 3)
            tries.Add("" + words[0][0] + words[1][0] + words[2][0]);

        if (words[0].Length >= 3)
            tries.Add(words[0].Substring(0, 3));

        if (words.Count >= 2)
        {
            if (words[0].Length >= 2)
                tries.Add(words[0].Substring(0, 2) + words[1][0]);

            if (words[1].Length >= 2)
                tries.Add(words[0][0] + words[1].Substring(0, 2));
        }

        // The first letter with any two that come after it
        string all = string.Concat(words);

        for (int i = 1; i < all.Length; i++)
        {
            for (int j = i + 1; j < all.Length; j++)
                tries.Add("" + all[0] + all[i] + all[j]);
        }

        foreach (string code in tries)
        {
            if (CodeFree(code))
                return code;
        }

        return "";
    }

    // ---------------- Your club as the game sees it ----------------

    public static Club ClubFor(CareerData d, string code)
    {
        if (IsYou(d, code))
            return YourClub(d);

        return Clubs.Find(code);
    }

    public static Club YourClub(CareerData d)
    {
        CareerClub you = You(d);

        return new Club(
            d.name,
            d.code,
            Stars(you != null ? you.rating : StartingRating),
            d.homeKit.ToKit(),
            d.awayKit.ToKit(),
            new Badge((BadgeShape)d.badgeShape, (BadgeEmblem)d.badgeEmblem),
            YourGround(d));
    }

    public static Ground YourGround(CareerData d)
    {
        return new Ground((StandType)d.main, (StandType)d.opposite, (StandType)d.left, (StandType)d.right, d.corners);
    }

    public static string NameOf(CareerData d, string code)
    {
        if (IsYou(d, code))
            return d.name;

        Club club = Clubs.Find(code);

        return club != null ? club.name : code;
    }

    public static int Stars(float rating)
    {
        return Mathf.Clamp(Mathf.RoundToInt(rating), 1, 5);
    }

    public static float RatingOf(CareerData d, string code)
    {
        CareerClub club = Find(d, code);

        return club != null ? club.rating : 3f;
    }

    // ---------------- Names ----------------

    public static string LeagueName(int tier)
    {
        IReadOnlyList<League> leagues = Clubs.Leagues;

        return tier >= 0 && tier < leagues.Count ? leagues[tier].name : "LEAGUE";
    }

    public static string CompetitionName(int comp, int tier)
    {
        switch (comp)
        {
            case NationalCup: return NationalCupName;
            case LeagueCup: return LeagueName(tier) + " CUP";
            case PlayOffs: return LeagueName(tier) + " PLAY-OFFS";
            default: return LeagueName(tier);
        }
    }

    // "ROUND 2", "QUARTER-FINAL"... from how many clubs are in the round
    public static string RoundName(CareerData d, CareerFixture f)
    {
        if (f.comp == League)
            return "";

        if (f.comp == PlayOffs)
        {
            if (f.round == 1)
                return f.replay ? "FINAL REPLAY" : "FINAL";

            return f.replay ? "SEMI-FINAL REPLAY" : "SEMI-FINAL, LEG " + f.leg;
        }

        CareerCup cup = CupFor(d, f.comp, f.tier);
        string name = cup != null ? CupRoundName(cup, f.round) : "ROUND " + (f.round + 1);

        return f.replay ? name + " REPLAY" : name;
    }

    static string CupRoundName(CareerCup cup, int round)
    {
        int left = cup.rounds - round;

        if (left == 1)
            return "FINAL";

        if (left == 2)
            return "SEMI-FINAL";

        if (left == 3)
            return "QUARTER-FINAL";

        return "ROUND " + (round + 1);
    }

    // ---------------- Money and the ground ----------------

    public static long StandCost(StandType type)
    {
        return StandCosts[Mathf.Clamp((int)type, 0, StandCosts.Length - 1)];
    }

    public static int StandCapacity(StandType type)
    {
        return StandFans[Mathf.Clamp((int)type, 0, StandFans.Length - 1)];
    }

    public static int Capacity(int main, int opposite, int left, int right, bool corners)
    {
        int fans =
            StandCapacity((StandType)main) + StandCapacity((StandType)opposite) +
            StandCapacity((StandType)left) + StandCapacity((StandType)right);

        if (corners)
        {
            // A corner is only built where both its stands are
            int[] sides = { main, opposite };
            int[] ends = { left, right };

            foreach (int side in sides)
            {
                foreach (int end in ends)
                {
                    if (side != 0 && end != 0)
                        fans += CornerFans;
                }
            }
        }

        return fans;
    }

    public static int Capacity(CareerData d)
    {
        return Capacity(d.main, d.opposite, d.left, d.right, d.corners);
    }

    // What changing the ground to this would cost (stands only go up;
    // corners once filled stay filled)
    public static long BuildCost(CareerData d, int main, int opposite, int left, int right, bool corners)
    {
        long cost = 0;

        cost += StepCost(d.main, main);
        cost += StepCost(d.opposite, opposite);
        cost += StepCost(d.left, left);
        cost += StepCost(d.right, right);

        if (corners && !d.corners)
            cost += CornerCost;

        return cost;
    }

    static long StepCost(int from, int to)
    {
        return Math.Max(0, StandCost((StandType)to) - StandCost((StandType)from));
    }

    // Builds it if it's affordable (and you're not in debt)
    public static bool Build(CareerData d, int main, int opposite, int left, int right, bool corners)
    {
        if (main < d.main || opposite < d.opposite || left < d.left || right < d.right || (d.corners && !corners))
            return false;

        long cost = BuildCost(d, main, opposite, left, right, corners);

        if (d.money < 0 || cost > d.money)
            return false;

        d.money -= cost;
        d.main = main;
        d.opposite = opposite;
        d.left = left;
        d.right = right;
        d.corners = corners;

        if (main == (int)StandType.ThreeTier || opposite == (int)StandType.ThreeTier ||
            left == (int)StandType.ThreeTier || right == (int)StandType.ThreeTier)
        {
            Unlock(d, "THREE_TIERS");
        }

        if (Capacity(d) >= 50000)
            Unlock(d, "FULL_HOUSE");

        return true;
    }

    // Past this much debt the club goes into administration
    public static long DebtLimit(int tier)
    {
        return (long)(WageBill(tier) * AdministrationDebt);
    }

    public static int AdministrationPenalty(int tier)
    {
        return tier == 0 ? TopLeagueAdministrationPoints : AdministrationPoints;
    }

    public static long TicketPrice(int tier)
    {
        return TicketPrices[Mathf.Clamp(tier, 0, TicketPrices.Length - 1)];
    }

    public static long WageBill(int tier)
    {
        return WageBills[Mathf.Clamp(tier, 0, WageBills.Length - 1)];
    }

    // TV and league money for a season, paid in instalments after each
    // league match (as real clubs get it through the season)
    public static long TvMoneyFor(int tier)
    {
        return TvMoney[Mathf.Clamp(tier, 0, TvMoney.Length - 1)];
    }

    // The top league's merit money, paid at the end of the season by
    // where you finish
    public static long MeritPayment(int tier, int position, int clubs)
    {
        return tier == 0 ? TopLeagueMeritPerPlace * Math.Max(0, clubs - position) : 0;
    }

    // ---------------- The season ----------------

    // Works out this season's calendar: every league's fixtures, the cups
    // and the play-offs
    public static void StartSeason(CareerData d)
    {
        d.slots.Clear();
        d.fixtures.Clear();
        d.ties.Clear();
        d.cups.Clear();
        d.playOffWinners.Clear();
        d.summer = false;
        d.seasonDone = false;
        d.inProgress = -1;
        d.gate = d.wages = d.prizes = d.tv = 0;

        foreach (CareerClub club in d.clubs)
            club.deduction = 0;

        int tiers = Tiers;

        for (int tier = 0; tier < tiers; tier++)
        {
            AddLeagueFixtures(d, tier);
            d.playOffWinners.Add("");
        }

        // The National Cup: everyone. The bottom league's clubs play the
        // first round, if one's needed to cut the field down.
        List<string> everyone = new List<string>();
        List<string> bottomFirst = new List<string>();

        for (int tier = tiers - 1; tier >= 0; tier--)
        {
            List<string> inTier = ClubsIn(d, tier);
            Shuffle(inTier, Rng(d, 900 + tier));
            bottomFirst.AddRange(inTier);
        }

        everyone.AddRange(bottomFirst);
        AddCup(d, NationalCup, -1, everyone, NationalCupTimes);

        // A cup for each league: the lowest-rated clubs play the first round
        for (int tier = 0; tier < tiers; tier++)
        {
            List<string> inTier = ClubsIn(d, tier);
            inTier.Sort((x, y) => RatingOf(d, x).CompareTo(RatingOf(d, y)));
            AddCup(d, LeagueCup, tier, inTier, LeagueCupTimes);
        }

        // Play-offs in every league but the top one
        for (int tier = 1; tier < tiers; tier++)
        {
            AddSlot(d, 0.9f, PlayOffFirstLeg, PlayOffs, tier, 0);
            AddSlot(d, 0.905f, PlayOffSecondLeg, PlayOffs, tier, 0);
            AddSlot(d, 0.92f, PlayOffFinal, PlayOffs, tier, 1);
        }

        SortSlots(d);
    }

    public static List<string> ClubsIn(CareerData d, int tier)
    {
        List<string> codes = new List<string>();

        foreach (CareerClub club in d.clubs)
        {
            if (club.tier == tier)
                codes.Add(club.code);
        }

        return codes;
    }

    // Everyone home and away (the circle method; with an odd number, one
    // club sits each round out)
    static void AddLeagueFixtures(CareerData d, int tier)
    {
        List<string> teams = ClubsIn(d, tier);

        if (teams.Count < 2)
            return;

        Shuffle(teams, Rng(d, 100 + tier));

        if (teams.Count % 2 == 1)
            teams.Add(null);

        int n = teams.Count;
        int half = n - 1;
        int totalRounds = half * 2;

        for (int r = 0; r < half; r++)
        {
            for (int i = 0; i < n / 2; i++)
            {
                string a = teams[i];
                string b = teams[n - 1 - i];

                if (a == null || b == null)
                    continue;

                // Spread home games out: swap every other round, and for the
                // fixed club every round
                bool swap = i == 0 ? r % 2 == 1 : (r + i) % 2 == 1;
                string home = swap ? b : a;
                string away = swap ? a : b;

                AddLeagueMatch(d, tier, r, totalRounds, home, away);
                AddLeagueMatch(d, tier, r + half, totalRounds, away, home);
            }

            // Turn the wheel: everyone but the first moves round one
            string last = teams[n - 1];
            teams.RemoveAt(n - 1);
            teams.Insert(1, last);
        }

        for (int r = 0; r < totalRounds; r++)
            AddSlot(d, LeagueTime(r, totalRounds), LeagueRound, League, tier, r);
    }

    static float LeagueTime(int round, int rounds)
    {
        return 0.02f + 0.86f * (round + 0.5f) / rounds;
    }

    static void AddLeagueMatch(CareerData d, int tier, int round, int rounds, string home, string away)
    {
        d.fixtures.Add(new CareerFixture
        {
            id = d.nextId++,
            time = LeagueTime(round, rounds),
            comp = League,
            tier = tier,
            round = round,
            home = home,
            away = away
        });
    }

    // A knockout cup: if the field isn't a power of two, the first round
    // (played by the first clubs listed) cuts it down to one
    static void AddCup(CareerData d, int comp, int tier, List<string> clubs, float[] times)
    {
        int count = clubs.Count;

        if (count < 2)
            return;

        int power = 1;

        while (power * 2 <= count)
            power *= 2;

        CareerCup cup = new CareerCup { comp = comp, tier = tier };

        int rounds = 0;

        for (int p = power; p > 1; p /= 2)
            rounds++;

        if (count > power)
        {
            int playing = (count - power) * 2;

            cup.entrants.AddRange(clubs.GetRange(0, playing));
            cup.byes.AddRange(clubs.GetRange(playing, count - playing));
            rounds++;
        }
        else
        {
            cup.entrants.AddRange(clubs);
        }

        cup.rounds = rounds;
        d.cups.Add(cup);

        for (int r = 0; r < rounds; r++)
        {
            float time = times[Mathf.Max(0, times.Length - rounds + r)];

            // Leagues' cups a touch apart, so each has its own night
            if (comp == LeagueCup)
                time += 0.001f * tier;

            AddSlot(d, time, CupRound, comp, tier, r);
        }
    }

    static CareerSlot AddSlot(CareerData d, float time, int kind, int comp, int tier, int round)
    {
        CareerSlot slot = new CareerSlot { time = time, kind = kind, comp = comp, tier = tier, round = round };
        d.slots.Add(slot);

        return slot;
    }

    static void SortSlots(CareerData d)
    {
        d.slots.Sort((x, y) => x.time.CompareTo(y.time));
    }

    public static CareerCup CupFor(CareerData d, int comp, int tier)
    {
        foreach (CareerCup cup in d.cups)
        {
            if (cup.comp == comp && (comp == NationalCup || cup.tier == tier))
                return cup;
        }

        return null;
    }

    // ---------------- Going through the season ----------------

    // Your next match, playing out everything before it. Null when the
    // season's over.
    public static CareerFixture NextFixture(CareerData d)
    {
        while (true)
        {
            CareerSlot slot = FirstOpenSlot(d);

            if (slot == null)
            {
                d.seasonDone = true;
                return null;
            }

            PrepareSlot(d, slot);

            CareerFixture yours = YourFixtureIn(d, slot);

            if (yours != null)
                return yours;

            FinishSlot(d, slot, null);
        }
    }

    static CareerSlot FirstOpenSlot(CareerData d)
    {
        foreach (CareerSlot slot in d.slots)
        {
            if (!slot.done)
                return slot;
        }

        return null;
    }

    static List<CareerFixture> FixturesIn(CareerData d, CareerSlot slot)
    {
        List<CareerFixture> list = new List<CareerFixture>();

        foreach (CareerFixture f in d.fixtures)
        {
            if (Mathf.Approximately(f.time, slot.time) && f.comp == slot.comp && f.tier == slot.tier && InSlot(f, slot))
                list.Add(f);
        }

        return list;
    }

    static bool InSlot(CareerFixture f, CareerSlot slot)
    {
        switch (slot.kind)
        {
            case LeagueRound: return f.comp == League && f.round == slot.round;
            case CupRound: return f.round == slot.round && !f.replay;
            case CupReplay: return f.round == slot.round && f.replay;
            default: return f.comp == PlayOffs;
        }
    }

    static CareerFixture YourFixtureIn(CareerData d, CareerSlot slot)
    {
        foreach (CareerFixture f in FixturesIn(d, slot))
        {
            if (!f.played && (IsYou(d, f.home) || IsYou(d, f.away)))
                return f;
        }

        return null;
    }

    // Draws the cup round or the play-offs when they come round
    static void PrepareSlot(CareerData d, CareerSlot slot)
    {
        if (slot.kind == CupRound)
        {
            CareerCup cup = CupFor(d, slot.comp, slot.tier);

            if (cup != null && cup.round < slot.round)
                DrawCupRound(d, cup, slot);
        }
        else if (slot.kind == PlayOffFirstLeg && !HasFixtures(d, slot))
        {
            DrawPlayOffs(d, slot);
        }
        else if (slot.kind == PlayOffSecondLeg && !HasFixtures(d, slot))
        {
            foreach (CareerTie tie in d.ties)
            {
                if (tie.comp == PlayOffs && tie.tier == slot.tier && tie.round == 0)
                    AddTieMatch(d, tie, slot.time, tie.a, tie.b, false, 2, false);
            }
        }
        else if (slot.kind == PlayOffFinal && !HasFixtures(d, slot))
        {
            List<string> finalists = new List<string>();

            foreach (CareerTie tie in d.ties)
            {
                if (tie.comp == PlayOffs && tie.tier == slot.tier && tie.round == 0 && tie.winner != "")
                    finalists.Add(tie.winner);
            }

            if (finalists.Count == 2)
            {
                CareerTie final = NewTie(d, PlayOffs, slot.tier, 1, finalists[0], finalists[1]);
                AddTieMatch(d, final, slot.time, final.a, final.b, true, 0, false);
            }
        }
    }

    static bool HasFixtures(CareerData d, CareerSlot slot)
    {
        return FixturesIn(d, slot).Count > 0;
    }

    static void DrawCupRound(CareerData d, CareerCup cup, CareerSlot slot)
    {
        cup.round = slot.round;

        List<string> draw = new List<string>(cup.entrants);
        Shuffle(draw, Rng(d, 2000 + cup.comp * 100 + cup.tier * 10 + slot.round));

        int left = cup.rounds - slot.round;
        bool neutral = cup.comp == NationalCup ? left <= 2 : left == 1;

        for (int i = 0; i + 1 < draw.Count; i += 2)
        {
            CareerTie tie = NewTie(d, cup.comp, cup.tier, slot.round, draw[i], draw[i + 1]);
            AddTieMatch(d, tie, slot.time, tie.a, tie.b, neutral, 0, false);

            if (IsYou(d, tie.a) || IsYou(d, tie.b))
            {
                if (left == 1)
                    Unlock(d, "CUP_FINAL");
            }
        }

        cup.entrants.Clear();
    }

    static CareerTie NewTie(CareerData d, int comp, int tier, int round, string a, string b)
    {
        CareerTie tie = new CareerTie { id = d.nextId++, comp = comp, tier = tier, round = round, a = a, b = b };
        d.ties.Add(tie);

        return tie;
    }

    static CareerFixture AddTieMatch(CareerData d, CareerTie tie, float time, string home, string away,
        bool neutral, int leg, bool replay)
    {
        CareerFixture f = new CareerFixture
        {
            id = d.nextId++,
            time = time,
            comp = tie.comp,
            tier = tie.tier,
            round = tie.round,
            tie = tie.id,
            leg = leg,
            replay = replay,
            home = home,
            away = away,
            neutral = neutral
        };

        d.fixtures.Add(f);

        return f;
    }

    // 3rd plays 6th and 4th plays 5th, the lower-placed club at home first
    static void DrawPlayOffs(CareerData d, CareerSlot slot)
    {
        List<TableRow> table = Table(d, slot.tier);

        if (table.Count < AutomaticPromotion + PlayOffPlaces)
            return;

        string third = table[AutomaticPromotion].code;
        string fourth = table[AutomaticPromotion + 1].code;
        string fifth = table[AutomaticPromotion + 2].code;
        string sixth = table[AutomaticPromotion + 3].code;

        CareerTie one = NewTie(d, PlayOffs, slot.tier, 0, third, sixth);
        CareerTie two = NewTie(d, PlayOffs, slot.tier, 0, fourth, fifth);

        AddTieMatch(d, one, slot.time, sixth, third, false, 1, false);
        AddTieMatch(d, two, slot.time, fifth, fourth, false, 1, false);
    }

    // ---------------- Results ----------------

    // You played it: the final score, then the rest of the round
    public static RoundReport Play(CareerData d, CareerFixture fixture, int homeGoals, int awayGoals)
    {
        return Finish(d, fixture, homeGoals, awayGoals, false);
    }

    // The game works it out
    public static RoundReport Simulate(CareerData d, CareerFixture fixture)
    {
        Score(d, fixture, out int home, out int away);

        return Finish(d, fixture, home, away, true);
    }

    // A match left part-way: the score so far stands, and the rest of it
    // (share: how much of it was left, 0 to 1) is worked out by chance
    public static RoundReport SimulateRest(CareerData d, CareerFixture fixture,
        int homeSoFar, int awaySoFar, float share)
    {
        Score(d, fixture, out int home, out int away, Mathf.Clamp01(share));

        return Finish(d, fixture, homeSoFar + home, awaySoFar + away, true);
    }

    // Before you kick off one of your matches: it's marked as being played,
    // so if the game closes part-way the rest of it is simulated
    public static void MarkInProgress(CareerData d, CareerFixture fixture)
    {
        d.inProgress = fixture.id;
        d.inProgressHome = 0;
        d.inProgressAway = 0;
        d.inProgressLeft = 1f;
    }

    // A match you'd started and not finished: the rest of it simulated.
    // Null if there wasn't one.
    public static RoundReport FinishInProgress(CareerData d)
    {
        CareerFixture fixture = d.inProgress >= 0 ? FixtureById(d, d.inProgress) : null;

        d.inProgress = -1;

        if (fixture == null || fixture.played)
            return null;

        return SimulateRest(d, fixture, d.inProgressHome, d.inProgressAway, d.inProgressLeft);
    }

    static RoundReport Finish(CareerData d, CareerFixture fixture, int homeGoals, int awayGoals, bool simulated)
    {
        RoundReport report = new RoundReport { yours = fixture };
        CareerClub you = You(d);

        report.ratingBefore = you.rating;

        long moneyBefore = d.money;
        long gateBefore = d.gate;
        long wagesBefore = d.wages;
        long prizesBefore = d.prizes;
        long tvBefore = d.tv;

        d.inProgress = -1;
        Record(d, fixture, homeGoals, awayGoals, simulated);

        CareerSlot slot = SlotOf(d, fixture);

        if (slot != null)
            FinishSlot(d, slot, report);

        report.ratingAfter = you.rating;
        report.gate = d.gate - gateBefore;
        report.wage = d.wages - wagesBefore;
        report.prize = d.prizes - prizesBefore;
        report.tv = d.tv - tvBefore;

        CheckAdministration(d, report);

        return report;
    }

    static CareerSlot SlotOf(CareerData d, CareerFixture f)
    {
        foreach (CareerSlot slot in d.slots)
        {
            if (!slot.done && Mathf.Approximately(slot.time, f.time) && slot.comp == f.comp && slot.tier == f.tier && InSlot(f, slot))
                return slot;
        }

        return null;
    }

    // Plays out the rest of a slot, then settles its ties
    static void FinishSlot(CareerData d, CareerSlot slot, RoundReport report)
    {
        foreach (CareerFixture f in FixturesIn(d, slot))
        {
            if (f.played)
                continue;

            Score(d, f, out int home, out int away);
            Record(d, f, home, away, true);

            if (report != null && f != report.yours)
                report.others.Add(f);
        }

        if (report != null)
        {
            foreach (CareerFixture f in FixturesIn(d, slot))
            {
                if (f != report.yours && !report.others.Contains(f))
                    report.others.Add(f);
            }
        }

        slot.done = true;

        switch (slot.kind)
        {
            case CupRound:
            case CupReplay:
                SettleCupRound(d, slot, report);
                break;

            case PlayOffSecondLeg:
            case PlayOffReplay:
                SettlePlayOffSemis(d, slot);
                break;

            case PlayOffFinal:
            case PlayOffFinalReplay:
                SettlePlayOffFinal(d, slot, report);
                break;
        }

        SortSlots(d);
    }

    // A result: the score, both clubs' ratings, and your money
    static void Record(CareerData d, CareerFixture f, int homeGoals, int awayGoals, bool simulated)
    {
        f.played = true;
        f.simulated = simulated;
        f.homeGoals = homeGoals;
        f.awayGoals = awayGoals;

        CareerClub home = Find(d, f.home);
        CareerClub away = Find(d, f.away);

        float homeRating = home != null ? home.rating : 3f;
        float awayRating = away != null ? away.rating : 3f;

        if (home != null && away != null)
        {
            float advantage = f.neutral ? 0f : HomeAdvantage;
            float expected = 1f / (1f + Mathf.Pow(10f, -(homeRating - awayRating + advantage) / RatingScale));
            float actual = homeGoals > awayGoals ? 1f : homeGoals == awayGoals ? 0.5f : 0f;
            float change = RatingStep * (actual - expected);

            home.rating = Mathf.Clamp(home.rating + change, 0.5f, 5.5f);
            away.rating = Mathf.Clamp(away.rating - change, 0.5f, 5.5f);
        }

        bool youHome = IsYou(d, f.home);
        bool youAway = IsYou(d, f.away);

        if (!youHome && !youAway)
            return;

        int ours = youHome ? homeGoals : awayGoals;
        int theirs = youHome ? awayGoals : homeGoals;
        float theirRating = youHome ? awayRating : homeRating;
        float ourRating = youHome ? homeRating : awayRating;

        // Gate money at home (not on neutral grounds)
        if (youHome && !f.neutral)
        {
            float share = ours > theirs ? WinGate : ours == theirs ? DrawGate : LossGate;
            long gate = (long)(Capacity(d) * TicketPrice(You(d).tier) * share);

            d.gate += gate;
            d.money += gate;
        }

        // Wages out and TV money in, a little after every league match
        if (f.comp == League)
        {
            int matches = Math.Max(1, (ClubsIn(d, You(d).tier).Count - 1) * 2);
            long wage = WageBill(You(d).tier) / matches;
            long tv = TvMoneyFor(You(d).tier) / matches;

            d.wages += wage;
            d.money -= wage;
            d.tv += tv;
            d.money += tv;
        }

        if (ours > theirs)
        {
            Unlock(d, "FIRST_WIN");

            if (Stars(theirRating) - Stars(ourRating) >= 3)
                Unlock(d, "GIANT_KILLER");
        }
    }

    // A simulated score: goals for each side from the two ratings, by
    // chance (each a Poisson count), with a little home advantage. share:
    // how much of a match to play (all of it, or what was left)
    static void Score(CareerData d, CareerFixture f, out int home, out int away, float share = 1f)
    {
        System.Random random = Rng(d, 5000000 + f.id);

        float difference = RatingOf(d, f.home) - RatingOf(d, f.away);
        float advantage = f.neutral ? 0f : 0.1f;

        float homeGoals = Mathf.Clamp(1.35f * Mathf.Exp(0.25f * difference + advantage), 0.2f, 4.5f);
        float awayGoals = Mathf.Clamp(1.35f * Mathf.Exp(-0.25f * difference - advantage), 0.2f, 4.5f);

        home = Poisson(random, homeGoals * share);
        away = Poisson(random, awayGoals * share);
    }

    static int Poisson(System.Random random, float mean)
    {
        double limit = Math.Exp(-mean);
        double product = random.NextDouble();
        int count = 0;

        while (product > limit && count < 12)
        {
            product *= random.NextDouble();
            count++;
        }

        return count;
    }

    // ---------------- Cups ----------------

    // Winners go through; drawn ties are replayed at the other ground (or
    // the same neutral one) until someone wins
    static void SettleCupRound(CareerData d, CareerSlot slot, RoundReport report)
    {
        CareerCup cup = CupFor(d, slot.comp, slot.tier);

        if (cup == null)
            return;

        bool replays = false;

        foreach (CareerTie tie in d.ties)
        {
            if (tie.comp != cup.comp || tie.round != slot.round || tie.winner != "" ||
                (cup.comp == LeagueCup && tie.tier != cup.tier))
            {
                continue;
            }

            CareerFixture last = LastMatch(d, tie);

            if (last == null || !last.played)
                continue;

            if (last.homeGoals != last.awayGoals)
            {
                tie.winner = last.homeGoals > last.awayGoals ? last.home : last.away;
                PayCupPrize(d, cup, tie, report);
                continue;
            }

            // A replay, the venue swapped
            float time = slot.time + 0.004f;

            if (!HasSlot(d, time, CupReplay, cup.comp, cup.tier, slot.round))
                AddSlot(d, time, CupReplay, cup.comp, cup.tier, slot.round);

            AddTieMatch(d, tie, time, last.away, last.home, last.neutral, last.leg + 1, true);
            replays = true;
        }

        if (replays)
            return;

        // Everyone through: the next round's draw, or the trophy
        List<string> through = new List<string>();

        foreach (CareerTie tie in d.ties)
        {
            if (tie.comp == cup.comp && tie.round == slot.round && tie.winner != "" &&
                (cup.comp == NationalCup || tie.tier == cup.tier))
            {
                through.Add(tie.winner);
            }
        }

        if (slot.round == cup.rounds - 1)
        {
            if (through.Count > 0)
            {
                cup.winner = through[0];

                if (IsYou(d, cup.winner))
                {
                    string name = CompetitionName(cup.comp, cup.tier) + " WINNERS";
                    d.trophies.Add(new CareerTrophy { season = d.season, name = name });
                    Unlock(d, cup.comp == NationalCup ? "NATIONAL_CUP" : "LEAGUE_CUP_" + Mathf.Clamp(cup.tier, 0, 2));
                    report?.news.Add("YOU'VE WON THE " + CompetitionName(cup.comp, cup.tier) + "!");
                }
            }

            return;
        }

        cup.entrants.Clear();
        cup.entrants.AddRange(through);

        if (slot.round == 0)
        {
            cup.entrants.AddRange(cup.byes);
            cup.byes.Clear();
        }
    }

    static bool HasSlot(CareerData d, float time, int kind, int comp, int tier, int round)
    {
        foreach (CareerSlot s in d.slots)
        {
            if (Mathf.Approximately(s.time, time) && s.kind == kind && s.comp == comp && s.tier == tier && s.round == round)
                return true;
        }

        return false;
    }

    static CareerFixture LastMatch(CareerData d, CareerTie tie)
    {
        CareerFixture last = null;

        foreach (CareerFixture f in d.fixtures)
        {
            if (f.tie == tie.id && (last == null || f.time >= last.time))
                last = f;
        }

        return last;
    }

    static void PayCupPrize(CareerData d, CareerCup cup, CareerTie tie, RoundReport report)
    {
        if (!IsYou(d, tie.winner))
            return;

        long prize;

        if (cup.comp == NationalCup)
        {
            int index = NationalCupPrizes.Length - cup.rounds + tie.round;
            prize = NationalCupPrizes[Mathf.Clamp(index, 0, NationalCupPrizes.Length - 1)];
        }
        else
        {
            int index = LeagueCupShares.Length - cup.rounds + tie.round;
            long winners = LeagueCupWinners[Mathf.Clamp(cup.tier, 0, LeagueCupWinners.Length - 1)];
            prize = (long)(winners * LeagueCupShares[Mathf.Clamp(index, 0, LeagueCupShares.Length - 1)]);
        }

        d.prizes += prize;
        d.money += prize;
    }

    // ---------------- Play-offs ----------------

    // Over two legs; level on aggregate, a replay at the higher-placed
    // club's ground until someone wins
    static void SettlePlayOffSemis(CareerData d, CareerSlot slot)
    {
        foreach (CareerTie tie in d.ties)
        {
            if (tie.comp != PlayOffs || tie.tier != slot.tier || tie.round != 0 || tie.winner != "")
                continue;

            CareerFixture last = LastMatch(d, tie);

            if (last == null || !last.played)
                continue;

            if (last.replay)
            {
                if (last.homeGoals != last.awayGoals)
                {
                    tie.winner = last.homeGoals > last.awayGoals ? last.home : last.away;
                    continue;
                }
            }
            else
            {
                int a = 0;
                int b = 0;

                foreach (CareerFixture f in d.fixtures)
                {
                    if (f.tie != tie.id || !f.played)
                        continue;

                    a += f.home == tie.a ? f.homeGoals : f.awayGoals;
                    b += f.home == tie.b ? f.homeGoals : f.awayGoals;
                }

                if (a != b)
                {
                    tie.winner = a > b ? tie.a : tie.b;
                    continue;
                }
            }

            float time = slot.time + 0.003f;

            if (!HasSlot(d, time, PlayOffReplay, PlayOffs, slot.tier, 0))
                AddSlot(d, time, PlayOffReplay, PlayOffs, slot.tier, 0);

            AddTieMatch(d, tie, time, tie.a, tie.b, false, last.leg + 1, true);
        }
    }

    static void SettlePlayOffFinal(CareerData d, CareerSlot slot, RoundReport report)
    {
        foreach (CareerTie tie in d.ties)
        {
            if (tie.comp != PlayOffs || tie.tier != slot.tier || tie.round != 1 || tie.winner != "")
                continue;

            CareerFixture last = LastMatch(d, tie);

            if (last == null || !last.played)
                continue;

            if (last.homeGoals != last.awayGoals)
            {
                tie.winner = last.homeGoals > last.awayGoals ? last.home : last.away;
                d.playOffWinners[slot.tier] = tie.winner;

                if (IsYou(d, tie.winner))
                {
                    Unlock(d, "PLAY_OFF_WINNERS");
                    report?.news.Add("PLAY-OFF WINNERS: YOU'RE GOING UP!");
                }

                continue;
            }

            float time = slot.time + 0.003f;

            if (!HasSlot(d, time, PlayOffFinalReplay, PlayOffs, slot.tier, 1))
                AddSlot(d, time, PlayOffFinalReplay, PlayOffs, slot.tier, 1);

            AddTieMatch(d, tie, time, last.away, last.home, true, last.leg + 1, true);
        }
    }

    // ---------------- Debt ----------------

    // Too deep in debt: administration, points docked and the debt cleared
    static void CheckAdministration(CareerData d, RoundReport report)
    {
        CareerClub you = You(d);

        if (d.money >= -DebtLimit(you.tier) || d.adminSeason == d.season)
            return;

        int points = AdministrationPenalty(you.tier);

        you.deduction += points;
        d.adminSeason = d.season;
        d.money = 0;

        report?.news.Add("THE CLUB HAS GONE INTO ADMINISTRATION: " + points + " POINTS DEDUCTED");
    }

    // ---------------- Tables ----------------

    public static List<TableRow> Table(CareerData d, int tier)
    {
        Dictionary<string, TableRow> rows = new Dictionary<string, TableRow>();

        foreach (CareerClub club in d.clubs)
        {
            if (club.tier == tier)
                rows[club.code] = new TableRow { code = club.code, deduction = club.deduction };
        }

        foreach (CareerFixture f in d.fixtures)
        {
            if (f.comp != League || f.tier != tier || !f.played)
                continue;

            if (!rows.TryGetValue(f.home, out TableRow home) || !rows.TryGetValue(f.away, out TableRow away))
                continue;

            home.played++;
            away.played++;
            home.scored += f.homeGoals;
            home.conceded += f.awayGoals;
            away.scored += f.awayGoals;
            away.conceded += f.homeGoals;

            if (f.homeGoals > f.awayGoals)
            {
                home.won++;
                away.lost++;
            }
            else if (f.homeGoals < f.awayGoals)
            {
                away.won++;
                home.lost++;
            }
            else
            {
                home.drawn++;
                away.drawn++;
            }
        }

        List<TableRow> table = new List<TableRow>(rows.Values);

        table.Sort((x, y) =>
        {
            int c = y.Points.CompareTo(x.Points);

            if (c == 0)
                c = y.Difference.CompareTo(x.Difference);

            if (c == 0)
                c = y.scored.CompareTo(x.scored);

            if (c == 0)
                c = string.CompareOrdinal(x.code, y.code);

            return c;
        });

        return table;
    }

    public static int Position(CareerData d, string code, int tier)
    {
        List<TableRow> table = Table(d, tier);

        for (int i = 0; i < table.Count; i++)
        {
            if (table[i].code == code)
                return i + 1;
        }

        return 0;
    }

    // ---------------- The end of a season ----------------

    // The final tables, money, trophies, promotion and relegation; then
    // the next season's leagues. Sets d.over if you've gone down out of
    // the bottom league.
    public static SeasonReport EndSeason(CareerData d)
    {
        int tiers = Tiers;
        CareerClub you = You(d);

        SeasonReport report = new SeasonReport
        {
            season = d.season,
            tier = you.tier,
            newTier = you.tier
        };

        List<List<TableRow>> tables = new List<List<TableRow>>();

        for (int tier = 0; tier < tiers; tier++)
            tables.Add(Table(d, tier));

        List<TableRow> mine = tables[you.tier];

        for (int tier = 0; tier < tiers; tier++)
        {
            if (tables[tier].Count > 0)
                report.honours.Add(LeagueName(tier) + " CHAMPIONS: " + NameOf(d, tables[tier][0].code));
        }

        foreach (CareerCup cup in d.cups)
        {
            if (cup.winner != "")
                report.honours.Add(CompetitionName(cup.comp, cup.tier) + ": " + NameOf(d, cup.winner));
        }

        for (int tier = 1; tier < tiers && tier < d.playOffWinners.Count; tier++)
        {
            if (d.playOffWinners[tier] != "")
                report.honours.Add(LeagueName(tier) + " PLAY-OFFS: " + NameOf(d, d.playOffWinners[tier]));
        }

        report.position = Position(d, d.code, you.tier);
        report.clubsInLeague = mine.Count;
        report.champions = report.position == 1;

        // Merit money for where you finished (top league), and any parachute
        long tv = MeritPayment(you.tier, report.position, mine.Count) + d.parachute;
        d.parachute = 0;
        d.tv += tv;
        d.money += tv;

        // Who goes up and down
        List<string>[] up = new List<string>[tiers];
        List<string>[] down = new List<string>[tiers];

        for (int tier = 0; tier < tiers; tier++)
        {
            up[tier] = new List<string>();
            down[tier] = new List<string>();
            List<TableRow> table = tables[tier];

            if (tier > 0)
            {
                for (int i = 0; i < AutomaticPromotion && i < table.Count; i++)
                    up[tier].Add(table[i].code);

                string playOff = d.playOffWinners.Count > tier ? d.playOffWinners[tier] : "";

                if (!string.IsNullOrEmpty(playOff) && !up[tier].Contains(playOff))
                    up[tier].Add(playOff);
            }

            if (tier < tiers - 1)
            {
                for (int i = Math.Max(0, table.Count - Relegated); i < table.Count; i++)
                    down[tier].Add(table[i].code);
            }
        }

        // Your season
        string leagueName = LeagueName(you.tier);

        if (report.champions)
        {
            report.trophies.Add(leagueName + " CHAMPIONS");
            Unlock(d, "CHAMPIONS_" + Mathf.Clamp(you.tier, 0, 2));

            CareerCup national = CupFor(d, NationalCup, -1);

            if (national != null && IsYou(d, national.winner))
                Unlock(d, "DOUBLE");
        }

        if (up[you.tier].Contains(d.code))
        {
            report.promoted = true;
            report.viaPlayOffs = report.position > AutomaticPromotion;
            report.newTier = you.tier - 1;

            if (report.viaPlayOffs)
                report.trophies.Add(leagueName + " PLAY-OFF WINNERS");
            else if (!report.champions)
                report.trophies.Add("PROMOTED FROM " + leagueName);

            Unlock(d, "PROMOTED");

            if (report.newTier == 0)
                Unlock(d, "TOP_FLIGHT");
        }
        else if (down[you.tier].Contains(d.code))
        {
            report.relegated = true;
            report.newTier = you.tier + 1;

            if (you.tier == 0)
                d.parachute = Parachute;
        }
        else if (you.tier == tiers - 1 && report.position > mine.Count - CareerOverPlaces)
        {
            report.relegated = true;
            report.over = true;
        }

        TableRow yourRow = mine.Find(r => r.code == d.code);

        if (yourRow != null && yourRow.lost == 0 && yourRow.played > 0)
            Unlock(d, "INVINCIBLES");

        foreach (CareerTrophy trophy in d.trophies)
        {
            if (trophy.season == d.season)
                report.trophies.Add(trophy.name);
        }

        foreach (string name in report.trophies)
        {
            if (!d.trophies.Exists(t => t.season == d.season && t.name == name))
                d.trophies.Add(new CareerTrophy { season = d.season, name = name });
        }

        report.gate = d.gate;
        report.wages = d.wages;
        report.prizes = d.prizes;
        report.tv = d.tv;

        d.history.Add(new CareerSeason
        {
            season = d.season,
            tier = you.tier,
            position = report.position,
            note = report.champions ? "CHAMPIONS" : report.promoted ? "PROMOTED" : report.relegated ? "RELEGATED" : ""
        });

        if (report.over)
        {
            d.over = true;
            return report;
        }

        // Move everyone for next season
        for (int tier = 0; tier < tiers; tier++)
        {
            foreach (string code in up[tier])
                Find(d, code).tier = tier - 1;

            foreach (string code in down[tier])
                Find(d, code).tier = tier + 1;
        }

        // The other clubs drift back towards the stars they were given
        foreach (CareerClub club in d.clubs)
        {
            if (IsYou(d, club.code))
                continue;

            Club set = Clubs.Find(club.code);

            if (set != null)
                club.rating += (set.stars - club.rating) * SummerDrift;
        }

        d.season++;
        d.summer = true;
        d.seasonDone = false;
        d.slots.Clear();
        d.fixtures.Clear();
        d.ties.Clear();
        d.cups.Clear();

        return report;
    }

    // ---------------- For the screens ----------------

    // Colours for designing a kit: the clubs' own, and a few more
    public static readonly string[] ColourNames =
    {
        "WHITE", "BLACK", "RED", "CLARET", "NAVY", "BLUE", "ROYAL BLUE",
        "SKY BLUE", "LIGHT BLUE", "TURQUOISE", "GREEN", "DARK GREEN",
        "LIME GREEN", "YELLOW", "GOLD", "AMBER", "TANGERINE", "ORANGE",
        "PINK", "PURPLE", "GREY"
    };

    public static readonly string[] ColourHexes =
    {
        "F0F0F0", "121214", "D4121A", "7A1634", "182254", "1C48C4", "123496",
        "6EACE4", "A0CEF0", "1EBEB4", "009648", "005A32",
        "8CD232", "FAD414", "FDB913", "F59E16", "F7861E", "F07018",
        "F078AA", "5C2680", "828288"
    };

    public static int ColourIndex(string hex)
    {
        int index = Array.IndexOf(ColourHexes, (hex ?? "").ToUpperInvariant());

        return index < 0 ? 0 : index;
    }

    public static readonly string[] StandNames =
    {
        "NONE", "TERRACE", "COVERED TERRACE", "SINGLE TIER", "TWO TIER", "BIG SINGLE TIER", "THREE TIER"
    };

    public static string StandName(int type)
    {
        return StandNames[Mathf.Clamp(type, 0, StandNames.Length - 1)];
    }

    // 1ST, 2ND, 3RD, 4TH, 11TH, 21ST...
    public static string Ordinal(int n)
    {
        int lastTwo = n % 100;

        if (lastTwo >= 11 && lastTwo <= 13)
            return n + "TH";

        switch (n % 10)
        {
            case 1: return n + "ST";
            case 2: return n + "ND";
            case 3: return n + "RD";
            default: return n + "TH";
        }
    }

    // Where a place in a league leads: 1 up (or the title, at the top),
    // 2 the play-offs, 3 down (out of the game, for you, from the bottom
    // league), 0 nowhere
    public static int Zone(int tier, int position, int clubs)
    {
        if (position == 1 || (tier > 0 && position <= AutomaticPromotion))
            return 1;

        if (tier > 0 && position <= AutomaticPromotion + PlayOffPlaces)
            return 2;

        int drop = tier < Tiers - 1 ? Relegated : CareerOverPlaces;

        return position > clubs - drop ? 3 : 0;
    }

    public static CareerFixture FixtureById(CareerData d, int id)
    {
        foreach (CareerFixture f in d.fixtures)
        {
            if (f.id == id)
                return f;
        }

        return null;
    }

    // Your matches this season, in order: those played, the league ones
    // to come, and any cup ties drawn
    public static List<CareerFixture> YourFixtures(CareerData d)
    {
        List<CareerFixture> list = new List<CareerFixture>();

        foreach (CareerFixture f in d.fixtures)
        {
            if (IsYou(d, f.home) || IsYou(d, f.away))
                list.Add(f);
        }

        list.Sort((x, y) => x.time != y.time ? x.time.CompareTo(y.time) : x.id.CompareTo(y.id));

        return list;
    }

    public static string ShortCompetition(int comp)
    {
        switch (comp)
        {
            case NationalCup: return "NAT CUP";
            case LeagueCup: return "LGE CUP";
            case PlayOffs: return "PLAY-OFF";
            default: return "LEAGUE";
        }
    }

    // "R2", "QF", "SF", "F", "SF1" (a play-off leg), "QF REP" (a replay)
    public static string RoundShort(CareerData d, CareerFixture f)
    {
        if (f.comp == League)
            return "";

        string name;

        if (f.comp == PlayOffs)
        {
            name = f.round == 1 ? "F" : f.replay ? "SF" : "SF" + f.leg;
        }
        else
        {
            CareerCup cup = CupFor(d, f.comp, f.tier);
            int left = cup != null ? cup.rounds - f.round : 9;

            name = left == 1 ? "F" : left == 2 ? "SF" : left == 3 ? "QF" : "R" + (f.round + 1);
        }

        return f.replay ? name + " REP" : name;
    }

    // Whether you play in this cup (the National Cup, and your league's)
    public static bool YoureIn(CareerData d, CareerCup cup)
    {
        return cup.comp == NationalCup || cup.tier == You(d).tier;
    }

    // How a cup's going: for yours, how far you've got ("THROUGH TO THE
    // SEMI-FINAL", "OUT IN ROUND 3"); for the others, the round or winner
    public static string CupStatus(CareerData d, CareerCup cup)
    {
        if (cup.winner != "")
            return IsYou(d, cup.winner) ? "WINNERS!" : "WON BY " + NameOf(d, cup.winner);

        if (!YoureIn(d, cup))
            return cup.round < 0 ? "STILL TO START" : "NOW IN THE " + CupRoundName(cup, cup.round);

        CareerTie last = null;

        foreach (CareerTie tie in d.ties)
        {
            if (tie.comp == cup.comp && (cup.comp == NationalCup || tie.tier == cup.tier) &&
                (IsYou(d, tie.a) || IsYou(d, tie.b)) && (last == null || tie.round > last.round))
            {
                last = tie;
            }
        }

        // Not drawn yet: you play in the next draw, or after the first
        // round if you've a bye through it
        if (last == null)
        {
            int start = cup.byes.Contains(d.code) ? 1 : cup.round + 1;

            return "YOU START IN " + CupRoundName(cup, Mathf.Clamp(start, 0, cup.rounds - 1));
        }

        string round = CupRoundName(cup, last.round);
        string the = round.StartsWith("ROUND") ? "" : "THE ";

        if (last.winner == "")
            return "IN " + the + round;

        if (IsYou(d, last.winner))
        {
            string next = CupRoundName(cup, last.round + 1);
            return "THROUGH TO " + (next.StartsWith("ROUND") ? "" : "THE ") + next;
        }

        return "OUT IN " + the + round;
    }

    // ---------------- Bits and pieces ----------------

    static System.Random Rng(CareerData d, int salt)
    {
        unchecked
        {
            int seed = d.seed * 31 + d.season * 7919 + salt * 104729;
            return new System.Random(seed & 0x7fffffff);
        }
    }

    static void Shuffle<T>(List<T> list, System.Random random)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public static Color FromHex(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex.Length < 6)
            return Color.white;

        int value = Convert.ToInt32(hex.Substring(hex.Length - 6), 16);

        return new Color((value >> 16 & 255) / 255f, (value >> 8 & 255) / 255f, (value & 255) / 255f, 1f);
    }

    public static string ToHex(Color colour)
    {
        Color32 c = colour;

        return c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2");
    }

    // "£1.5M", "£41K"
    public static string Money(long amount)
    {
        string sign = amount < 0 ? "-" : "";
        long a = Math.Abs(amount);

        if (a >= 1000000)
        {
            double m = a / 1000000.0;
            return sign + "£" + m.ToString(m >= 100 ? "0" : "0.#", CultureInfo.InvariantCulture) + "M";
        }

        if (a >= 1000)
            return sign + "£" + (a / 1000) + "K";

        return sign + "£" + a;
    }

    // "18,000"
    public static string Count(long n)
    {
        return n.ToString("N0", CultureInfo.InvariantCulture);
    }
}
