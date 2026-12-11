using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

// Career mode's screens (the rules are in Career.cs, the save in
// CareerStore): carrying on or starting a career, creating the club - its
// name, code, kits and badge - and building its ground, then the season:
// the next match to play or simulate, the tables, fixtures, cups, money
// and trophy cabinet, each result and the end of each season.
public partial class MenuManager
{
    private static readonly string[] PatternNames = { "PLAIN", "STRIPES", "HOOPS", "HALVES" };
    private static readonly string[] ShapeNames = { "SHIELD", "ROUND", "CREST", "DIAMOND", "OCTAGON" };
    private static readonly string[] EmblemNames = { "STAR", "STARS", "BALL", "CROWN", "TOWER", "ANCHOR", "BOLT", "SUN" };

    // The club being created, until its first ground is built
    private string draftName = "";
    private string draftCode = "";
    private bool draftCodeTyped;
    private CareerKit draftHome;
    private CareerKit draftAway;
    private int draftShape;
    private int draftEmblem;
    private int draftMinutes = 10;

    // The ground being planned, and whose (a new club's first, or the
    // career's between seasons)
    private CareerData groundCareer;
    private bool groundFirst;
    private int planMain;
    private int planOpposite;
    private int planLeft;
    private int planRight;
    private bool planCorners;
    private string shownPlan;
    private PixelText groundCapacity;
    private PixelText groundCost;
    private PixelText groundMoney;

    // Your next match, as the season screen shows it
    private CareerFixture hubFixture;

    // The league the table shows, and the page of fixtures
    private int tableTier = -1;
    private int fixturePage = -1;
    private Image tableMark;
    private PixelText tableKey;

    // This is a career match (and stays so at full time, once its result
    // is in)
    private bool playingCareer;

    // A career page's own texts and pictures, redrawn when its settings
    // change
    private Action onRefresh;
    private readonly List<PixelText> careerLines = new List<PixelText>();
    private RawImage previewKit;
    private RawImage previewAwayKit;
    private RawImage previewBadge;
    private PixelText previewNote;

    // Achievements being announced, top right
    private PixelText announceText;
    private float announceStart = -1f;

    void ClearCareerPage()
    {
        onRefresh = null;
        careerLines.Clear();
        previewKit = null;
        previewAwayKit = null;
        previewBadge = null;
        previewNote = null;
        groundCapacity = null;
        groundCost = null;
        groundMoney = null;
        tableMark = null;
        tableKey = null;
    }

    void BuildCareerPage(Page which)
    {
        // Every career page but the first two needs a career (or one being made)
        CareerData d = CareerStore.Data;

        bool needsCareer =
            which != Page.CareerStart && which != Page.ConfirmNew &&
            which != Page.NewClub && which != Page.HomeKit && which != Page.AwayKit &&
            which != Page.Ground;

        if (needsCareer && d == null)
        {
            BuildCareerStart();
            return;
        }

        switch (which)
        {
            case Page.CareerStart: BuildCareerStart(); break;
            case Page.ConfirmNew: BuildConfirmNew(); break;
            case Page.NewClub: BuildNewClub(); break;
            case Page.HomeKit: BuildKit(false); break;
            case Page.AwayKit: BuildKit(true); break;
            case Page.Ground: BuildGround(); break;
            case Page.Hub: BuildHub(); break;
            case Page.Table: BuildTable(); break;
            case Page.Fixtures: BuildFixtures(); break;
            case Page.Cups: BuildCups(); break;
            case Page.Finances: BuildFinances(); break;
            case Page.Cabinet: BuildCabinet(); break;
            case Page.Result: BuildResult(); break;
            case Page.SeasonEnd: BuildSeasonEnd(); break;
            case Page.CareerOver: BuildCareerOver(); break;
        }
    }

    void BackFromCareerPage()
    {
        switch (page)
        {
            case Page.CareerStart:
                RetroAudio.Back();
                selectOnOpen = "CAREER";
                ShowPage(Page.Title);
                break;

            case Page.ConfirmNew:
            case Page.NewClub:
                RetroAudio.Back();
                ShowPage(Page.CareerStart);
                break;

            case Page.HomeKit:
                RetroAudio.Back();
                ShowPage(Page.NewClub);
                break;

            case Page.AwayKit:
                RetroAudio.Back();
                ShowPage(Page.HomeKit);
                break;

            case Page.Ground:
                // A new club can go back to its kits; between seasons the
                // ground has to be settled (or the main menu chosen)
                if (groundFirst)
                {
                    RetroAudio.Back();
                    ShowPage(Page.AwayKit);
                }
                break;

            case Page.Table:
            case Page.Fixtures:
            case Page.Cups:
            case Page.Finances:
            case Page.Cabinet:
                RetroAudio.Back();
                BackToHub();
                break;

            case Page.Result:
                RetroAudio.Back();
                FinishResult();
                break;
        }
    }

    // ---------------- Finding your way in ----------------

    // From the title screen
    void OpenCareer()
    {
        CareerStore.Load();
        ShowPage(Page.CareerStart);
    }

    // After the scene reloads following a career match
    void OpenCareerPage(Page next)
    {
        if (next == Page.Result && CareerStore.LastReport == null)
            next = Page.Hub;

        ContinueCareer(next);
    }

    void ContinueCareer()
    {
        ContinueCareer(Page.Hub);
    }

    // Wherever the career's got to: a result still to see, the end of the
    // career, the summer's building, or the season
    void ContinueCareer(Page wanted)
    {
        CareerData d = CareerStore.Load();

        if (d == null)
        {
            ShowPage(Page.CareerStart);
            return;
        }

        if (CareerStore.LastReport != null)
        {
            ShowPage(Page.Result);
            return;
        }

        if (d.over)
        {
            ShowPage(Page.CareerOver);
            return;
        }

        if (d.summer)
        {
            OpenGround(d, false);
            return;
        }

        ShowPage(wanted);
    }

    void BackToHub()
    {
        string from;

        switch (page)
        {
            case Page.Table: from = "LEAGUE TABLE"; break;
            case Page.Fixtures: from = "FIXTURES"; break;
            case Page.Cups: from = "CUPS"; break;
            case Page.Finances: from = "FINANCES"; break;
            default: from = "TROPHY CABINET"; break;
        }

        CareerData d = CareerStore.Data;

        if (d != null && d.over)
        {
            selectOnOpen = "TROPHY CABINET";
            ShowPage(Page.CareerOver);
            return;
        }

        selectOnOpen = from;
        ShowPage(Page.Hub);
    }

    void OpenFromHub(Page next)
    {
        CareerData d = CareerStore.Data;

        tableTier = d != null ? Career.You(d).tier : 0;
        fixturePage = -1;

        ShowPage(next);
    }

    void BuildCareerStart()
    {
        dimmer.color = RetroStyle.WithAlpha(RetroStyle.Navy, 0.45f);

        NewPanel(new Vector2(0f, -20f), new Vector2(1280f, 760f), 0.9f);
        PageTitle("CAREER", 280f, 10);

        CareerData d = CareerStore.Load();
        float y = -60f;

        if (d != null)
        {
            Club club = Career.YourClub(d);

            RawImage badge = NewPixelImage("Badge", pageRoot, new Vector2(-440f, 110f));
            ShowPixelArt(badge, ClubBadge.Render(club), BadgeScale);

            TextFit(d.name, -340f, 165f, Clubs.Readable(club.home.shirt), 6, 900f, 0f);
            TextFit(CareerSummary(d), -340f, 105f, RetroStyle.Cyan, 4, 900f, 0f);
            TextAt(TrophyCount(d), -340f, 55f, RetroStyle.Yellow, 3, 0f);

            if (!d.over)
            {
                AddButton("CONTINUE", y, 700f, ContinueCareer, "CARRY ON WHERE YOU LEFT OFF", RetroStyle.Yellow);
                y -= 60f;
            }

            AddButton("NEW CAREER", y, 700f,
                d.over ? (Action)BeginNewClub : () => ShowPage(Page.ConfirmNew),
                "START AGAIN WITH A NEW CLUB");
            y -= 60f;
        }
        else
        {
            PixelText intro = NewText("Intro", pageRoot, new Vector2(0f, 120f), Middle);
            intro.Set(
                "CREATE YOUR OWN CLUB AND START IN " + Career.LeagueName(Career.Tiers - 1) + ".\n" +
                "BUILD UP YOUR GROUND, WIN PROMOTION AND CUPS,\n" +
                "AND TAKE ON THE BIGGEST CLUBS IN THE LAND.",
                RetroStyle.White, RetroStyle.Darker(RetroStyle.White), 4, 1, RetroStyle.Shadow, false, 0.5f);

            AddButton("NEW CAREER", y, 700f, BeginNewClub, "CREATE YOUR CLUB", RetroStyle.Yellow);
            y -= 60f;
        }

        AddButton("BACK", y, 700f, () =>
        {
            selectOnOpen = "CAREER";
            ShowPage(Page.Title);
        }, "BACK TO THE TITLE SCREEN");

        helpText = NewText("Help", pageRoot, new Vector2(0f, -310f), Middle);
        Hint("UP/DOWN CHOOSE   ENTER SELECT   ESC BACK", -470f);
    }

    static string CareerSummary(CareerData d)
    {
        if (d.over)
            return "CAREER OVER AFTER " + d.history.Count + (d.history.Count == 1 ? " SEASON" : " SEASONS");

        int tier = Career.You(d).tier;
        string line = "SEASON " + d.season + ", " + Career.LeagueName(tier);

        if (d.summer)
            line = "BEFORE SEASON " + d.season + ", " + Career.LeagueName(tier);
        else if (Career.Table(d, tier).Exists(row => row.played > 0))
            line += ", " + Career.Ordinal(Career.Position(d, d.code, tier));

        return line + "   " + Career.Money(d.money);
    }

    static int TrophiesWon(CareerData d)
    {
        int count = 0;

        foreach (CareerTrophy trophy in d.trophies)
        {
            if (!trophy.name.StartsWith("PROMOTED"))
                count++;
        }

        return count;
    }

    static string TrophyCount(CareerData d)
    {
        int count = TrophiesWon(d);

        return count == 0 ? "NO TROPHIES YET" : count + (count == 1 ? " TROPHY" : " TROPHIES");
    }

    void BuildConfirmNew()
    {
        dimmer.color = RetroStyle.WithAlpha(RetroStyle.Navy, 0.45f);

        NewPanel(Vector2.zero, new Vector2(1280f, 560f), 0.92f);
        PageTitle("START AGAIN?", 170f, 9);

        CareerData d = CareerStore.Data;

        TextFit("YOUR CAREER WITH " + (d != null ? d.name : "YOUR CLUB") + " WILL BE LOST",
            0f, 70f, RetroStyle.White, 4, 1160f);

        Row keep = AddButton("NO, KEEP IT", -50f, 700f, () => ShowPage(Page.CareerStart));
        AddButton("YES, START AGAIN", -110f, 700f, BeginNewClub, null, RetroStyle.RedTeam);

        Hint("UP/DOWN CHOOSE   ENTER SELECT   ESC BACK", -470f);

        selected = rows.IndexOf(keep);
    }

    // ---------------- Creating the club ----------------

    void BeginNewClub()
    {
        draftName = "";
        draftCode = "";
        draftCodeTyped = false;

        // Red and white at home, white and black away, until chosen
        draftHome = new CareerKit
        {
            shirt = Career.ColourHexes[2],
            second = Career.ColourHexes[0],
            shorts = Career.ColourHexes[0],
            socks = Career.ColourHexes[2]
        };

        draftAway = new CareerKit
        {
            shirt = Career.ColourHexes[0],
            second = Career.ColourHexes[2],
            shorts = Career.ColourHexes[1],
            socks = Career.ColourHexes[0]
        };

        draftShape = 0;
        draftEmblem = 0;
        draftMinutes = MatchSettings.MatchMinutes;

        ShowPage(Page.NewClub);
    }

    void BuildNewClub()
    {
        dimmer.color = RetroStyle.WithAlpha(RetroStyle.Navy, 0.45f);

        NewPanel(new Vector2(0f, -10f), new Vector2(1300f, 800f), 0.9f);
        PageTitle("NEW CLUB", 330f, 9);

        Row name = AddTextEntry("CLUB NAME", 0f, 222f, SettingWidth,
            () => draftName,
            text =>
            {
                draftName = text;

                // The code follows the name until it's typed in itself
                if (!draftCodeTyped)
                    draftCode = Career.SuggestCode(text);
            },
            20, false, () => "TYPE YOUR CLUB'S NAME");

        AddTextEntry("CODE", 0f, 164f, SettingWidth,
            () => draftCode,
            text =>
            {
                draftCode = text;
                draftCodeTyped = true;
            },
            3, true, CodeHelp);

        AddSettingAt("MATCH LENGTH", 0f, 106f, SettingWidth,
            () => draftMinutes + " MINS",
            change => draftMinutes = Step(MatchSettings.MatchLengths, draftMinutes, change),
            () => "REAL MINUTES FOR EACH MATCH YOU PLAY");

        Row next = AddButton("CONTINUE", 22f, SettingWidth, () => ShowPage(Page.HomeKit),
            "ON TO YOUR HOME KIT", RetroStyle.Yellow);
        next.available = DraftReady;

        AddButton("BACK", -36f, SettingWidth, () => ShowPage(Page.CareerStart), "BACK TO CAREER");

        TextAt("YOU START IN " + Career.LeagueName(Career.Tiers - 1) + " WITH " +
            Career.Money(Career.StartingMoney) + " TO BUILD A GROUND",
            0f, -150f, RetroStyle.White, 3);

        helpText = NewText("Help", pageRoot, new Vector2(0f, -300f), Middle);
        Hint("TYPE THE NAME   UP/DOWN CHOOSE   ENTER NEXT   ESC BACK", -470f);

        selected = rows.IndexOf(name);
    }

    bool DraftReady()
    {
        return draftName.Trim().Length > 0 && Career.CodeFree(draftCode);
    }

    string CodeHelp()
    {
        if (draftCode.Length == 3 && !Career.CodeFree(draftCode))
            return "ANOTHER CLUB HAS THAT CODE: TRY ANOTHER";

        return "THREE LETTERS FOR THE SCOREBOARD";
    }

    Club DraftClub()
    {
        string name = draftName.Trim().Length > 0 ? draftName.Trim() : "NEW CLUB";
        string code = draftCode.Length == 3 ? draftCode : "NEW";

        return new Club(name, code, 1, draftHome.ToKit(), draftAway.ToKit(),
            new Badge((BadgeShape)draftShape, (BadgeEmblem)draftEmblem));
    }

    // One kit's colours and pattern, and on the home kit's page the badge
    // (drawn in the home colours). The kit and badge show on the right.
    void BuildKit(bool away)
    {
        dimmer.color = RetroStyle.WithAlpha(RetroStyle.Navy, 0.45f);

        NewPanel(new Vector2(0f, -10f), new Vector2(1580f, 880f), 0.9f);
        PageTitle(away ? "AWAY KIT" : "HOME KIT", 365f, 9);

        CareerKit kit = away ? draftAway : draftHome;

        const float x = -270f;
        const float width = 900f;
        const float step = 50f;
        float y = 275f;

        KitColourRow("SHIRT", x, y, width, () => kit.shirt, v => kit.shirt = v, "THE SHIRT'S MAIN COLOUR");
        y -= step;

        Row sleeves = AddSettingAt("SLEEVES", x, y, width,
            () => string.IsNullOrEmpty(kit.sleeves) ? "SAME" : Career.ColourNames[Career.ColourIndex(kit.sleeves)],
            change =>
            {
                // "Same as the shirt" comes before the colours
                int index = string.IsNullOrEmpty(kit.sleeves) ? -1 : Career.ColourIndex(kit.sleeves);
                index = Wrap(index + 1 + change, Career.ColourHexes.Length + 1) - 1;
                kit.sleeves = index < 0 ? "" : Career.ColourHexes[index];
            },
            () => "THE SAME AS THE SHIRT, OR ANOTHER COLOUR");
        sleeves.valueColourNow = () => Clubs.Readable(Career.FromHex(string.IsNullOrEmpty(kit.sleeves) ? kit.shirt : kit.sleeves));
        y -= step;

        AddSettingAt("PATTERN", x, y, width,
            () => PatternNames[Mathf.Clamp(kit.pattern, 0, PatternNames.Length - 1)],
            change => kit.pattern = Wrap(kit.pattern + change, PatternNames.Length),
            () => "PLAIN, STRIPES, HOOPS OR HALVES");
        y -= step;

        Row second = KitColourRow("2ND COLOUR", x, y, width, () => kit.second, v => kit.second = v, "THE PATTERN'S COLOUR");
        second.available = () => kit.pattern != 0;
        y -= step;

        KitColourRow("SHORTS", x, y, width, () => kit.shorts, v => kit.shorts = v, "THE SHORTS' COLOUR");
        y -= step;

        KitColourRow("SOCKS", x, y, width, () => kit.socks, v => kit.socks = v, "THE SOCKS' COLOUR");
        y -= step;

        if (!away)
        {
            AddSettingAt("BADGE", x, y, width,
                () => ShapeNames[draftShape],
                change => draftShape = Wrap(draftShape + change, ShapeNames.Length),
                () => "YOUR BADGE'S SHAPE, IN YOUR HOME COLOURS");
            y -= step;

            AddSettingAt("EMBLEM", x, y, width,
                () => EmblemNames[draftEmblem],
                change => draftEmblem = Wrap(draftEmblem + change, EmblemNames.Length),
                () => "WHAT'S ON YOUR BADGE");
            y -= step;
        }

        y -= 16f;

        AddButtonAt("CONTINUE", x, y, width,
            away ? (Action)FoundClub : () => ShowPage(Page.AwayKit),
            away ? "FOUND THE CLUB AND BUILD ITS GROUND" : "ON TO YOUR AWAY KIT",
            RetroStyle.Yellow);
        y -= step;

        AddButtonAt("BACK", x, y, width, () => ShowPage(away ? Page.HomeKit : Page.NewClub));

        // The kit (and the home one beside the away one), and the badge
        const float px = 500f;

        if (away)
        {
            previewKit = NewPixelImage("Home Kit", pageRoot, new Vector2(px - 130f, 140f));
            previewAwayKit = NewPixelImage("Away Kit", pageRoot, new Vector2(px + 130f, 140f));
            TextAt("HOME", px - 130f, 30f, RetroStyle.Grey, 3);
            TextAt("AWAY", px + 130f, 30f, RetroStyle.White, 3);
            previewNote = NewText("Note", pageRoot, new Vector2(px, -40f), Middle);
        }
        else
        {
            previewKit = NewPixelImage("Kit", pageRoot, new Vector2(px, 170f));
            previewBadge = NewPixelImage("Badge", pageRoot, new Vector2(px, -110f));
        }

        helpText = NewText("Help", pageRoot, new Vector2(0f, -330f), Middle);
        Hint("UP/DOWN CHOOSE   LEFT/RIGHT CHANGE   ENTER SELECT   ESC BACK", -480f);

        onRefresh = () => RefreshKitPreview(away);
    }

    Row KitColourRow(string label, float x, float y, float width, Func<string> get, Action<string> set, string help)
    {
        Row row = AddSettingAt(label, x, y, width,
            () => Career.ColourNames[Career.ColourIndex(get())],
            change => set(Career.ColourHexes[Wrap(Career.ColourIndex(get()) + change, Career.ColourHexes.Length)]),
            () => help);

        row.valueColourNow = () => Clubs.Readable(Career.FromHex(get()));

        return row;
    }

    void RefreshKitPreview(bool away)
    {
        if (away)
        {
            Kit home = draftHome.ToKit();
            Kit awayKit = draftAway.ToKit();

            ShowPixelArt(previewKit, RetroStyle.KitIcon(home), 9f);
            ShowPixelArt(previewAwayKit, RetroStyle.KitIcon(awayKit), 9f);

            // The away kit is worn when the home kit would clash, so it
            // should look different
            if (previewNote != null)
            {
                bool alike = Clubs.Clash(home, awayKit);

                previewNote.Set(
                    alike ? "TOO LIKE YOUR HOME KIT" : "WORN WHEN THE HOME KIT CLASHES",
                    alike ? RetroStyle.RedTeam : RetroStyle.Cyan,
                    RetroStyle.Darker(alike ? RetroStyle.RedTeam : RetroStyle.Cyan),
                    3, 1, RetroStyle.Shadow, false, 0.5f);
            }

            return;
        }

        ShowPixelArt(previewKit, RetroStyle.KitIcon(draftHome.ToKit()), 12f);
        ShowPixelArt(previewBadge, ClubBadge.Render(DraftClub()), BadgeScale);
    }

    // The club's founded: its first ground next (the career's saved once
    // that's built)
    void FoundClub()
    {
        int seed = Environment.TickCount ^ UnityEngine.Random.Range(1, int.MaxValue);

        CareerData d = Career.New(draftName, draftCode, draftHome, draftAway,
            draftShape, draftEmblem, draftMinutes, seed);

        d.formation = (int)MatchSettings.Formation;

        RetroAudio.Jingle();
        OpenGround(d, true);
    }

    // ---------------- The ground ----------------

    void OpenGround(CareerData d, bool first)
    {
        groundCareer = d;
        groundFirst = first;

        planMain = d.main;
        planOpposite = d.opposite;
        planLeft = d.left;
        planRight = d.right;
        planCorners = d.corners;
        shownPlan = null;

        ShowPage(Page.Ground);
    }

    // A stand for each side and the corners, with the stadium built live
    // round the pitch as it's planned. Stands only go up; nothing's paid
    // until it's built.
    void BuildGround()
    {
        CareerData d = groundCareer ?? CareerStore.Data;

        if (d == null)
        {
            BuildCareerStart();
            return;
        }

        groundCareer = d;

        // Light, so the stadium shows round the panel
        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.1f);

        const float x = -470f;
        NewPanel(new Vector2(x, -15f), new Vector2(940f, 960f), 0.88f);

        PixelText title = NewText("Title", pageRoot, new Vector2(x, 410f), Middle);
        title.Set(groundFirst ? "YOUR GROUND" : "THE SUMMER", RetroStyle.Yellow, RetroStyle.Orange,
            8, 1, RetroStyle.Shadow, true, 0.5f, RetroStyle.Ink);

        int tier = Career.You(d).tier;
        bool canBuild = d.money >= 0;

        if (canBuild)
        {
            TextFit(
                (groundFirst ? "YOUR FIRST GROUND" : "BEFORE SEASON " + d.season) + ": TICKETS " +
                Career.Money(Career.TicketPrice(tier)) + " A FAN IN " + Career.LeagueName(tier),
                x, 348f, RetroStyle.Cyan, 3, 880f);
        }
        else
        {
            TextFit("IN DEBT: NOTHING CAN BE BUILT THIS SUMMER", x, 348f, RetroStyle.RedTeam, 3, 880f);
        }

        const float width = 860f;
        const float step = 50f;
        float y = 285f;

        StandRow("MAIN STAND", x, y, width, () => planMain, v => planMain = v, d.main, canBuild);
        y -= step;

        StandRow("OPPOSITE STAND", x, y, width, () => planOpposite, v => planOpposite = v, d.opposite, canBuild);
        y -= step;

        StandRow("LEFT END", x, y, width, () => planLeft, v => planLeft = v, d.left, canBuild);
        y -= step;

        StandRow("RIGHT END", x, y, width, () => planRight, v => planRight = v, d.right, canBuild);
        y -= step;

        AddSettingAt("CORNERS", x, y, width,
            () => planCorners ? "FILLED" : "OPEN",
            change => planCorners = d.corners || !planCorners,
            () => d.corners
                ? "ALL FOUR CORNERS ARE FILLED IN"
                : "FILL IN ALL FOUR: " + Career.Count(Career.CornerFans) + " FANS EACH FOR " +
                  Career.Money(Career.CornerCost),
            () => canBuild && !d.corners);
        y -= step + 12f;

        Row go = AddButtonAt("START SEASON", x, y, width, FinishGround, null, RetroStyle.Yellow);
        go.labelNow = () => PlanChanged() ? "BUILD AND START SEASON" : "START SEASON";
        go.helpNow = GroundHelp;
        go.available = CanFinishGround;
        y -= step;

        if (groundFirst)
            AddButtonAt("BACK", x, y, width, () => ShowPage(Page.AwayKit), "BACK TO YOUR AWAY KIT");
        else
            AddButtonAt("MAIN MENU", x, y, width, () => Reload(false), "BUILD LATER: YOUR CAREER IS SAVED");

        groundCapacity = TextAt("", x, -95f, RetroStyle.White, 4);
        groundCost = TextAt("", x, -137f, RetroStyle.White, 4);
        groundMoney = TextAt("", x, -179f, RetroStyle.White, 4);

        // What each kind of stand holds and costs
        TextAt("EACH STAND", x, -232f, RetroStyle.Yellow, 3);

        float line = -264f;

        for (int type = 1; type <= (int)StandType.ThreeTier; type++)
        {
            TextAt(string.Format(CultureInfo.InvariantCulture, "{0,-16}{1,7} FANS{2,7}",
                Career.StandName(type), Career.Count(Career.StandCapacity((StandType)type)),
                Career.Money(Career.StandCost((StandType)type))),
                x, line, RetroStyle.White, 3);

            line -= 26f;
        }

        helpText = NewText("Help", pageRoot, new Vector2(x, -462f), Middle);
        Hint("LEFT/RIGHT CHANGE   ENTER SELECT", -515f);

        onRefresh = RefreshGround;
    }

    Row StandRow(string label, float x, float y, float width, Func<int> get, Action<int> set, int built, bool canBuild)
    {
        return AddSettingAt(label, x, y, width,
            () => Career.StandName(get()),
            change => set(NextStand(get(), built, change)),
            () => StandHelp(get(), built),
            () => canBuild && built < (int)StandType.ThreeTier);
    }

    // The next kind of stand up (or down, but never below what's built),
    // going round
    static int NextStand(int plan, int built, int change)
    {
        int count = (int)StandType.ThreeTier - built + 1;

        return built + Wrap(plan - built + change, count);
    }

    static string StandHelp(int plan, int built)
    {
        StandType type = (StandType)plan;
        string fans = Career.Count(Career.StandCapacity(type)) + " FANS";

        if (plan == built)
            return plan == 0 ? "NOTHING BUILT HERE YET" : "BUILT: " + fans;

        long cost = Career.StandCost(type) - Career.StandCost((StandType)built);

        return Career.StandName(plan) + ": " + fans + " FOR " + Career.Money(cost);
    }

    bool PlanChanged()
    {
        CareerData d = groundCareer;

        return d != null &&
            (planMain != d.main || planOpposite != d.opposite || planLeft != d.left ||
             planRight != d.right || planCorners != d.corners);
    }

    long PlanCost()
    {
        return Career.BuildCost(groundCareer, planMain, planOpposite, planLeft, planRight, planCorners);
    }

    int PlanCapacity()
    {
        return Career.Capacity(planMain, planOpposite, planLeft, planRight, planCorners);
    }

    bool CanFinishGround()
    {
        CareerData d = groundCareer;

        if (d == null)
            return false;

        if (groundFirst && PlanCapacity() == 0)
            return false;

        return !PlanChanged() || (d.money >= 0 && PlanCost() <= d.money);
    }

    string GroundHelp()
    {
        CareerData d = groundCareer;

        if (d == null)
            return "";

        if (groundFirst && PlanCapacity() == 0)
            return "BUILD AT LEAST ONE STAND";

        if (!PlanChanged())
            return "KEEP THE GROUND AS IT IS";

        long cost = PlanCost();

        return cost > d.money
            ? "THAT COSTS " + Career.Money(cost) + ": MORE THAN YOU'VE GOT"
            : "COSTS " + Career.Money(cost) + ", LEAVING " + Career.Money(d.money - cost);
    }

    void RefreshGround()
    {
        CareerData d = groundCareer;

        if (d == null || groundCapacity == null)
            return;

        int capacity = PlanCapacity();
        int now = Career.Capacity(d);
        long cost = PlanCost();

        SetText(groundCapacity,
            "CAPACITY " + Career.Count(capacity) + (capacity != now ? "   (NOW " + Career.Count(now) + ")" : ""),
            RetroStyle.White, 4);

        SetText(groundCost, cost > 0 ? "COST " + Career.Money(cost) : "NOTHING TO PAY", RetroStyle.White, 4);

        long after = d.money - cost;

        SetText(groundMoney,
            "MONEY " + Career.Money(d.money) + (cost > 0 ? "   AFTER " + Career.Money(after) : ""),
            after < 0 ? RetroStyle.RedTeam : RetroStyle.Green, 4);

        // The stadium itself, rebuilt when the plan changes
        string plan = planMain + "," + planOpposite + "," + planLeft + "," + planRight + "," + planCorners;

        if (plan != shownPlan && StadiumBuilder.Instance != null)
        {
            shownPlan = plan;

            Ground ground = new Ground(
                (StandType)planMain, (StandType)planOpposite,
                (StandType)planLeft, (StandType)planRight, planCorners);

            StadiumBuilder.Venue = null;
            StadiumBuilder.Instance.Show(Career.YourClub(d), null, ground);
        }
    }

    // Builds what's planned (if anything), then the season starts; a new
    // club's career is saved for the first time here
    void FinishGround()
    {
        CareerData d = groundCareer;

        if (d == null || !CanFinishGround())
        {
            RetroAudio.Back();
            return;
        }

        if (PlanChanged() && !Career.Build(d, planMain, planOpposite, planLeft, planRight, planCorners))
        {
            RetroAudio.Back();
            return;
        }

        if (groundFirst)
        {
            CareerStore.Begin(d);
            groundFirst = false;
        }

        Career.StartSeason(d);
        CareerStore.Save();

        groundCareer = null;

        RetroAudio.Jingle();
        ShowPage(Page.Hub);
    }

    // ---------------- The season ----------------

    // Your next match - to play or simulate - and the rest of the career
    // menu on the left; your league's table round your place on the right.
    // Behind it all, the next match's ground with both teams lined up.
    void BuildHub()
    {
        CareerData d = CareerStore.Data;
        CareerClub you = Career.You(d);

        hubFixture = Career.NextFixture(d);

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.3f);

        if (hubFixture != null)
            ApplyCareerClubs(d, hubFixture);
        else
            ShowOwnGround(d);

        SetFormation((TacticsManager.FormationType)d.formation, true);

        // The club and how it's doing
        PixelText title = NewText("Title", pageRoot, new Vector2(0f, 470f), Middle);
        title.Set(d.name, RetroStyle.Yellow, RetroStyle.Orange, FitSize(d.name, 9, 1500f), 1,
            RetroStyle.Shadow, true, 0.5f, RetroStyle.Ink);

        TextFit(CareerSummary(d), 0f, 405f, RetroStyle.Cyan, 4, 1600f);

        // Left: the next match and the menu
        const float lx = -470f;
        NewPanel(new Vector2(lx, -55f), new Vector2(900f, 840f), 0.88f);

        if (hubFixture != null)
        {
            CareerFixture f = hubFixture;
            string round = Career.RoundName(d, f);
            string comp = Career.CompetitionName(f.comp, f.tier) + (round.Length > 0 ? ": " + round : "");

            TextFit("NEXT: " + comp, lx, 325f, RetroStyle.Yellow, 4, 840f);

            Club home = Career.ClubFor(d, f.home);
            Club away = Career.ClubFor(d, f.away);
            MatchUp(lx, 265f, 840f, home, away);

            bool youHome = Career.IsYou(d, f.home);

            string venue =
                f.neutral ? "AT THE " + Career.NationalStadiumName :
                youHome ? "AT HOME, " + Career.Count(Career.Capacity(d)) + " FANS" :
                "AWAY FROM HOME";

            TextAt(venue, lx, 207f, RetroStyle.Cyan, 3);

            float theirs = Career.RatingOf(d, youHome ? f.away : f.home);

            TextAt("OPPONENT", lx - 20f, 165f, RetroStyle.White, 3, 1f);
            RawImage stars = NewPixelImage("Their Stars", pageRoot, new Vector2(lx + 80f, 165f));
            ShowPixelArt(stars, RetroStyle.StarsIcon(Career.Stars(theirs)), StarsScale);
        }
        else
        {
            TextAt("THE SEASON'S OVER", lx, 300f, RetroStyle.Yellow, 6);
            TextAt("SEE HOW IT ENDED", lx, 220f, RetroStyle.Cyan, 4);
        }

        const float width = 820f;
        const float step = 46f;
        float y = 100f;
        int firstRow = rows.Count;

        if (hubFixture != null)
        {
            AddButtonAt("PLAY MATCH", lx, y, width, PlayCareerMatch, "KICK OFF!", RetroStyle.Yellow);
            y -= step;

            AddButtonAt("SIMULATE MATCH", lx, y, width, SimulateCareerMatch, "LEAVE IT TO THE RATINGS");
            y -= step;
        }
        else
        {
            AddButtonAt("END OF SEASON", lx, y, width, EndCareerSeason, "THE FINAL TABLE AND YOUR REWARDS", RetroStyle.Yellow);
            y -= step;
        }

        int formations = Enum.GetValues(typeof(TacticsManager.FormationType)).Length;

        AddSettingAt("FORMATION", lx, y, width,
            () => FormationName((TacticsManager.FormationType)d.formation),
            change =>
            {
                d.formation = Wrap(d.formation + change, formations);
                SetFormation((TacticsManager.FormationType)d.formation, true);
                CareerStore.Save();
            },
            () => hubFixture != null ? FormationHelp(840f) : "HOW YOUR TEAM LINES UP");
        y -= step;

        AddSettingAt("MATCH LENGTH", lx, y, width,
            () => d.matchMinutes + " MINS",
            change =>
            {
                d.matchMinutes = Step(MatchSettings.MatchLengths, d.matchMinutes, change);
                CareerStore.Save();
            },
            () => "REAL MINUTES FOR EACH MATCH");
        y -= step;

        AddButtonAt("LEAGUE TABLE", lx, y, width, () => OpenFromHub(Page.Table), "EVERY LEAGUE'S TABLE");
        y -= step;

        AddButtonAt("FIXTURES", lx, y, width, () => OpenFromHub(Page.Fixtures), "YOUR MATCHES AND RESULTS");
        y -= step;

        AddButtonAt("CUPS", lx, y, width, () => OpenFromHub(Page.Cups), "HOW YOUR CUP RUNS ARE GOING");
        y -= step;

        AddButtonAt("FINANCES", lx, y, width, () => OpenFromHub(Page.Finances), "MONEY, AND YOUR GROUND");
        y -= step;

        AddButtonAt("TROPHY CABINET", lx, y, width, () => OpenFromHub(Page.Cabinet), "TROPHIES AND ACHIEVEMENTS");
        y -= step;

        AddButtonAt("MAIN MENU", lx, y, width, () => Reload(false), "YOUR CAREER IS SAVED");

        for (int i = firstRow; i < rows.Count; i++)
        {
            rows[i].labelSize = 4;
            rows[i].valueSize = 4;
        }

        helpText = NewText("Help", pageRoot, new Vector2(lx, -430f), Middle);

        // Right: the table round your place
        const float rx = 480f;
        NewPanel(new Vector2(rx, -55f), new Vector2(820f, 840f), 0.88f);

        TextAt(Career.LeagueName(you.tier), rx, 325f, RetroStyle.Yellow, 4);
        TextAt(TableLine("", "CLUB", "P", "GD", "PTS", 20), rx - 333f, 280f, RetroStyle.Grey, 3, 0f);

        List<Career.TableRow> table = Career.Table(d, you.tier);
        int mine = Mathf.Max(0, table.FindIndex(row => row.code == d.code));
        const int shown = 15;
        int first = Mathf.Clamp(mine - shown / 2, 0, Mathf.Max(0, table.Count - shown));

        for (int i = first; i < table.Count && i < first + shown; i++)
        {
            Career.TableRow row = table[i];

            TextAt(TableLine((i + 1).ToString(CultureInfo.InvariantCulture),
                    Trim(Career.NameOf(d, row.code), 20),
                    row.played.ToString(CultureInfo.InvariantCulture),
                    Signed(row.Difference),
                    row.Points + (row.deduction > 0 ? "*" : ""), 20),
                rx - 333f, 240f - (i - first) * 33f,
                RowColour(d, row.code, you.tier, i + 1, table.Count), 3, 0f);
        }

        // The last five league results
        TextAt("FORM", rx - 333f, -290f, RetroStyle.White, 3, 0f);

        List<string> form = Form(d, 5);

        for (int i = 0; i < form.Count; i++)
        {
            Color colour = form[i] == "W" ? RetroStyle.Green : form[i] == "D" ? RetroStyle.Yellow : RetroStyle.RedTeam;
            TextAt(form[i], rx - 220f + i * 40f, -290f, colour, 3, 0f);
        }

        TextAt("YOUR STARS", rx - 333f, -340f, RetroStyle.White, 3, 0f);
        RawImage yours = NewPixelImage("Your Stars", pageRoot, new Vector2(rx - 60f, -340f));
        ShowPixelArt(yours, RetroStyle.StarsIcon(Career.Stars(you.rating)), StarsScale);

        Hint("UP/DOWN CHOOSE   LEFT/RIGHT CHANGE   ENTER SELECT", -515f);
    }

    // Your last few league results, oldest first: W, D or L
    static List<string> Form(CareerData d, int count)
    {
        List<string> form = new List<string>();

        foreach (CareerFixture f in Career.YourFixtures(d))
        {
            if (f.comp != Career.League || !f.played)
                continue;

            bool home = Career.IsYou(d, f.home);
            int ours = home ? f.homeGoals : f.awayGoals;
            int theirs = home ? f.awayGoals : f.homeGoals;

            form.Add(ours > theirs ? "W" : ours == theirs ? "D" : "L");
        }

        if (form.Count > count)
            form.RemoveRange(0, form.Count - count);

        return form;
    }

    void PlayCareerMatch()
    {
        CareerData d = CareerStore.Data;
        CareerFixture f = hubFixture;

        if (d == null || f == null)
            return;

        Career.MarkInProgress(d, f);
        CareerStore.Match = f;
        CareerStore.Save();

        playingCareer = true;
        StartMatch();
    }

    void SimulateCareerMatch()
    {
        CareerData d = CareerStore.Data;

        if (d == null || hubFixture == null)
            return;

        CareerStore.LastReport = Career.Simulate(d, hubFixture);
        CareerStore.Save();

        ShowPage(Page.Result);
    }

    void EndCareerSeason()
    {
        CareerData d = CareerStore.Data;

        if (d == null)
            return;

        CareerStore.LastSeason = Career.EndSeason(d);
        CareerStore.Save();

        RetroAudio.Jingle();
        ShowPage(Page.SeasonEnd);
    }

    // A career match's clubs take the pitch: each in the kit it'd wear, at
    // the home club's ground (or the national stadium), you on your usual
    // side and the computer on the other, playing as well as its rating says
    void ApplyCareerClubs(CareerData d, CareerFixture f)
    {
        Club home = Career.ClubFor(d, f.home);
        Club away = Career.ClubFor(d, f.away);

        if (home == null || away == null)
            return;

        bool youHome = Career.IsYou(d, f.home);
        TeamTagging.Team yours = MatchSettings.HumanTeam;

        Clubs.SetMatch(home, away, youHome ? yours : TurnManager.Other(yours));
        StadiumBuilder.Venue = f.neutral ? Career.NationalStadium : null;

        if (PlayerFigures.Instance != null)
            PlayerFigures.Instance.ApplyKits();

        if (StadiumBuilder.Instance != null)
            StadiumBuilder.Instance.Refresh();

        if (UIManager.Instance != null)
            UIManager.Instance.RefreshScoreboard();

        MatchManager match = MatchManager.Instance;

        string opponent = youHome ? f.away : f.home;

        if (match != null)
        {
            float theirs = Career.RatingOf(d, opponent);

            match.computerSkill = Clubs.OutfieldSkill(theirs);
            match.computerKeeperSkill = Clubs.KeeperSkill(theirs);
        }

        // The opponent picks its own formation, by its habit, its rating
        // against yours, and where the match is
        if (TacticsManager.Instance != null)
        {
            int venue = f.neutral ? 0 : youHome ? -1 : 1;

            TacticsManager.Instance.SetComputer(
                true,
                TurnManager.Other(yours),
                ComputerTactics.Lean(
                    opponent,
                    Career.RatingOf(d, opponent),
                    Career.RatingOf(d, d.code),
                    venue));
        }
    }

    void ShowOwnGround(CareerData d)
    {
        StadiumBuilder.Venue = null;

        if (StadiumBuilder.Instance != null)
            StadiumBuilder.Instance.Show(Career.YourClub(d), null);
    }

    // ---------------- During and after a career match ----------------

    // The score as it stands, home club first
    void GoalsAsPlayed(out int home, out int away)
    {
        MatchManager match = MatchManager.Instance;

        home = GoalsFor(match, Clubs.HomeSide);
        away = GoalsFor(match, TurnManager.Other(Clubs.HomeSide));
    }

    // Full time in a career match: the result counts
    void RecordCareerResult()
    {
        CareerData d = CareerStore.Data;
        CareerFixture f = CareerStore.Match;

        if (!playingCareer || d == null || f == null)
            return;

        GoalsAsPlayed(out int home, out int away);
        RememberFormation();

        CareerStore.LastReport = Career.Play(d, f, home, away);
        CareerStore.Match = null;
        CareerStore.Save();
    }

    // The score so far, kept in case the game closes part-way
    void SnapshotCareerMatch()
    {
        MatchManager match = MatchManager.Instance;

        if (!playingCareer || CareerStore.Match == null || match == null)
            return;

        GoalsAsPlayed(out int home, out int away);
        CareerStore.SnapshotMatch(home, away, 1f - match.PlayedFraction);
    }

    // Leaving part-way: the score so far stands and the rest is simulated
    void LeaveCareerMatch()
    {
        CareerData d = CareerStore.Data;
        CareerFixture f = CareerStore.Match;
        MatchManager match = MatchManager.Instance;

        if (d != null && f != null && match != null)
        {
            GoalsAsPlayed(out int home, out int away);
            RememberFormation();

            CareerStore.LastReport = Career.SimulateRest(d, f, home, away, 1f - match.PlayedFraction);
            CareerStore.Match = null;
            CareerStore.Save();
        }

        ReloadInto(Page.Result);
    }

    // Your result, the money it made, your rating, any news, and the rest
    // of the round's results
    void BuildResult()
    {
        CareerData d = CareerStore.Data;
        Career.RoundReport r = CareerStore.LastReport;

        if (r == null || r.yours == null)
        {
            BuildHub();
            return;
        }

        CareerFixture f = r.yours;

        // The ground it was played at, behind
        ApplyCareerClubs(d, f);

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.45f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1580f, 920f), 0.9f);

        string round = Career.RoundName(d, f);
        string comp = Career.CompetitionName(f.comp, f.tier);
        TextFit(round.Length > 0 ? comp + ": " + round : comp, 0f, 395f, RetroStyle.Cyan, 4, 1480f);

        Club home = Career.ClubFor(d, f.home);
        Club away = Career.ClubFor(d, f.away);

        ScoreLine(325f, 8, 1480f,
            home, Clubs.Readable(home.home.shirt), f.homeGoals,
            away, Clubs.Readable(away.home.shirt), f.awayGoals);

        bool youHome = Career.IsYou(d, f.home);
        int ours = youHome ? f.homeGoals : f.awayGoals;
        int theirs = youHome ? f.awayGoals : f.homeGoals;

        string verdict = ours > theirs ? "YOU WIN!" : ours == theirs ? "IT'S A DRAW" : "YOU LOSE!";
        Color verdictColour = ours > theirs ? RetroStyle.Green : ours == theirs ? RetroStyle.Yellow : RetroStyle.RedTeam;

        if (f.simulated)
            verdict += "  (SIMULATED)";

        flashText = TextFit(verdict, 0f, 250f, verdictColour, 6, 1480f);

        // The money it brought in (and the wages it cost)
        List<string> money = new List<string>();

        if (r.gate > 0)
            money.Add("GATE +" + Career.Money(r.gate));

        if (r.tv > 0)
            money.Add("TV +" + Career.Money(r.tv));

        if (r.prize > 0)
            money.Add("PRIZE +" + Career.Money(r.prize));

        if (r.wage > 0)
            money.Add("WAGES -" + Career.Money(r.wage));

        money.Add("BANK " + Career.Money(d.money));

        TextFit(string.Join("    ", money), 0f, 185f, d.money < 0 ? RetroStyle.RedTeam : RetroStyle.White, 4, 1480f);

        // Your stars, and whether they changed
        int before = Career.Stars(r.ratingBefore);
        int after = Career.Stars(r.ratingAfter);

        string rating =
            after > before ? "UP TO " + after + (after == 1 ? " STAR!" : " STARS!") :
            after < before ? "DOWN TO " + after + (after == 1 ? " STAR" : " STARS") :
            "YOUR STARS";

        Color ratingColour = after > before ? RetroStyle.Green : after < before ? RetroStyle.RedTeam : RetroStyle.White;

        TextAt(rating, -20f, 130f, ratingColour, 4, 1f);
        RawImage stars = NewPixelImage("Stars", pageRoot, new Vector2(110f, 130f));
        ShowPixelArt(stars, RetroStyle.StarsIcon(after), StarsScale);

        float y = 70f;

        foreach (string news in r.news)
        {
            TextFit(news, 0f, y, RetroStyle.Yellow, 4, 1480f);
            y -= 44f;
        }

        // The rest of the round: clubs from your league first
        if (r.others.Count > 0)
        {
            int tier = Career.You(d).tier;

            List<CareerFixture> others = new List<CareerFixture>(r.others);
            others.Sort((a, b) => InTier(d, b, tier).CompareTo(InTier(d, a, tier)));

            y -= 6f;
            TextAt(f.comp == Career.League ? "THE OTHER RESULTS" : "THE OTHER TIES", 0f, y, RetroStyle.Cyan, 3);
            y -= 38f;

            int count = Mathf.Min(others.Count, 14);
            int perColumn = (count + 1) / 2;

            for (int i = 0; i < count; i++)
            {
                float cx = i < perColumn ? -390f : 390f;
                float cy = y - (i % perColumn) * 31f;

                TextFit(FixtureText(d, others[i]), cx, cy, RetroStyle.White, 3, 740f);
            }

            if (others.Count > count)
                TextAt("AND " + (others.Count - count) + " MORE", 0f, y - perColumn * 31f, RetroStyle.Grey, 3);
        }

        AddButton("CONTINUE", -410f, 700f, FinishResult, null, RetroStyle.Yellow);
        Hint("ENTER TO CONTINUE", -480f);
    }

    static int InTier(CareerData d, CareerFixture f, int tier)
    {
        CareerClub home = Career.Find(d, f.home);
        CareerClub away = Career.Find(d, f.away);

        return (home != null && home.tier == tier) || (away != null && away.tier == tier) ? 1 : 0;
    }

    // "OXFORD 2-1 BOLTON"
    static string FixtureText(CareerData d, CareerFixture f)
    {
        return Career.NameOf(d, f.home) + " " + f.homeGoals + "-" + f.awayGoals + " " + Career.NameOf(d, f.away);
    }

    void FinishResult()
    {
        CareerStore.LastReport = null;
        ContinueCareer(Page.Hub);
    }

    // ---------------- Tables, fixtures, cups, money, trophies ----------------

    // Any league's table: left and right change the league
    void BuildTable()
    {
        CareerData d = CareerStore.Data;

        if (tableTier < 0 || tableTier >= Career.Tiers)
            tableTier = Career.You(d).tier;

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1260f, 1040f), 0.92f);

        Row league = AddPicker(0f, 458f, 900f,
            () => Career.LeagueName(tableTier),
            change => tableTier = Wrap(tableTier + change, Career.Tiers),
            () => "LEFT/RIGHT FOR THE OTHER LEAGUES",
            () => Career.Tiers > 1);

        league.valueColour = RetroStyle.Yellow;

        const float left = -470f;

        TextAt(TableLine("", "CLUB", "P", "W", "D", "L", "GD", "PTS"), left, 405f, RetroStyle.Grey, 3, 0f);

        tableMark = NewImage("Your Row", pageRoot, RetroStyle.WithAlpha(RetroStyle.Yellow, 0.18f), false);
        tableMark.rectTransform.sizeDelta = new Vector2(980f, 28f);
        tableMark.enabled = false;

        for (int i = 0; i < 25; i++)
            careerLines.Add(TextAt("", left, 370f - i * 30f, RetroStyle.White, 3, 0f));

        tableKey = TextAt("", 0f, 0f, RetroStyle.Grey, 3);

        Row back = AddButton("BACK", -462f, 500f, BackToHub);

        if (Career.Tiers <= 1)
            selected = rows.IndexOf(back);

        onRefresh = RefreshTable;
    }

    void RefreshTable()
    {
        CareerData d = CareerStore.Data;
        List<Career.TableRow> table = Career.Table(d, tableTier);

        bool docked = false;
        tableMark.enabled = false;

        for (int i = 0; i < careerLines.Count; i++)
        {
            PixelText text = careerLines[i];

            if (i >= table.Count)
            {
                SetText(text, "", RetroStyle.White, 3);
                continue;
            }

            Career.TableRow row = table[i];
            docked |= row.deduction > 0;

            string line = TableLine(
                (i + 1).ToString(CultureInfo.InvariantCulture),
                Trim(Career.NameOf(d, row.code), 20),
                row.played.ToString(CultureInfo.InvariantCulture),
                row.won.ToString(CultureInfo.InvariantCulture),
                row.drawn.ToString(CultureInfo.InvariantCulture),
                row.lost.ToString(CultureInfo.InvariantCulture),
                Signed(row.Difference),
                row.Points + (row.deduction > 0 ? "*" : ""));

            SetText(text, line, RowColour(d, row.code, tableTier, i + 1, table.Count), 3);

            if (Career.IsYou(d, row.code))
            {
                tableMark.enabled = true;
                tableMark.rectTransform.anchoredPosition = new Vector2(0f, text.Rect.anchoredPosition.y);
            }
        }

        // Under the table, what the colours mean
        string key = tableTier == 0
            ? "GREEN: CHAMPIONS   RED: RELEGATED"
            : tableTier == Career.Tiers - 1
                ? "GREEN: PROMOTED   CYAN: PLAY-OFFS   RED: YOUR CAREER WOULD END"
                : "GREEN: PROMOTED   CYAN: PLAY-OFFS   RED: RELEGATED";

        if (docked)
            key += "   *: POINTS DEDUCTED";

        SetText(tableKey, key, RetroStyle.Grey, Mathf.Min(3, FitSize(key, 3, 1180f)));
        tableKey.Rect.anchoredPosition = new Vector2(0f, 370f - table.Count * 30f - 4f);
    }

    // "  5 OXFORD               46  20  13  13  +12   73", columns lined up
    static string TableLine(string pos, string club, string p, string w, string dr, string l, string gd, string pts)
    {
        return string.Format(CultureInfo.InvariantCulture, "{0,3} {1,-20}{2,4}{3,4}{4,4}{5,4}{6,5}{7,5}",
            pos, club, p, w, dr, l, gd, pts);
    }

    // The short version on the season screen
    static string TableLine(string pos, string club, string p, string gd, string pts, int clubWidth)
    {
        return string.Format(CultureInfo.InvariantCulture, "{0,3} {1,-" + clubWidth + "}{2,4}{3,5}{4,5}",
            pos, club, p, gd, pts);
    }

    Color RowColour(CareerData d, string code, int tier, int position, int clubs)
    {
        if (Career.IsYou(d, code))
            return RetroStyle.Yellow;

        switch (Career.Zone(tier, position, clubs))
        {
            case 1: return RetroStyle.Green;
            case 2: return RetroStyle.Cyan;
            case 3: return RetroStyle.RedTeam;
            default: return RetroStyle.White;
        }
    }

    // Your matches this season, a page at a time
    void BuildFixtures()
    {
        CareerData d = CareerStore.Data;
        List<CareerFixture> list = Career.YourFixtures(d);

        const int perPage = 20;
        int pages = Mathf.Max(1, (list.Count + perPage - 1) / perPage);

        // Open on the page with the next match
        if (fixturePage < 0 || fixturePage >= pages)
        {
            int next = list.FindIndex(f => !f.played);
            fixturePage = Mathf.Clamp((next < 0 ? list.Count - 1 : next) / perPage, 0, pages - 1);
        }

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1260f, 1040f), 0.92f);

        Row pager = AddPicker(0f, 458f, 900f,
            () => "SEASON " + d.season + "   PAGE " + (fixturePage + 1) + " OF " + pages,
            change => fixturePage = Wrap(fixturePage + change, pages),
            () => "LEFT/RIGHT FOR MORE MATCHES",
            () => pages > 1);

        pager.valueColour = RetroStyle.Yellow;

        const float left = -440f;

        TextAt(string.Format(CultureInfo.InvariantCulture, "{0,-9}{1,-7}{2}  {3,-21}{4}",
            "", "", " ", "OPPONENT", "RESULT"), left, 405f, RetroStyle.Grey, 3, 0f);

        for (int i = 0; i < perPage; i++)
            careerLines.Add(TextAt("", left, 365f - i * 36f, RetroStyle.White, 3, 0f));

        Row back = AddButton("BACK", -462f, 500f, BackToHub);

        if (pages <= 1)
            selected = rows.IndexOf(back);

        onRefresh = () => RefreshFixtures(d, list, perPage);
    }

    void RefreshFixtures(CareerData d, List<CareerFixture> list, int perPage)
    {
        int nextIndex = list.FindIndex(f => !f.played);

        for (int i = 0; i < careerLines.Count; i++)
        {
            int index = fixturePage * perPage + i;

            if (index >= list.Count)
            {
                SetText(careerLines[i], "", RetroStyle.White, 3);
                continue;
            }

            CareerFixture f = list[index];
            bool home = Career.IsYou(d, f.home);
            string opponent = Trim(Career.NameOf(d, home ? f.away : f.home), 20);
            string venue = f.neutral ? "N" : home ? "H" : "A";

            string result = "";
            Color colour = Color.Lerp(RetroStyle.Grey, RetroStyle.White, 0.5f);

            if (f.played)
            {
                int ours = home ? f.homeGoals : f.awayGoals;
                int theirs = home ? f.awayGoals : f.homeGoals;

                result = (ours > theirs ? "W " : ours == theirs ? "D " : "L ") + ours + "-" + theirs;
                colour = ours > theirs ? RetroStyle.Green : ours == theirs ? RetroStyle.Yellow : RetroStyle.RedTeam;
            }
            else if (index == nextIndex)
            {
                result = "NEXT";
                colour = RetroStyle.White;
            }

            string line = string.Format(CultureInfo.InvariantCulture, "{0,-9}{1,-7}{2}  {3,-21}{4}",
                Career.ShortCompetition(f.comp), Career.RoundShort(d, f), venue, opponent, result);

            SetText(careerLines[i], line, colour, 3);
        }
    }

    // The National Cup and your league's cup side by side - how far you've
    // got and every tie - then how the other cups are going
    void BuildCups()
    {
        CareerData d = CareerStore.Data;
        int tier = Career.You(d).tier;

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1600f, 1040f), 0.92f);
        PageTitle("CUPS", 455f, 8);

        CupColumn(d, Career.CupFor(d, Career.NationalCup, -1), -395f);
        CupColumn(d, Career.CupFor(d, Career.LeagueCup, tier), 395f);

        float y = -250f;
        TextAt("THE OTHER CUPS", 0f, y, RetroStyle.Yellow, 3);
        y -= 40f;

        foreach (CareerCup cup in d.cups)
        {
            if (cup.comp != Career.LeagueCup || cup.tier == tier)
                continue;

            TextFit(Career.CompetitionName(cup.comp, cup.tier) + ": " + Career.CupStatus(d, cup),
                0f, y, RetroStyle.White, 3, 1480f);
            y -= 34f;
        }

        AddButton("BACK", -462f, 500f, BackToHub);
    }

    void CupColumn(CareerData d, CareerCup cup, float x)
    {
        if (cup == null)
            return;

        TextFit(Career.CompetitionName(cup.comp, cup.tier), x, 375f, RetroStyle.Yellow, 4, 740f);

        string status = Career.CupStatus(d, cup);

        Color colour =
            status == "WINNERS!" ? RetroStyle.Yellow :
            status.StartsWith("OUT") ? RetroStyle.RedTeam :
            RetroStyle.Cyan;

        TextFit(status, x, 330f, colour, 3, 740f);

        float y = 278f;

        foreach (CareerFixture f in Career.YourFixtures(d))
        {
            if (f.comp != cup.comp || (cup.comp != Career.NationalCup && f.tier != cup.tier))
                continue;

            bool home = Career.IsYou(d, f.home);
            string venue = f.neutral ? "N" : home ? "H" : "A";
            string score = "";
            Color lineColour = RetroStyle.White;

            if (f.played)
            {
                int ours = home ? f.homeGoals : f.awayGoals;
                int theirs = home ? f.awayGoals : f.homeGoals;

                score = ours + "-" + theirs;
                lineColour = ours > theirs ? RetroStyle.Green : ours == theirs ? RetroStyle.Yellow : RetroStyle.RedTeam;
            }

            TextAt(string.Format(CultureInfo.InvariantCulture, "{0,-7}{1}  {2,-20}{3,5}",
                Career.RoundShort(d, f), venue, Trim(Career.NameOf(d, home ? f.away : f.home), 20), score),
                x - 340f, y, lineColour, 3, 0f);

            y -= 32f;

            if (y < -200f)
                break;
        }
    }

    // Money on the left, the ground and your rating on the right
    void BuildFinances()
    {
        CareerData d = CareerStore.Data;
        CareerClub you = Career.You(d);
        int tier = you.tier;

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1600f, 1040f), 0.92f);
        PageTitle("FINANCES", 455f, 8);

        const float lx = -730f;
        float y = 370f;

        TextAt("MONEY", lx, y, RetroStyle.Yellow, 4, 0f);
        y -= 50f;

        TextAt(Pair("IN THE BANK", Career.Money(d.money)), lx, y, d.money < 0 ? RetroStyle.RedTeam : RetroStyle.Green, 3, 0f);
        y -= 46f;

        TextAt("THIS SEASON SO FAR", lx, y, RetroStyle.Cyan, 3, 0f);
        y -= 34f;
        TextAt(Pair("GATE MONEY", Career.Money(d.gate)), lx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("TV AND LEAGUE", Career.Money(d.tv)), lx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("PRIZE MONEY", Career.Money(d.prizes)), lx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("WAGES", "-" + Career.Money(d.wages)), lx, y, RetroStyle.White, 3, 0f);
        y -= 46f;

        TextAt("IN THE " + Career.LeagueName(tier), lx, y, RetroStyle.Cyan, 3, 0f);
        y -= 34f;
        TextAt(Pair("TICKETS", Career.Money(Career.TicketPrice(tier)) + " A FAN"), lx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("WAGES", Career.Money(Career.WageBill(tier)) + " A SEASON"), lx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("TV AND LEAGUE", Career.Money(Career.TvMoneyFor(tier)) + " A SEASON"), lx, y, RetroStyle.White, 3, 0f);
        y -= 30f;

        if (tier == 0)
        {
            TextAt(Pair("", "+ " + Career.Money(Career.MeritPayment(0, 19, 20)) + " A PLACE ABOVE 20TH"), lx, y, RetroStyle.White, 3, 0f);
            y -= 30f;
        }

        if (d.parachute > 0)
        {
            TextAt(Pair("PARACHUTE", Career.Money(d.parachute) + " DUE"), lx, y, RetroStyle.Green, 3, 0f);
            y -= 30f;
        }

        y -= 16f;

        TextAt("GATE MONEY: A WIN PAYS A QUARTER MORE,\nA DRAW THE FULL GATE, A DEFEAT HALF", lx, y - 18f, RetroStyle.Grey, 3, 0f);
        y -= 80f;

        if (d.adminSeason == d.season)
        {
            TextAt("IN ADMINISTRATION THIS SEASON:\n" + Career.AdministrationPenalty(tier) + " POINTS DEDUCTED", lx, y - 18f, RetroStyle.RedTeam, 3, 0f);
        }
        else if (d.money < 0)
        {
            TextAt("IN DEBT: PAST -" + Career.Money(Career.DebtLimit(tier)) + " THE CLUB GOES\nINTO ADMINISTRATION (" +
                Career.AdministrationPenalty(tier) + " POINTS DEDUCTED)", lx, y - 18f, RetroStyle.RedTeam, 3, 0f);
        }

        // The ground
        const float rx = 60f;
        y = 370f;

        TextAt("YOUR GROUND", rx, y, RetroStyle.Yellow, 4, 0f);
        y -= 50f;

        TextAt(Pair("MAIN STAND", Career.StandName(d.main)), rx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("OPPOSITE STAND", Career.StandName(d.opposite)), rx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("LEFT END", Career.StandName(d.left)), rx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("RIGHT END", Career.StandName(d.right)), rx, y, RetroStyle.White, 3, 0f);
        y -= 30f;
        TextAt(Pair("CORNERS", d.corners ? "FILLED" : "OPEN"), rx, y, RetroStyle.White, 3, 0f);
        y -= 46f;

        int capacity = Career.Capacity(d);

        TextAt(Pair("CAPACITY", Career.Count(capacity)), rx, y, RetroStyle.Green, 3, 0f);
        y -= 30f;
        TextAt(Pair("A FULL HOUSE", Career.Money(capacity * Career.TicketPrice(tier))), rx, y, RetroStyle.White, 3, 0f);
        y -= 46f;

        TextAt("YOU CAN BUILD BETWEEN SEASONS", rx, y, RetroStyle.Grey, 3, 0f);
        y -= 70f;

        TextAt("YOUR RATING", rx, y, RetroStyle.Yellow, 4, 0f);
        y -= 50f;

        RawImage stars = NewPixelImage("Stars", pageRoot, new Vector2(rx + 70f, y));
        ShowPixelArt(stars, RetroStyle.StarsIcon(Career.Stars(you.rating)), StarsScale);
        TextAt(you.rating.ToString("0.00", CultureInfo.InvariantCulture), rx + 170f, y, RetroStyle.White, 3, 0f);
        y -= 40f;

        TextAt("IT GOES UP WITH EVERY WIN, AND MORE\nFOR BEATING A STRONGER CLUB", rx, y - 18f, RetroStyle.Grey, 3, 0f);

        AddButton("BACK", -462f, 500f, BackToHub);
    }

    // "WAGES               £3M A SEASON"
    static string Pair(string label, string value)
    {
        return string.Format(CultureInfo.InvariantCulture, "{0,-17}{1}", label, value);
    }

    // Trophies and seasons on the left, achievements on the right
    void BuildCabinet()
    {
        CareerData d = CareerStore.Data;

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1820f, 1040f), 0.92f);
        PageTitle("TROPHY CABINET", 455f, 8);

        const float lx = -870f;
        float y = 370f;

        TextAt("TROPHIES", lx, y, RetroStyle.Yellow, 4, 0f);
        y -= 46f;

        if (d.trophies.Count == 0)
        {
            TextAt("NONE YET: GO AND WIN SOMETHING!", lx, y, RetroStyle.Grey, 3, 0f);
            y -= 30f;
        }

        // The latest ones, if there are a lot
        int firstTrophy = Mathf.Max(0, d.trophies.Count - 11);

        for (int i = firstTrophy; i < d.trophies.Count; i++)
        {
            CareerTrophy trophy = d.trophies[i];
            bool promotion = trophy.name.StartsWith("PROMOTED");

            TextFit("SEASON " + trophy.season + "  " + trophy.name, lx, y,
                promotion ? RetroStyle.Green : RetroStyle.Yellow, 3, 820f, 0f);
            y -= 30f;
        }

        y -= 24f;
        TextAt("SEASONS", lx, y, RetroStyle.Yellow, 4, 0f);
        y -= 46f;

        int firstSeason = Mathf.Max(0, d.history.Count - 8);

        if (d.history.Count == 0)
        {
            TextAt("YOUR FIRST IS UNDER WAY", lx, y, RetroStyle.Grey, 3, 0f);
            y -= 30f;
        }

        for (int i = firstSeason; i < d.history.Count; i++)
        {
            CareerSeason season = d.history[i];

            TextFit(string.Format(CultureInfo.InvariantCulture, "{0,-4}{1,-16}{2,-6}{3}",
                season.season, Career.LeagueName(season.tier), Career.Ordinal(season.position), season.note),
                lx, y, RetroStyle.White, 3, 820f, 0f);
            y -= 30f;
        }

        // Achievements, for good (as on Steam)
        const float rx = 0f;
        y = 370f;

        string[] unlocked = CareerStore.UnlockedList();
        int got = 0;

        foreach (string[] a in Career.Achievements)
        {
            if (Array.IndexOf(unlocked, a[0]) >= 0)
                got++;
        }

        TextAt("ACHIEVEMENTS: " + got + " OF " + Career.Achievements.Length, rx, y, RetroStyle.Yellow, 4, 0f);
        y -= 46f;

        foreach (string[] a in Career.Achievements)
        {
            bool done = Array.IndexOf(unlocked, a[0]) >= 0;

            TextFit((done ? "* " : "  ") + a[1] + ": " + a[2], rx, y,
                done ? RetroStyle.Yellow : RetroStyle.Grey, 3, 880f, 0f);
            y -= 29f;
        }

        AddButton("BACK", -462f, 500f, BackToHub);
    }

    // ---------------- The end of a season ----------------

    void BuildSeasonEnd()
    {
        CareerData d = CareerStore.Data;
        Career.SeasonReport s = CareerStore.LastSeason;

        if (s == null)
        {
            BuildHub();
            return;
        }

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1600f, 1000f), 0.92f);
        PageTitle("SEASON " + s.season + " OVER", 410f, 9);

        TextFit(Career.LeagueName(s.tier) + ": " + Career.Ordinal(s.position) + " OF " + s.clubsInLeague,
            0f, 330f, RetroStyle.White, 5, 1480f);

        string verdict;
        Color colour;

        if (s.over)
        {
            verdict = "RELEGATED: THE CAREER IS OVER";
            colour = RetroStyle.RedTeam;
        }
        else if (s.champions && s.promoted)
        {
            verdict = "CHAMPIONS, AND PROMOTED!";
            colour = RetroStyle.Yellow;
        }
        else if (s.champions)
        {
            verdict = "CHAMPIONS!";
            colour = RetroStyle.Yellow;
        }
        else if (s.promoted)
        {
            verdict = s.viaPlayOffs ? "PROMOTED THROUGH THE PLAY-OFFS!" : "PROMOTED!";
            colour = RetroStyle.Green;
        }
        else if (s.relegated)
        {
            verdict = "RELEGATED";
            colour = RetroStyle.RedTeam;
        }
        else
        {
            verdict = "ANOTHER SEASON IN THE " + Career.LeagueName(s.tier);
            colour = RetroStyle.Cyan;
        }

        flashText = TextFit(verdict, 0f, 260f, colour, 7, 1480f);

        float y = 195f;

        if (!s.over)
        {
            TextAt("NEXT SEASON: " + Career.LeagueName(s.newTier), 0f, y, RetroStyle.Cyan, 4);
            y -= 56f;
        }

        // Your honours
        foreach (string trophy in s.trophies)
        {
            TextFit(trophy, 0f, y, RetroStyle.Yellow, 4, 1480f);
            y -= 40f;
        }

        y -= 10f;

        TextFit("GATE " + Career.Money(s.gate) + "    TV AND LEAGUE " + Career.Money(s.tv) +
            "    PRIZES " + Career.Money(s.prizes) + "    WAGES -" + Career.Money(s.wages),
            0f, y, RetroStyle.White, 3, 1480f);
        y -= 36f;

        TextAt("IN THE BANK " + Career.Money(d.money), 0f, y, d.money < 0 ? RetroStyle.RedTeam : RetroStyle.Green, 4);
        y -= 56f;

        // Everyone's honours, in two columns
        TextAt("THIS SEASON'S WINNERS", 0f, y, RetroStyle.Cyan, 3);
        y -= 36f;

        int perColumn = (s.honours.Count + 1) / 2;

        for (int i = 0; i < s.honours.Count; i++)
        {
            float cx = i < perColumn ? -390f : 390f;
            float cy = y - (i % Mathf.Max(1, perColumn)) * 30f;

            TextFit(s.honours[i], cx, cy, RetroStyle.Grey, 3, 760f);
        }

        AddButton("CONTINUE", -430f, 700f, FinishSeasonEnd, null, RetroStyle.Yellow);
    }

    void FinishSeasonEnd()
    {
        CareerData d = CareerStore.Data;

        CareerStore.LastSeason = null;

        if (d == null)
        {
            ShowPage(Page.CareerStart);
            return;
        }

        if (d.over)
        {
            ShowPage(Page.CareerOver);
            return;
        }

        OpenGround(d, false);
    }

    void BuildCareerOver()
    {
        CareerData d = CareerStore.Data;

        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);
        NewPanel(new Vector2(0f, -10f), new Vector2(1400f, 900f), 0.92f);

        PixelText title = NewText("Title", pageRoot, new Vector2(0f, 340f), Middle);
        title.Set("CAREER OVER", RetroStyle.RedTeam, RetroStyle.Darker(RetroStyle.RedTeam),
            11, 1, RetroStyle.Shadow, true, 0.5f, RetroStyle.Ink);

        TextFit(d.name + " HAVE DROPPED OUT OF THE LEAGUE", 0f, 250f, RetroStyle.White, 4, 1300f);

        TextFit(d.history.Count + (d.history.Count == 1 ? " SEASON   " : " SEASONS   ") +
            BestFinish(d) + "   " + TrophyCount(d), 0f, 195f, RetroStyle.Cyan, 3, 1300f);

        float y = 135f;
        int first = Mathf.Max(0, d.history.Count - 7);

        for (int i = first; i < d.history.Count; i++)
        {
            CareerSeason season = d.history[i];

            TextAt(string.Format(CultureInfo.InvariantCulture, "SEASON {0,-4}{1,-16}{2,-6}{3}",
                season.season, Career.LeagueName(season.tier), Career.Ordinal(season.position), season.note),
                0f, y, RetroStyle.White, 3);
            y -= 30f;
        }

        AddButton("NEW CAREER", -240f, 700f, BeginNewClub, "START AGAIN WITH A NEW CLUB", RetroStyle.Yellow);
        AddButton("TROPHY CABINET", -300f, 700f, () => OpenFromHub(Page.Cabinet), "WHAT YOU WON");
        AddButton("MAIN MENU", -360f, 700f, () => Reload(false));

        helpText = NewText("Help", pageRoot, new Vector2(0f, -420f), Middle);
    }

    // "BEST: 5TH IN THE CHAMPIONSHIP"
    static string BestFinish(CareerData d)
    {
        CareerSeason best = null;

        foreach (CareerSeason season in d.history)
        {
            if (best == null || season.tier < best.tier || (season.tier == best.tier && season.position < best.position))
                best = season;
        }

        return best == null ? "" : "BEST: " + Career.Ordinal(best.position) + " IN THE " + Career.LeagueName(best.tier);
    }

    // ---------------- Achievements ----------------

    // Each newly unlocked achievement is shown top right for a few seconds
    void UpdateAnnouncements()
    {
        if (effectCanvas == null)
            return;

        float now = Time.unscaledTime;

        if (announceText == null)
        {
            announceText = PixelText.Create("Achievement", effectCanvas.transform);

            RectTransform rect = announceText.Rect;
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-40f, -40f);

            announceText.gameObject.SetActive(false);
        }

        if (announceStart >= 0f && now - announceStart > 4.5f)
        {
            announceStart = -1f;
            announceText.gameObject.SetActive(false);
        }

        if (announceStart < 0f && CareerStore.Announcements.Count > 0)
        {
            string name = CareerStore.Announcements.Dequeue();

            announceText.Set("ACHIEVEMENT UNLOCKED\n" + name, RetroStyle.Yellow, RetroStyle.Orange,
                4, 1, RetroStyle.Shadow, false, 1f, RetroStyle.Ink);
            announceText.gameObject.SetActive(true);
            announceStart = now;

            RetroAudio.Jingle();
        }

        if (announceStart >= 0f)
        {
            // Slides in from the right, flashes, and fades at the end
            float age = now - announceStart;
            float slide = Mathf.Clamp01(age / 0.25f);

            announceText.Rect.anchoredPosition = new Vector2(-40f + 500f * (1f - slide) * (1f - slide), -40f);

            float alpha = age > 4f ? 1f - (age - 4f) / 0.5f : 1f;
            float flash = age < 1.2f && Mathf.Repeat(age, 0.3f) > 0.15f ? 0.6f : 1f;

            announceText.Tint = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha) * flash);
        }
    }

    // ---------------- Helpers ----------------

    Row AddButtonAt(string label, float x, float y, float width, Action activate, string help = null, Color? colour = null)
    {
        Row row = new Row
        {
            label = label,
            activate = activate,
            help = help,
            labelColour = colour ?? RetroStyle.White
        };

        BuildRow(row, y, width, x);

        return row;
    }

    Row AddSettingAt(string label, float x, float y, float width, Func<string> value, Action<int> change,
        Func<string> help, Func<bool> available = null)
    {
        Row row = new Row
        {
            label = label,
            isSetting = true,
            value = value,
            change = change,
            helpNow = help,
            available = available
        };

        BuildRow(row, y, width, x);

        return row;
    }

    // A name typed in: Enter moves on to the next row
    Row AddTextEntry(string label, float x, float y, float width, Func<string> value, Action<string> set,
        int maxLength, bool lettersOnly, Func<string> help)
    {
        Row row = new Row
        {
            label = label,
            isText = true,
            value = value,
            setText = set,
            maxLength = maxLength,
            lettersOnly = lettersOnly,
            helpNow = help
        };

        row.activate = () => MoveSelection(1);

        BuildRow(row, y, width, x);

        return row;
    }

    // Text at x, y: align 0 puts its left end there, 0.5 its middle, 1 its
    // right end
    PixelText TextAt(string text, float x, float y, Color colour, int size, float align = 0.5f)
    {
        PixelText line = NewText("Text", pageRoot, new Vector2(x, y), new Vector2(align, 0.5f));
        line.Set(text, colour, RetroStyle.Darker(colour, 0.2f), size, 1, RetroStyle.Shadow, false, align);

        return line;
    }

    // The same, shrunk if need be to fit width
    PixelText TextFit(string text, float x, float y, Color colour, int size, float width, float align = 0.5f)
    {
        return TextAt(text, x, y, colour, Mathf.Min(size, FitSize(text, size, width)), align);
    }

    static void SetText(PixelText line, string text, Color colour, int size)
    {
        if (line != null)
            line.Set(text, colour, RetroStyle.Darker(colour, 0.2f), size, 1, RetroStyle.Shadow);
    }

    static string Trim(string text, int length)
    {
        return text.Length <= length ? text : text.Substring(0, length);
    }

    static string Signed(int n)
    {
        return n > 0 ? "+" + n : n.ToString(CultureInfo.InvariantCulture);
    }

    // "[badge] OXFORD  V  BOLTON [badge]", centred on x
    void MatchUp(float x0, float y, float width, Club home, Club away)
    {
        string line = home.name + "  V  " + away.name;
        float badgeWidth = (ClubBadge.Width + 2) * SmallBadgeScale;
        int size = FitSize(line, 4, width - badgeWidth * 2f - 60f);

        Color homeColour = Clubs.Readable(home.home.shirt);
        Color awayColour = Clubs.Readable(away.home.shirt);

        PixelText homeName = NewText("Home", pageRoot, Vector2.zero, MiddleLeft);
        homeName.Set(home.name, homeColour, RetroStyle.Darker(homeColour), size, 1, RetroStyle.Shadow);

        PixelText versus = NewText("V", pageRoot, Vector2.zero, MiddleLeft);
        versus.Set("V", RetroStyle.Yellow, RetroStyle.Orange, size, 1, RetroStyle.Shadow);

        PixelText awayName = NewText("Away", pageRoot, Vector2.zero, MiddleLeft);
        awayName.Set(away.name, awayColour, RetroStyle.Darker(awayColour), size, 1, RetroStyle.Shadow);

        float gap = size * 8f;
        float total = badgeWidth * 2f + homeName.Size.x + versus.Size.x + awayName.Size.x + gap * 4f;
        float x = Mathf.Round(x0 - total / 2f);

        RawImage homeBadge = NewPixelImage("Home Badge", pageRoot, new Vector2(x + badgeWidth / 2f, y));
        ShowPixelArt(homeBadge, ClubBadge.Render(home), SmallBadgeScale);
        x += badgeWidth + gap;

        homeName.Rect.anchoredPosition = new Vector2(x, y);
        x += homeName.Size.x + gap;

        versus.Rect.anchoredPosition = new Vector2(x, y);
        x += versus.Size.x + gap;

        awayName.Rect.anchoredPosition = new Vector2(x, y);
        x += awayName.Size.x + gap;

        RawImage awayBadge = NewPixelImage("Away Badge", pageRoot, new Vector2(x + badgeWidth / 2f, y));
        ShowPixelArt(awayBadge, ClubBadge.Render(away), SmallBadgeScale);
    }
}
