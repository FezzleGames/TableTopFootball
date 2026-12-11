using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The 80s-style menus: title screen, match setup, how to play, pause,
// half time and full time (the career mode screens are in CareerMenus.cs).
// Also the old-TV screen effect (scanlines and a dark vignette), the
// flashing GOAL! and the REPLAY badge. It's all built in code -
// MatchManager adds this - so nothing needs adding to the scene.
//
// Keys: up/down (or W/S) choose, left/right (or A/D) change a setting,
// Enter or Space select, Esc goes back. Esc also pauses a match.
// The mouse works too: point and click, right-click steps a setting back.
public partial class MenuManager : MonoBehaviour
{
    public static MenuManager Instance;

    // The page to open when the scene next loads (after a career match)
    private static Page openOnLoad = Page.None;

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        openOnLoad = Page.None;
    }

    public enum Page
    {
        None,
        Title,
        Setup,
        HowTo,
        Pause,
        HalfTime,
        FullTime,
        Teams,

        // Career mode
        CareerStart,
        ConfirmNew,
        NewClub,
        HomeKit,
        AwayKit,
        Ground,
        Hub,
        Table,
        Fixtures,
        Cups,
        Finances,
        Cabinet,
        Result,
        SeasonEnd,
        CareerOver
    }

    // True while a menu is up - and on the frame one closes, so the key
    // that closed it doesn't also do something in the game
    public bool IsMenuOpen =>
        page != Page.None || Time.frameCount == closedFrame;

    public Page CurrentPage => page;

    // From the first kick-off on
    public bool MatchStarted { get; private set; }

    private const int TextSize = 5;
    private const float RowHeight = 50f;
    private const float SettingWidth = 1160f;
    private const float ValueCentre = 290f;
    private const float ArrowGap = 230f;

    // Room for a setting's value between its arrows (longer ones shrink)
    private const float ValueRoom = ArrowGap * 2f - 70f;

    // Pixel art is drawn this many times its size: club badges on the team
    // select screen and smaller on the setup screen, kits and stars
    private const float BadgeScale = 4f;
    private const float SmallBadgeScale = 2f;
    private const float KitScale = 5f;
    private const float StarsScale = 3f;

    // The two club panels on the team select screen
    private const float PanelX = 345f;
    private const float PanelWidth = 600f;

    private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 MiddleLeft = new Vector2(0f, 0.5f);

    private const string HowToPlayText =
        "CLICK A PLAYER, DRAG BACK AND LET GO TO\n" +
        "FLICK. THE ARROW SHOWS AIM AND POWER.\n" +
        "\n" +
        "SIDES TAKE TURNS. MISS THE BALL, OR LET\n" +
        "THE OTHER SIDE TOUCH IT LAST: THEIR BALL.\n" +
        "\n" +
        "AFTER AN ATTACK THE DEFENDERS GET ONE\n" +
        "FLICK THAT MUST NOT TOUCH THE BALL, OR\n" +
        "IT'S A FREE KICK. SPACE SKIPS IT. A 4TH\n" +
        "TOUCH IN A ROW BY ONE PLAYER IS A FOUL.\n" +
        "\n" +
        "DRAG YOUR KEEPER ALONG THE GOAL LINE.\n" +
        "CORNERS: EACH SIDE FLICKS UP TO 3 PLAYERS\n" +
        "INTO PLACE FIRST (THROW-INS: 1 EACH).\n" +
        "FREE KICKS, CORNERS, THROW-INS: DRAG THE\n" +
        "TAKER TO THE BALL, THEN FLICK.\n" +
        "YOU CAN'T SCORE STRAIGHT FROM A THROW-IN.\n" +
        "\n" +
        "WASD MOVES THE CAMERA, WHEEL ZOOMS,\n" +
        "RIGHT-DRAG TURNS IT. ESC PAUSES.";

    private Page page = Page.None;
    private Page howToReturn = Page.Setup;
    private string selectOnOpen;
    private float pageTime;
    private int closedFrame = -1;

    // Built once
    private GameObject menuCanvas;
    private GameObject effectCanvas;
    private RectTransform menuRoot;
    private RectTransform overlayRoot;
    private Image dimmer;
    private RawImage scanlines;
    private RawImage vignette;
    private Texture2D scanlineTexture;
    private Texture2D vignetteTexture;
    private int scanlineScreenHeight;
    private int effectState = -1;

    // The page showing now
    private RectTransform pageRoot;
    private readonly List<Row> rows = new List<Row>();
    private readonly List<Texture2D> pageTextures = new List<Texture2D>();
    private int selected;
    private PixelText helpText;
    private RectTransform logo;
    private readonly List<Image> stripes = new List<Image>();
    private PixelText blinkText;
    private PixelText flashText;

    // The team select screen
    private readonly List<TeamView> teamViews = new List<TeamView>();
    private PixelText clashText;

    // GOAL! and REPLAY
    private RectTransform goalSplash;
    private PixelText goalText;
    private float goalSplashStart = -1f;
    private PixelText replayBadge;

    private CanvasGroup hud;
    private bool hudStyled;
    private CameraController gameCamera;

    private class Row
    {
        public string label;
        public string help;
        public Color labelColour = RetroStyle.White;

        // Settings show a value that left / right change...
        public bool isSetting;
        public Func<string> value;
        public Action<int> change;

        // ...buttons do something
        public Action activate;

        // Greyed out and skipped over when this says no
        public Func<bool> available;

        // For rows whose help changes (1 or 2 players)
        public Func<string> helpNow;

        // A picker shows just its value, centred, with the arrows at the
        // ends of its bar (the team select screen)
        public bool picker;

        // A name typed in: the value, what to do with a change, how long it
        // can be and whether it's letters only
        public bool isText;
        public Action<string> setText;
        public int maxLength = 20;
        public bool lettersOnly;

        // For rows whose label or value colour changes
        public Func<string> labelNow;
        public Func<Color> valueColourNow;

        // How big the label and value are written, and the value's room
        public int labelSize = TextSize;
        public int valueSize = TextSize;
        public Color valueColour = RetroStyle.Cyan;
        public float valueRoom = ValueRoom;

        public Image bar;
        public PixelText labelText;
        public PixelText valueText;
        public PixelText leftArrow;
        public PixelText rightArrow;

        public bool Available => available == null || available();

        public string Label => labelNow != null ? labelNow() : label;

        public string Help => helpNow != null ? helpNow() : help;
    }

    // One side of the team select screen
    private class TeamView
    {
        public bool home;
        public PixelText who;
        public RawImage badge;
        public RawImage stars;
        public RawImage kit;
        public Club shownClub;
        public Kit shownKit;
    }

    // ---------------- Setting up ----------------

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        BuildCanvases();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        Time.timeScale = 1f;

        if (menuCanvas != null)
            Destroy(menuCanvas);

        if (effectCanvas != null)
            Destroy(effectCanvas);

        if (scanlineTexture != null)
            Destroy(scanlineTexture);

        if (vignetteTexture != null)
            Destroy(vignetteTexture);
    }

    // Called by MatchManager once everything in the scene is ready:
    // shows the title screen, or goes straight into a match
    public void OnMatchReady()
    {
        MatchManager match = MatchManager.Instance;

        MatchSettings.Load(match);
        RetroAudio.Enabled = MatchSettings.Sound;
        ApplySettingsToMatch();

        StartCoroutine(StyleHudNextFrame());

        bool straightIn =
            MatchSettings.SkipTitle ||
            (match != null && match.quickStart);

        MatchSettings.SkipTitle = false;

        if (straightIn)
        {
            StartMatch();
            return;
        }

        if (match != null)
            match.LineUp();

        // Back from a career match: on to its result
        Page first = openOnLoad;
        openOnLoad = Page.None;

        if (first != Page.None && CareerStore.Load() != null)
        {
            OpenCareerPage(first);
            return;
        }

        ShowPage(Page.Title);
    }

    // The in-game HUD gets the 80s look once every script has started
    // (UIManager makes some of its buttons in Start)
    IEnumerator StyleHudNextFrame()
    {
        yield return null;

        RetroStyle.ApplyToHud(HudCanvas());

        hudStyled = true;
        UpdateHudAndCamera();
    }

    void BuildCanvases()
    {
        // The menus, above the in-game HUD
        Canvas menus = NewCanvas("Retro Menus", 100, true);
        menuCanvas = menus.gameObject;
        menuRoot = (RectTransform)menus.transform;

        overlayRoot = NewRect("Overlays", menuRoot);
        Stretch(overlayRoot);

        dimmer = NewImage("Dimmer", menuRoot, RetroStyle.Clear, true);
        Stretch(dimmer.rectTransform);
        dimmer.enabled = false;

        // The old-TV effect, on top of everything. It has no raycaster,
        // so it never gets in the way of the mouse.
        Canvas effect = NewCanvas("Retro Screen Effect", 500, false);
        effectCanvas = effect.gameObject;

        vignetteTexture = RetroStyle.VignetteTexture();
        vignette = NewRawImage("Vignette", effect.transform, vignetteTexture);

        scanlineTexture = RetroStyle.ScanlineTexture();
        scanlines = NewRawImage("Scanlines", effect.transform, scanlineTexture);

        BuildOverlays();
    }

    void BuildOverlays()
    {
        // GOAL! - above the "GOAL FOR ..." banner
        goalSplash = NewRect("Goal Splash", overlayRoot);
        goalSplash.anchoredPosition = new Vector2(0f, 230f);

        goalText = NewText("Goal", goalSplash, Vector2.zero, Middle);
        // Drawn in white and tinted, so its colour can flash cheaply
        goalText.Set("GOAL!", Color.white, new Color(0.75f, 0.75f, 0.75f, 1f),
            24, 2, RetroStyle.Shadow, true, 0.5f, RetroStyle.Ink);

        goalSplash.gameObject.SetActive(false);

        // REPLAY, bottom left
        replayBadge = PixelText.Create("Replay Badge", overlayRoot);

        RectTransform badge = replayBadge.Rect;
        badge.anchorMin = Vector2.zero;
        badge.anchorMax = Vector2.zero;
        badge.pivot = Vector2.zero;
        badge.anchoredPosition = new Vector2(40f, 40f);

        replayBadge.Set("REPLAY", Color.white, new Color(0.8f, 0.8f, 0.8f, 1f),
            5, 1, RetroStyle.Shadow, true, 0f, RetroStyle.Red);

        replayBadge.gameObject.SetActive(false);
    }

    // ---------------- Every frame ----------------

    void Update()
    {
        DeselectUi();
        UpdateScreenEffect();
        UpdateOverlays();

        if (page == Page.None)
        {
            if (Input.GetKeyDown(KeyCode.Escape) && CanPause())
            {
                RetroAudio.Select();
                ShowPage(Page.Pause);
            }

            return;
        }

        pageTime += Time.unscaledDeltaTime;
        AnimatePage();

        // Ignore keys for a moment, so one press can't skip two screens
        if (pageTime < 0.15f)
            return;

        // While a name's being typed, letters (and space) are typing, so
        // only the arrow keys move about
        bool typing = rows.Count > 0 && rows[selected].isText;

        if (typing)
            TypeIntoSelected();

        if (Input.GetKeyDown(KeyCode.UpArrow) || (!typing && Input.GetKeyDown(KeyCode.W)))
            MoveSelection(-1);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || (!typing && Input.GetKeyDown(KeyCode.S)))
            MoveSelection(1);
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || (!typing && Input.GetKeyDown(KeyCode.A)))
            ChangeSelected(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || (!typing && Input.GetKeyDown(KeyCode.D)))
            ChangeSelected(1);
        else if (Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter) ||
                 (!typing && Input.GetKeyDown(KeyCode.Space)))
            ActivateSelected();
        else if (Input.GetKeyDown(KeyCode.Escape))
            Back();
    }

    // Typing into the chosen name row: letters (and for a club name,
    // numbers, spaces and a little punctuation) go on the end, Backspace
    // takes one off
    void TypeIntoSelected()
    {
        string typed = Input.inputString;

        if (string.IsNullOrEmpty(typed))
            return;

        Row row = rows[selected];
        string text = row.value != null ? row.value() ?? "" : "";
        bool changed = false;

        foreach (char key in typed)
        {
            if (key == '\b')
            {
                if (text.Length > 0)
                {
                    text = text.Substring(0, text.Length - 1);
                    changed = true;
                }

                continue;
            }

            char c = char.ToUpperInvariant(key);

            if (text.Length >= row.maxLength || !Typeable(c, row.lettersOnly))
                continue;

            // No space at the start, and only one at a time
            if (c == ' ' && (text.Length == 0 || text.EndsWith(" ")))
                continue;

            text += c;
            changed = true;
        }

        if (!changed)
            return;

        row.setText?.Invoke(text);

        RetroAudio.Move();
        RefreshRows();
    }

    static bool Typeable(char c, bool lettersOnly)
    {
        if (c >= 'A' && c <= 'Z')
            return true;

        if (lettersOnly)
            return false;

        return (c >= '0' && c <= '9') || c == ' ' || c == '.' || c == '\'' || c == '&' || c == '-';
    }

    // A clicked HUD button stays "selected", and Enter or Space would
    // press it again - so nothing is ever left selected
    static void DeselectUi()
    {
        EventSystem events = EventSystem.current;

        if (events != null &&
            events.currentSelectedGameObject != null &&
            !events.alreadySelecting)
        {
            events.SetSelectedGameObject(null);
        }
    }

    bool CanPause()
    {
        if (!MatchStarted)
            return false;

        // Esc skips a replay instead
        if (ReplayManager.Instance != null && ReplayManager.Instance.IsPlaying)
            return false;

        MatchManager match = MatchManager.Instance;

        return match != null &&
               (match.currentState == MatchManager.MatchState.FirstHalf ||
                match.currentState == MatchManager.MatchState.SecondHalf);
    }

    void UpdateScreenEffect()
    {
        bool on = MatchSettings.Scanlines;

        if (scanlines.enabled != on)
        {
            scanlines.enabled = on;
            vignette.enabled = on;
        }

        if (!on)
            return;

        // One dark line every 4 screen pixels (8 on very tall screens)
        if (Screen.height != scanlineScreenHeight)
        {
            scanlineScreenHeight = Screen.height;

            int spacing = 4 * Mathf.Max(1, Mathf.RoundToInt(Screen.height / 1080f));

            scanlines.uvRect = new Rect(0f, 0f, 1f, Screen.height / (float)spacing);
        }

        // Softer during play
        int state = page != Page.None ? 1 : 0;

        if (state != effectState)
        {
            effectState = state;
            scanlines.color = new Color(1f, 1f, 1f, state == 1 ? 1f : 0.6f);
            vignette.color = new Color(1f, 1f, 1f, state == 1 ? 1f : 0.8f);
        }
    }

    void UpdateOverlays()
    {
        float now = Time.unscaledTime;

        // GOAL! flashes through the colours until the replay or kick-off
        if (goalSplashStart >= 0f)
        {
            float age = now - goalSplashStart;

            MatchManager match = MatchManager.Instance;

            bool over =
                age > 2.5f ||
                page != Page.None ||
                match == null ||
                !match.GoalInProgress ||
                (ReplayManager.Instance != null && ReplayManager.Instance.IsPlaying);

            if (over)
            {
                goalSplashStart = -1f;
                goalSplash.gameObject.SetActive(false);
            }
            else
            {
                // Bursts onto the screen, then throbs
                float pop = Mathf.Clamp01(age / 0.25f);
                float scale = Mathf.Lerp(3f, 1f, 1f - (1f - pop) * (1f - pop));
                scale *= 1f + 0.04f * Mathf.Sin(age * 18f);

                goalSplash.localScale = new Vector3(scale, scale, 1f);

                int colour = Mathf.FloorToInt(age / 0.07f) % RetroStyle.Stripes.Length;
                goalText.Tint = RetroStyle.Stripes[colour];
            }
        }

        bool replaying =
            page == Page.None &&
            ReplayManager.Instance != null &&
            ReplayManager.Instance.IsPlaying;

        if (replayBadge.gameObject.activeSelf != replaying)
            replayBadge.gameObject.SetActive(replaying);

        if (replaying)
            replayBadge.Tint = new Color(1f, 1f, 1f, Mathf.Repeat(now, 1f) < 0.65f ? 1f : 0.3f);

        UpdateAnnouncements();
    }

    void AnimatePage()
    {
        float t = pageTime;

        // Pages open with a quick stretch, like an old TV warming up
        if (pageRoot != null)
        {
            float open = page == Page.Title ? 1f : Mathf.Clamp01(t / 0.12f);
            float height = Mathf.Lerp(0.05f, 1f, 1f - (1f - open) * (1f - open));

            pageRoot.localScale = new Vector3(1f, height, 1f);
        }

        // The chosen row's bar throbs between yellow and orange
        if (rows.Count > 0)
        {
            float pulse = Mathf.PingPong(Time.unscaledTime * 2.5f, 1f);

            rows[selected].bar.color =
                Color.Lerp(RetroStyle.Yellow, RetroStyle.Orange, pulse * 0.6f);
        }

        // Title: the name drops in from above...
        if (logo != null)
        {
            float drop = Mathf.Clamp01(t / 0.6f);
            logo.anchoredPosition = new Vector2(0f, 650f * Mathf.Pow(1f - drop, 3f));
        }

        // ...and the stripes cycle through the colours
        if (stripes.Count > 0)
        {
            int count = RetroStyle.Stripes.Length;
            int shift = Mathf.FloorToInt(Time.unscaledTime / 0.12f);

            for (int i = 0; i < stripes.Count; i++)
                stripes[i].color = RetroStyle.Stripes[(i % count + shift) % count];
        }

        if (blinkText != null)
        {
            blinkText.Tint = new Color(1f, 1f, 1f,
                Mathf.Repeat(t, 1f) < 0.65f ? 1f : 0f);
        }

        if (flashText != null)
        {
            flashText.Tint = new Color(1f, 1f, 1f,
                Mathf.Repeat(t, 0.5f) < 0.35f ? 1f : 0.35f);
        }
    }

    // ---------------- Pages ----------------

    // Called by MatchManager
    public void ShowHalfTime()
    {
        ShowPage(Page.HalfTime);
    }

    public void ShowFullTime()
    {
        // A career match's result goes in straight away
        RecordCareerResult();

        ShowPage(Page.FullTime);
    }

    public void ShowGoalSplash()
    {
        goalSplashStart = Time.unscaledTime;
        goalSplash.localScale = new Vector3(3f, 3f, 1f);
        goalSplash.gameObject.SetActive(true);

        // A career match's score is kept as it goes
        SnapshotCareerMatch();
    }

    void ShowPage(Page newPage)
    {
        page = newPage;
        pageTime = 0f;

        ClearPage();

        pageRoot = NewRect("Page " + newPage, menuRoot);
        Stretch(pageRoot);

        dimmer.enabled = true;

        switch (newPage)
        {
            case Page.Title: BuildTitle(); break;
            case Page.Teams: BuildTeams(); break;
            case Page.Setup: BuildSetup(); break;
            case Page.HowTo: BuildHowTo(); break;
            case Page.Pause: BuildPause(); break;
            case Page.HalfTime: BuildHalfTime(); break;
            case Page.FullTime: BuildFullTime(); break;
            default: BuildCareerPage(newPage); break;
        }

        // Coming back to a page: start on the row we left from
        if (selectOnOpen != null)
        {
            int index = rows.FindIndex(row => row.label == selectOnOpen);

            if (index >= 0)
                selected = index;

            selectOnOpen = null;
        }

        RefreshRows();
        AnimatePage();
        UpdateTimeScale();
        UpdateHudAndCamera();
        DeselectUi();
    }

    void ClosePage()
    {
        if (page != Page.None)
            closedFrame = Time.frameCount;

        page = Page.None;

        ClearPage();

        dimmer.enabled = false;

        UpdateTimeScale();
        UpdateHudAndCamera();
    }

    void ClearPage()
    {
        rows.Clear();
        stripes.Clear();
        selected = 0;

        foreach (Texture2D texture in pageTextures)
        {
            if (texture != null)
                Destroy(texture);
        }

        pageTextures.Clear();
        teamViews.Clear();
        ClearCareerPage();

        helpText = null;
        logo = null;
        blinkText = null;
        flashText = null;
        clashText = null;

        if (pageRoot != null)
            Destroy(pageRoot.gameObject);

        pageRoot = null;
    }

    // The match stops while paused (and while reading How To Play
    // from the pause menu)
    void UpdateTimeScale()
    {
        bool paused =
            page == Page.Pause ||
            (page == Page.HowTo && howToReturn == Page.Pause);

        Time.timeScale = paused ? 0f : 1f;
    }

    // The HUD shows once a match has started; before that the camera
    // slowly circles the pitch behind the menus (and at the breaks)
    void UpdateHudAndCamera()
    {
        CanvasGroup group = Hud();

        if (group != null)
        {
            bool show = MatchStarted && hudStyled;

            group.alpha = show ? 1f : 0f;
            group.blocksRaycasts = show;
            group.interactable = show;
        }

        if (gameCamera == null)
            gameCamera = FindAnyObjectByType<CameraController>();

        if (gameCamera != null)
        {
            gameCamera.attractMode =
                !MatchStarted ||
                page == Page.HalfTime ||
                page == Page.FullTime;
        }
    }

    void BuildTitle()
    {
        dimmer.color = RetroStyle.WithAlpha(RetroStyle.Navy, 0.35f);

        // Rainbow stripes right across the screen, above and below the
        // name. The lower set is a mirror image of the upper one.
        int count = RetroStyle.Stripes.Length;

        for (int band = 0; band < 2; band++)
        {
            for (int i = 0; i < count; i++)
            {
                float y = band == 0 ? 380f - i * 16f : -124f + i * 16f;

                Image stripe = NewImage("Stripe", pageRoot, RetroStyle.Stripes[i], false);

                RectTransform rect = stripe.rectTransform;
                rect.anchorMin = new Vector2(0f, 0.5f);
                rect.anchorMax = new Vector2(1f, 0.5f);
                rect.sizeDelta = new Vector2(0f, 10f);
                rect.anchoredPosition = new Vector2(0f, y);

                stripes.Add(stripe);
            }
        }

        logo = NewRect("Logo", pageRoot);

        // Big bold letters with an outline and a deep shadow
        PixelText tabletop = NewText("Tabletop", logo, new Vector2(0f, 215f), Middle);
        tabletop.Set("TABLETOP", RetroStyle.Yellow, RetroStyle.Orange,
            14, 2, RetroStyle.Ink, true, 0.5f, RetroStyle.Ink);

        PixelText football = NewText("Football", logo, new Vector2(0f, 45f), Middle);
        football.Set("FOOTBALL", Color.white, RetroStyle.Yellow,
            14, 2, RetroStyle.Ink, true, 0.5f, RetroStyle.Red);

        PixelText tagline = NewText("Tagline", pageRoot, new Vector2(0f, -190f), Middle);
        tagline.Set("FLICK TO KICK!", RetroStyle.Cyan, RetroStyle.Darker(RetroStyle.Cyan),
            6, 1, RetroStyle.Shadow, false, 0.5f);

        AddButton("QUICK MATCH", -275f, 640f, OpenQuickMatch, null, RetroStyle.Yellow);
        AddButton("CAREER", -330f, 640f, OpenCareer);
        AddButton("QUIT GAME", -385f, 640f, Quit);

        Hint("UP/DOWN CHOOSE   ENTER SELECT", -470f);
    }

    void OpenQuickMatch()
    {
        RetroAudio.Jingle();
        ShowPage(Page.Teams);
    }

    void BuildSetup()
    {
        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.25f);

        // See-through, so the formation can be seen changing behind it
        NewPanel(new Vector2(0f, -10f), new Vector2(1300f, 800f), 0.8f);
        PageTitle("MATCH SETUP", 445f, 9);

        // The teams just picked (and their kits, which can't clash now),
        // lined up behind the panel - the computer in its own formation
        ApplyClubs();
        SetFormation(true);
        MatchUpLine(318f);

        const float step = 56f;
        float y = 238f;

        AddSetting("MATCH LENGTH", y,
            () => MatchSettings.MatchMinutes + " MINS",
            change => MatchSettings.MatchMinutes =
                Step(MatchSettings.MatchLengths, MatchSettings.MatchMinutes, change),
            "REAL MINUTES FOR THE WHOLE MATCH");
        y -= step;

        Row formation = AddSetting("FORMATION", y,
            () => FormationName(MatchSettings.Formation),
            change =>
            {
                int formations =
                    Enum.GetValues(typeof(TacticsManager.FormationType)).Length;

                MatchSettings.Formation = (TacticsManager.FormationType)
                    Wrap((int)MatchSettings.Formation + change, formations);

                SetFormation(true);
            },
            "HOW BOTH TEAMS LINE UP");

        formation.helpNow = () => FormationHelp(1240f);
        y -= step;

        AddSetting("REPLAYS", y,
            () => OnOff(MatchSettings.Replays),
            change => MatchSettings.Replays = !MatchSettings.Replays,
            "SEE EVERY GOAL AGAIN");
        y -= step;

        AddSetting("SOUND", y,
            () => OnOff(MatchSettings.Sound),
            change =>
            {
                MatchSettings.Sound = !MatchSettings.Sound;
                RetroAudio.Enabled = MatchSettings.Sound;
            },
            "BLEEPS, WHISTLES AND THE CROWD");
        y -= step;

        AddSetting("SCANLINES", y,
            () => OnOff(MatchSettings.Scanlines),
            change => MatchSettings.Scanlines = !MatchSettings.Scanlines,
            "THAT OLD TELLY LOOK");
        y -= step + 24f;

        Row kickOff = AddButton("KICK OFF", y, SettingWidth, StartMatch,
            "LET'S PLAY!", RetroStyle.Yellow);
        y -= step;

        AddButton("CHANGE TEAMS", y, SettingWidth, () => ShowPage(Page.Teams),
            "BACK TO TEAM SELECT");
        y -= step;

        AddButton("HOW TO PLAY", y, SettingWidth, OpenHowTo,
            "THE RULES AND THE CONTROLS");
        y -= step;

        AddButton("QUIT GAME", y, SettingWidth, Quit,
            "BACK TO THE REAL WORLD");

        helpText = NewText("Help", pageRoot, new Vector2(0f, -340f), Middle);

        Hint("UP/DOWN CHOOSE   LEFT/RIGHT CHANGE   ENTER SELECT   ESC BACK", -470f);

        // Enter from team select, then Enter here, gets a match going
        selected = rows.IndexOf(kickOff);
    }

    // ---------------- Team select ----------------

    // Your club on the left, the opponent (the computer, or player 2) on
    // the right: each with its league, badge, stars and the kit it will
    // wear. Left and right change the league, club or kit; Enter carries
    // on to the match setup. Kits that would look alike have to be
    // changed first.
    void BuildTeams()
    {
        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.25f);

        PageTitle("TEAM SELECT", 445f, 9);

        // Show the kits exactly as chosen, even if they clash
        ApplyClubs(true);

        AddSetting("PLAYERS", 350f,
            () => MatchSettings.OnePlayer ? "1 PLAYER" : "2 PLAYERS",
            change =>
            {
                MatchSettings.OnePlayer = !MatchSettings.OnePlayer;
                ApplyClubs(true);
            },
            "PLAY THE COMPUTER, OR A FRIEND ON ONE PC");

        Row yourClub = TeamPanel(-PanelX, true);
        TeamPanel(PanelX, false);

        PixelText versus = NewText("Versus", pageRoot, new Vector2(0f, 92f), Middle);
        versus.Set("V", RetroStyle.Yellow, RetroStyle.Orange, 8, 1, RetroStyle.Shadow,
            true, 0.5f, RetroStyle.Ink);

        clashText = NewText("Clash", pageRoot, new Vector2(0f, -298f), Middle);

        Row carryOn = AddButton("CONTINUE", -360f, 600f, ContinueFromTeams,
            "ON TO THE MATCH SETTINGS", RetroStyle.Yellow);
        carryOn.available = () => !Clubs.KitsClash;

        helpText = NewText("Help", pageRoot, new Vector2(0f, -420f), Middle);

        Hint("UP/DOWN CHOOSE   LEFT/RIGHT CHANGE   ENTER CONTINUE   ESC BACK", -470f);

        selected = rows.IndexOf(yourClub);
    }

    // One side's panel: who plays it, the league and the club (pickers),
    // the badge, its stars, its kit and the kit picker. Returns the club
    // picker.
    Row TeamPanel(float x, bool home)
    {
        NewPanel(new Vector2(x, 20f), new Vector2(PanelWidth, 560f), 0.85f);

        TeamView view = new TeamView
        {
            home = home,
            who = NewText("Who", pageRoot, new Vector2(x, 258f), Middle),
            badge = NewPixelImage("Badge", pageRoot, new Vector2(x, 92f)),
            stars = NewPixelImage("Stars", pageRoot, new Vector2(x, -74f)),
            kit = NewPixelImage("Kit", pageRoot, new Vector2(x, -134f))
        };

        teamViews.Add(view);

        // A league change starts at that league's first club
        Row league = AddPicker(x, 205f, PanelWidth - 40f,
            () => ClubFor(home) != null && ClubFor(home).league != null ? ClubFor(home).league.name : "",
            change =>
            {
                if (home)
                    MatchSettings.Home = Clubs.StepLeague(MatchSettings.Home, change);
                else
                    MatchSettings.Away = Clubs.StepLeague(MatchSettings.Away, change);

                DefaultKits();
                ApplyClubs(true);
            },
            () => "THE LEAGUE TO PICK A CLUB FROM",
            () => Clubs.Leagues.Count > 1);

        league.valueSize = 4;
        league.valueColour = RetroStyle.White;

        Row club = AddPicker(x, -23f, PanelWidth - 40f,
            () => ClubFor(home) != null ? ClubFor(home).name : "",
            change =>
            {
                if (home)
                    MatchSettings.Home = Clubs.Step(MatchSettings.Home, change);
                else
                    MatchSettings.Away = Clubs.Step(MatchSettings.Away, change);

                DefaultKits();
                ApplyClubs(true);
            },
            () => home
                ? (MatchSettings.OnePlayer ? "THE CLUB YOU PLAY AS" : "PLAYER 1'S CLUB")
                : (MatchSettings.OnePlayer ? "THE COMPUTER'S CLUB: MORE STARS, TOUGHER GAME" : "PLAYER 2'S CLUB"));

        AddPicker(x, -206f, PanelWidth - 40f,
            () => InAway(home) ? "AWAY KIT" : "HOME KIT",
            change =>
            {
                if (home)
                    MatchSettings.HomeInAway = !MatchSettings.HomeInAway;
                else
                    MatchSettings.AwayInAway = !MatchSettings.AwayInAway;

                ApplyClubs(true);
            },
            () => "HOME OR AWAY KIT",
            () => ClubFor(home) != null && ClubFor(home).away != null);

        return club;
    }

    static Club ClubFor(bool home)
    {
        return home ? MatchSettings.Home : MatchSettings.Away;
    }

    // Whether that side is in its away kit (only if it has one)
    static bool InAway(bool home)
    {
        Club club = ClubFor(home);
        bool chosen = home ? MatchSettings.HomeInAway : MatchSettings.AwayInAway;

        return chosen && club != null && club.away != null;
    }

    // After a club changes: your club in its home kit, the opponent in its
    // home kit unless the shirts would clash
    static void DefaultKits()
    {
        MatchSettings.HomeInAway = false;
        MatchSettings.AwayInAway = Clubs.AwayShouldChange(MatchSettings.Home, false, MatchSettings.Away);
    }

    // On to the match setup, unless the kits clash
    void ContinueFromTeams()
    {
        if (Clubs.KitsClash)
        {
            RetroAudio.Back();
            return;
        }

        ShowPage(Page.Setup);
    }

    // The panels' badges, stars, kits and who plays them, and the clash
    // warning. Pictures are only redrawn when they change.
    void RefreshTeamViews()
    {
        foreach (TeamView view in teamViews)
        {
            Club club = ClubFor(view.home);
            TeamTagging.Team side = view.home ? MatchSettings.HumanTeam : TurnManager.Other(MatchSettings.HumanTeam);
            Kit kit = Clubs.KitOn(side);

            string who =
                view.home
                ? (MatchSettings.OnePlayer ? "YOU" : "PLAYER 1")
                : (MatchSettings.OnePlayer ? "CPU" : "PLAYER 2");

            Color whoColour =
                view.home ? RetroStyle.Cyan :
                MatchSettings.OnePlayer ? RetroStyle.RedTeam :
                RetroStyle.Green;

            view.who.Set(who, whoColour, RetroStyle.Darker(whoColour), 6, 1, RetroStyle.Shadow, false, 0.5f);

            if (club != null && club != view.shownClub)
            {
                view.shownClub = club;
                ShowPixelArt(view.badge, ClubBadge.Render(club), BadgeScale);
                ShowPixelArt(view.stars, RetroStyle.StarsIcon(club.stars), StarsScale);
            }

            if (kit != null && kit != view.shownKit)
            {
                view.shownKit = kit;
                ShowPixelArt(view.kit, RetroStyle.KitIcon(kit), KitScale);
            }
        }

        if (clashText != null)
        {
            if (Clubs.KitsClash)
            {
                clashText.Set("THE KITS CLASH: PICK A DIFFERENT ONE", RetroStyle.RedTeam,
                    RetroStyle.Darker(RetroStyle.RedTeam), 4, 1, RetroStyle.Shadow, false, 0.5f);
            }
            else
            {
                clashText.Set("", RetroStyle.White, 4);
            }
        }
    }

    // "[badge] NORTH LONDON FC  V  ASTON FC [badge]", for the setup screen
    void MatchUpLine(float y)
    {
        TeamTagging.Team homeSide = MatchSettings.HumanTeam;
        TeamTagging.Team awaySide = TurnManager.Other(homeSide);

        Club home = Clubs.ClubOn(homeSide);
        Club away = Clubs.ClubOn(awaySide);

        string line = home.name + "  V  " + away.name;
        float badgeWidth = (ClubBadge.Width + 2) * SmallBadgeScale;
        int size = FitSize(line, 4, 1100f - badgeWidth * 2f - 60f);

        Color homeColour = Clubs.TextColour(homeSide);
        Color awayColour = Clubs.TextColour(awaySide);

        PixelText homeName = NewText("Home", pageRoot, Vector2.zero, MiddleLeft);
        homeName.Set(home.name, homeColour, RetroStyle.Darker(homeColour), size, 1, RetroStyle.Shadow);

        PixelText versus = NewText("V", pageRoot, Vector2.zero, MiddleLeft);
        versus.Set("V", RetroStyle.Yellow, RetroStyle.Orange, size, 1, RetroStyle.Shadow);

        PixelText awayName = NewText("Away", pageRoot, Vector2.zero, MiddleLeft);
        awayName.Set(away.name, awayColour, RetroStyle.Darker(awayColour), size, 1, RetroStyle.Shadow);

        float gap = size * 8f;
        float total = badgeWidth * 2f + homeName.Size.x + versus.Size.x + awayName.Size.x + gap * 4f;
        float x = Mathf.Round(-total / 2f);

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

    void BuildHowTo()
    {
        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.5f);

        NewPanel(new Vector2(0f, -20f), new Vector2(1300f, 860f), 0.92f);
        PageTitle("HOW TO PLAY", 462f, 9);

        // 20 lines: just inside the panel's top border, clear of BACK
        PixelText rules = NewText("Rules", pageRoot, new Vector2(0f, 28f), Middle);
        rules.Set(HowToPlayText, RetroStyle.White, RetroStyle.Darker(RetroStyle.White, 0.15f),
            4, 1, RetroStyle.Shadow, false, 0f);

        AddButton("BACK", -385f, 500f, ReturnFromHowTo);
    }

    void BuildPause()
    {
        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.45f);

        NewPanel(Vector2.zero, new Vector2(900f, 640f), 0.9f);
        PageTitle("PAUSED", 255f, 10);
        ScoreLine(155f, 5, 820f);

        MatchManager match = MatchManager.Instance;

        if (match != null)
        {
            string half =
                match.currentState == MatchManager.MatchState.SecondHalf
                ? "SECOND HALF"
                : "FIRST HALF";

            PixelText clock = NewText("Clock", pageRoot, new Vector2(0f, 100f), Middle);
            clock.Set(half + "   " + match.GetMatchTime(), RetroStyle.Green,
                RetroStyle.Darker(RetroStyle.Green), 4, 1, RetroStyle.Shadow, false, 0.5f);
        }

        float y = 20f;

        AddButton("RESUME", y, 700f, ClosePage);
        y -= 60f;

        // A career match can't be started again: leaving it means the
        // rest is simulated
        if (playingCareer)
        {
            AddButton("HOW TO PLAY", y, 700f, OpenHowTo);
            y -= 60f;

            AddButton("LEAVE MATCH", y, 700f, LeaveCareerMatch);
            y -= 60f;
        }
        else
        {
            AddButton("RESTART MATCH", y, 700f, () => Reload(true));
            y -= 60f;

            AddButton("HOW TO PLAY", y, 700f, OpenHowTo);
            y -= 60f;

            AddButton("MAIN MENU", y, 700f, () => Reload(false));
            y -= 60f;
        }

        AddButton("QUIT GAME", y, 700f, Quit);

        Hint(playingCareer ? "LEAVE AND THE REST OF THE MATCH IS SIMULATED" : "ESC TO CARRY ON", -365f);
    }

    void BuildHalfTime()
    {
        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.35f);

        NewPanel(Vector2.zero, new Vector2(1000f, 520f), 0.9f);
        PageTitle("HALF TIME", 175f, 12);
        ScoreLine(45f, 8, 920f);

        AddButton("START SECOND HALF", -85f, 800f, StartSecondHalf);

        if (playingCareer)
            AddButton("LEAVE MATCH", -147f, 800f, LeaveCareerMatch);
        else
            AddButton("MAIN MENU", -147f, 800f, () => Reload(false));
    }

    void BuildFullTime()
    {
        dimmer.color = RetroStyle.WithAlpha(Color.black, 0.35f);

        NewPanel(Vector2.zero, new Vector2(1000f, 640f), 0.9f);
        PageTitle("FULL TIME", 235f, 12);
        ScoreLine(105f, 8, 920f);

        string result = ResultText(out Color colour);

        flashText = NewText("Result", pageRoot, new Vector2(0f, 15f), Middle);
        flashText.Set(result, colour, RetroStyle.Darker(colour),
            FitSize(result, 7, 920f), 1, RetroStyle.Shadow, false, 0.5f);

        // A career match's result is in: on to the round's other results
        if (playingCareer)
        {
            AddButton("CONTINUE", -90f, 800f, () => ReloadInto(Page.Result), null, RetroStyle.Yellow);
            AddButton("QUIT GAME", -152f, 800f, Quit);
            return;
        }

        AddButton("PLAY AGAIN", -90f, 800f, () => Reload(true));
        AddButton("MAIN MENU", -152f, 800f, () => Reload(false));
        AddButton("QUIT GAME", -214f, 800f, Quit);
    }

    // "NORTH LONDON FC 2 - 1 BLUE": the home club first, each club in its
    // own colour. Shrinks to fit width; very long names use the codes.
    void ScoreLine(float y, int size, float width)
    {
        MatchManager match = MatchManager.Instance;

        TeamTagging.Team homeSide = Clubs.HomeSide;
        TeamTagging.Team awaySide = TurnManager.Other(homeSide);

        ScoreLine(y, size, width,
            Clubs.ClubOn(homeSide), Clubs.TextColour(homeSide), GoalsFor(match, homeSide),
            Clubs.ClubOn(awaySide), Clubs.TextColour(awaySide), GoalsFor(match, awaySide));
    }

    // The same for any two clubs and score
    void ScoreLine(float y, int size, float width,
        Club homeClub, Color homeColour, int homeGoals,
        Club awayClub, Color awayColour, int awayGoals)
    {
        string home = homeClub.name;
        string away = awayClub.name;
        string score = homeGoals + " - " + awayGoals;

        int fit = ScoreLineSize(home, score, away, size, width);

        if (fit < 0)
        {
            home = homeClub.code;
            away = awayClub.code;
            fit = Mathf.Max(3, ScoreLineSize(home, score, away, size, width));
        }

        PixelText homeName = NewText("Home", pageRoot, Vector2.zero, MiddleLeft);
        homeName.Set(home, homeColour, RetroStyle.Darker(homeColour), fit, 1, RetroStyle.Shadow);

        PixelText scoreText = NewText("Score", pageRoot, Vector2.zero, MiddleLeft);
        scoreText.Set(score, RetroStyle.Yellow, RetroStyle.Orange, fit, 1, RetroStyle.Shadow);

        PixelText awayName = NewText("Away", pageRoot, Vector2.zero, MiddleLeft);
        awayName.Set(away, awayColour, RetroStyle.Darker(awayColour), fit, 1, RetroStyle.Shadow);

        float gap = fit * 10f;
        float total = homeName.Size.x + scoreText.Size.x + awayName.Size.x + gap * 2f;
        float x = Mathf.Round(-total / 2f);

        homeName.Rect.anchoredPosition = new Vector2(x, y);
        x += homeName.Size.x + gap;

        scoreText.Rect.anchoredPosition = new Vector2(x, y);
        x += scoreText.Size.x + gap;

        awayName.Rect.anchoredPosition = new Vector2(x, y);
    }

    // The biggest size (up to size, down to 3) at which the score line
    // fits width, or -1 if it doesn't fit at all
    static int ScoreLineSize(string home, string score, string away, int size, float width)
    {
        int columns =
            PixelFont.Measure(home, 1).x +
            PixelFont.Measure(score, 1).x +
            PixelFont.Measure(away, 1).x;

        for (int fit = size; fit >= 3; fit--)
        {
            if (columns * fit + fit * 20f <= width)
                return fit;
        }

        return -1;
    }

    static int GoalsFor(MatchManager match, TeamTagging.Team side)
    {
        if (match == null)
            return 0;

        return side == TeamTagging.Team.Red ? match.redScore : match.blueScore;
    }

    string ResultText(out Color colour)
    {
        MatchManager match = MatchManager.Instance;

        int red = match != null ? match.redScore : 0;
        int blue = match != null ? match.blueScore : 0;

        if (red == blue)
        {
            colour = RetroStyle.Yellow;
            return "IT'S A DRAW";
        }

        TeamTagging.Team winner =
            red > blue ? TeamTagging.Team.Red : TeamTagging.Team.Blue;

        if (match != null && match.playAgainstComputer)
        {
            bool won = winner != match.computerTeam;

            colour = won ? RetroStyle.Green : RetroStyle.RedTeam;
            return won ? "YOU WIN!" : "YOU LOSE!";
        }

        colour = Clubs.TextColour(winner);
        return Clubs.NameOf(winner) + " WIN!";
    }

    // ---------------- What the rows do ----------------

    void StartMatch()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null)
            return;

        ApplySettingsToMatch();

        // Toss a coin for the kick-off
        match.firstHalfKickOff =
            UnityEngine.Random.value < 0.5f
            ? TeamTagging.Team.Red
            : TeamTagging.Team.Blue;

        MatchSettings.Save();

        MatchStarted = true;
        ClosePage();

        match.BeginMatch();
    }

    void StartSecondHalf()
    {
        ClosePage();

        if (MatchManager.Instance != null)
            MatchManager.Instance.StartSecondHalf();
    }

    void OpenHowTo()
    {
        howToReturn = page;
        ShowPage(Page.HowTo);
    }

    void ReturnFromHowTo()
    {
        selectOnOpen = "HOW TO PLAY";
        ShowPage(howToReturn);
    }

    void Back()
    {
        switch (page)
        {
            case Page.Teams:
                RetroAudio.Back();
                ShowPage(Page.Title);
                break;

            case Page.Setup:
                RetroAudio.Back();
                ShowPage(Page.Teams);
                break;

            case Page.HowTo:
                RetroAudio.Back();
                ReturnFromHowTo();
                break;

            case Page.Pause:
                RetroAudio.Back();
                ClosePage();
                break;

            default:
                BackFromCareerPage();
                break;
        }
    }

    // Loads the match afresh: straight into a new match, or the title
    void Reload(bool straightIntoMatch)
    {
        RememberFormation();
        MatchSettings.Save();
        MatchSettings.SkipTitle = straightIntoMatch;

        if (CareerStore.Data != null)
            CareerStore.Save();

        Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Loads the scene afresh and opens a career page
    void ReloadInto(Page next)
    {
        openOnLoad = next;
        Reload(false);
    }

    void Quit()
    {
        RememberFormation();
        MatchSettings.Save();

        // A career match part-way: its score so far is kept
        SnapshotCareerMatch();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // A formation picked during the match (Tactics panel) is kept
    void RememberFormation()
    {
        if (!MatchStarted || TacticsManager.Instance == null)
            return;

        if (playingCareer && CareerStore.Data != null)
            CareerStore.Data.formation = (int)TacticsManager.Instance.currentFormation;
        else
            MatchSettings.Formation = TacticsManager.Instance.currentFormation;
    }

    // The formation for this match: the career's own in a career match
    TacticsManager.FormationType FormationNow()
    {
        if (CareerStore.Match != null && CareerStore.Data != null)
            return (TacticsManager.FormationType)CareerStore.Data.formation;

        return MatchSettings.Formation;
    }

    void ApplySettingsToMatch()
    {
        MatchManager match = MatchManager.Instance;
        bool career = CareerStore.Match != null && CareerStore.Data != null;

        if (match != null)
        {
            match.playAgainstComputer = career || MatchSettings.OnePlayer;
            match.computerTeam = TurnManager.Other(MatchSettings.HumanTeam);
            match.computerSkill = MatchSettings.ComputerSkill;
            match.computerKeeperSkill = MatchSettings.ComputerKeeperSkill;
            match.matchLengthMinutes = career ? CareerStore.Data.matchMinutes : MatchSettings.MatchMinutes;
            match.goalReplays = MatchSettings.Replays;
        }

        ApplyClubs();
        SetFormation(false);
    }

    // The chosen clubs take the pitch: their kits on the figures and
    // plates, their codes on the scoreboard, and the opponent's stars
    // deciding how well the computer plays. Done again whenever a club or
    // kit is changed. showClash: leave clashing kits as chosen, so team
    // select can say so; otherwise the opponent changes kit.
    void ApplyClubs(bool showClash = false)
    {
        // A career match has its own clubs, ground and opponent
        if (CareerStore.Match != null && CareerStore.Data != null)
        {
            ApplyCareerClubs(CareerStore.Data, CareerStore.Match);
            return;
        }

        Clubs.SetMatch(
            MatchSettings.Home,
            MatchSettings.Away,
            MatchSettings.HumanTeam,
            MatchSettings.HomeInAway,
            MatchSettings.AwayInAway,
            !showClash);

        StadiumBuilder.Venue = null;

        if (PlayerFigures.Instance != null)
            PlayerFigures.Instance.ApplyKits();

        // The home club's ground, with the visitors' fans in their colours
        if (StadiumBuilder.Instance != null)
            StadiumBuilder.Instance.Refresh();

        if (UIManager.Instance != null)
            UIManager.Instance.RefreshScoreboard();

        MatchManager match = MatchManager.Instance;

        if (match != null)
        {
            match.computerSkill = MatchSettings.ComputerSkill;
            match.computerKeeperSkill = MatchSettings.ComputerKeeperSkill;
        }

        // The computer (the away club: you're at home) picks its own
        // formation, by its habit and its stars against yours. In a
        // two-player match both sides use the chosen one.
        if (TacticsManager.Instance != null)
        {
            TeamTagging.Team computer = TurnManager.Other(MatchSettings.HumanTeam);
            Club them = Clubs.ClubOn(computer);
            Club you = Clubs.ClubOn(MatchSettings.HumanTeam);

            TacticsManager.Instance.SetComputer(
                MatchSettings.OnePlayer,
                computer,
                ComputerTactics.Lean(them.code, them.stars, you.stars, -1));
        }
    }

    // Your team uses the chosen formation (and so does the other side in
    // a two-player match; the computer picks its own) - straight away if
    // moveNow, otherwise from the next kick-off
    void SetFormation(bool moveNow)
    {
        SetFormation(FormationNow(), moveNow);
    }

    void SetFormation(TacticsManager.FormationType formation, bool moveNow)
    {
        TacticsManager tactics = TacticsManager.Instance;

        if (tactics == null)
            return;

        switch (formation)
        {
            case TacticsManager.FormationType.F433:
                tactics.ChangeTo433();
                break;

            case TacticsManager.FormationType.F352:
                tactics.ChangeTo352();
                break;

            case TacticsManager.FormationType.F532:
                tactics.ChangeTo532();
                break;

            default:
                tactics.ChangeTo442();
                break;
        }

        if (moveNow)
            tactics.ApplyCurrentFormation();
    }

    // ---------------- Rows ----------------

    Row AddButton(
        string label,
        float y,
        float width,
        Action activate,
        string help = null,
        Color? colour = null)
    {
        Row row = new Row
        {
            label = label,
            activate = activate,
            help = help,
            labelColour = colour ?? RetroStyle.White
        };

        BuildRow(row, y, width);

        return row;
    }

    Row AddSetting(
        string label,
        float y,
        Func<string> value,
        Action<int> change,
        string help,
        Func<bool> available = null)
    {
        Row row = new Row
        {
            label = label,
            isSetting = true,
            value = value,
            change = change,
            help = help,
            available = available
        };

        BuildRow(row, y, SettingWidth);

        return row;
    }

    // A setting that shows just its value, centred on x, with arrows at
    // the ends of its bar (team select)
    Row AddPicker(
        float x,
        float y,
        float width,
        Func<string> value,
        Action<int> change,
        Func<string> help,
        Func<bool> available = null)
    {
        Row row = new Row
        {
            label = "",
            isSetting = true,
            picker = true,
            value = value,
            change = change,
            helpNow = help,
            available = available
        };

        BuildRow(row, y, width, x);

        return row;
    }

    void BuildRow(Row row, float y, float width, float x = 0f)
    {
        rows.Add(row);

        // The bar lights up when the row is chosen, and catches the mouse
        row.bar = NewImage(row.label, pageRoot, RetroStyle.Clear, true);

        RectTransform bar = row.bar.rectTransform;
        bar.anchoredPosition = new Vector2(x, y);
        bar.sizeDelta = new Vector2(width, RowHeight);

        MenuRowHandler handler = row.bar.gameObject.AddComponent<MenuRowHandler>();
        handler.onHover = () => Hover(row);
        handler.onClick = right => Click(row, right ? -1 : 1);

        if (row.picker)
        {
            row.labelText = NewText("Label", bar, Vector2.zero, Middle);
            row.valueText = NewText("Value", bar, Vector2.zero, Middle);
            row.leftArrow = NewArrow(row, -1, -width / 2f + 30f);
            row.rightArrow = NewArrow(row, 1, width / 2f - 30f);
        }
        else if (row.isSetting || row.isText)
        {
            // The value in the right-hand part of the bar, between its
            // arrows (closer together on a narrower bar)
            float gap = ArrowGap * Mathf.Min(1f, width / SettingWidth);
            float centre = width / 2f - 60f - gap;

            row.valueRoom = gap * 2f - 70f;
            row.labelText = NewText("Label", bar, new Vector2(-width / 2f + 36f, 0f), MiddleLeft);
            row.valueText = NewText("Value", bar, new Vector2(centre, 0f), Middle);

            if (row.isSetting)
            {
                row.leftArrow = NewArrow(row, -1, centre - gap);
                row.rightArrow = NewArrow(row, 1, centre + gap);
            }
        }
        else
        {
            row.labelText = NewText("Label", bar, Vector2.zero, Middle);
        }
    }

    // The < and > beside a setting, which can be clicked
    PixelText NewArrow(Row row, int direction, float x)
    {
        Image hit = NewImage(direction < 0 ? "Left" : "Right",
            row.bar.rectTransform, RetroStyle.Clear, true);

        hit.rectTransform.anchoredPosition = new Vector2(x, 0f);
        hit.rectTransform.sizeDelta = new Vector2(80f, RowHeight);

        MenuRowHandler handler = hit.gameObject.AddComponent<MenuRowHandler>();
        handler.onHover = () => Hover(row);
        handler.onClick = right => Click(row, direction);

        return NewText("Arrow", hit.rectTransform, Vector2.zero, Middle);
    }

    void RefreshRows()
    {
        for (int i = 0; i < rows.Count; i++)
            DrawRow(rows[i], i == selected);

        if (helpText != null)
        {
            string help = rows.Count > 0 ? rows[selected].Help : null;

            helpText.Set(help ?? "", RetroStyle.Cyan, RetroStyle.Darker(RetroStyle.Cyan),
                4, 1, RetroStyle.Shadow, false, 0.5f);
        }

        if (teamViews.Count > 0)
            RefreshTeamViews();

        // Career pages redraw what depends on their settings
        onRefresh?.Invoke();
    }

    void DrawRow(Row row, bool isSelected)
    {
        bool available = row.Available;

        Color colour =
            isSelected ? RetroStyle.Navy :
            available ? row.labelColour :
            RetroStyle.Grey;

        // No shadow on the bright bar (still the same size, so the
        // text doesn't jump)
        Color shadow = isSelected ? RetroStyle.Clear : RetroStyle.Shadow;

        string label = row.Label;
        float labelRoom = row.isSetting || row.isText ? row.bar.rectTransform.sizeDelta.x - row.valueRoom - 180f : row.bar.rectTransform.sizeDelta.x - 40f;

        row.labelText.Set(label, colour, RetroStyle.Darker(colour, 0.2f),
            row.picker ? TextSize : Mathf.Min(row.labelSize, FitSize(label, row.labelSize, labelRoom)), 1, shadow);

        if (row.isSetting || row.isText)
        {
            Color valueColour =
                isSelected ? RetroStyle.Navy :
                !available ? RetroStyle.Grey :
                row.valueColourNow != null ? row.valueColourNow() :
                row.valueColour;

            // Long values (club names) shrink to fit between the arrows
            string value = row.value != null ? row.value() ?? "" : "";

            // A name being typed has a cursor; an empty one says so
            if (row.isText)
                value = isSelected ? value + "_" : value.Length > 0 ? value : "...";

            float room =
                row.picker
                ? row.bar.rectTransform.sizeDelta.x - 130f
                : row.valueRoom;

            row.valueText.Set(value, valueColour, RetroStyle.Darker(valueColour, 0.2f),
                FitSize(value, row.valueSize, room), 1, shadow);

            // The arrows only show on the chosen row
            if (row.isSetting)
            {
                row.leftArrow.Set(isSelected ? "<" : "", colour, colour, TextSize, 1, shadow);
                row.rightArrow.Set(isSelected ? ">" : "", colour, colour, TextSize, 1, shadow);
            }
        }

        if (!isSelected)
            row.bar.color = RetroStyle.Clear;
    }

    // Puts a pixel-art texture in an image, drawn scale times its size,
    // and tidies away the one it replaces
    void ShowPixelArt(RawImage image, Texture2D texture, float scale)
    {
        if (image == null)
            return;

        if (image.texture is Texture2D old && pageTextures.Remove(old))
            Destroy(old);

        image.texture = texture;
        image.enabled = texture != null;

        if (texture == null)
            return;

        pageTextures.Add(texture);

        image.rectTransform.sizeDelta =
            new Vector2(texture.width * scale, texture.height * scale);
    }

    void Hover(Row row)
    {
        int index = rows.IndexOf(row);

        if (index < 0 || index == selected || !row.Available)
            return;

        selected = index;

        RetroAudio.Move();
        RefreshRows();
    }

    void Click(Row row, int direction)
    {
        int index = rows.IndexOf(row);

        if (index < 0 || pageTime < 0.15f || !row.Available)
            return;

        if (index != selected)
        {
            selected = index;
            RefreshRows();
        }

        // Clicking a name row just picks it, ready for typing
        if (row.isText)
            return;

        if (row.isSetting)
            ChangeSelected(direction);
        else
            ActivateSelected();
    }

    void MoveSelection(int direction)
    {
        if (rows.Count == 0)
            return;

        int next = selected;

        // Skip rows that are greyed out
        for (int tries = 0; tries < rows.Count; tries++)
        {
            next = Wrap(next + direction, rows.Count);

            if (rows[next].Available)
                break;
        }

        if (next == selected)
            return;

        selected = next;

        RetroAudio.Move();
        RefreshRows();
    }

    void ChangeSelected(int direction)
    {
        if (rows.Count == 0)
            return;

        Row row = rows[selected];

        if (!row.isSetting || !row.Available || row.change == null)
            return;

        row.change(direction);

        RetroAudio.Change();
        RefreshRows();
    }

    void ActivateSelected()
    {
        if (rows.Count == 0)
            return;

        Row row = rows[selected];

        if (!row.Available)
            return;

        // Enter on a setting steps it on
        if (row.isSetting)
        {
            // On team select it means "these teams", and carries on
            if (page == Page.Teams)
            {
                if (!Clubs.KitsClash)
                    RetroAudio.Select();

                ContinueFromTeams();
                return;
            }

            ChangeSelected(1);
            return;
        }

        RetroAudio.Select();
        row.activate?.Invoke();
    }

    // ---------------- Small helpers ----------------

    CanvasGroup Hud()
    {
        if (hud != null)
            return hud;

        Canvas canvas = HudCanvas();

        if (canvas == null)
            return null;

        hud = canvas.GetComponent<CanvasGroup>();

        if (hud == null)
            hud = canvas.gameObject.AddComponent<CanvasGroup>();

        return hud;
    }

    // The scene's own canvas, found through the texts UIManager uses
    static Canvas HudCanvas()
    {
        UIManager ui = UIManager.Instance;

        if (ui == null)
            return null;

        TMP_Text[] texts =
        {
            ui.scoreboardText,
            ui.possessionText,
            ui.matchClockText,
            ui.restartText
        };

        foreach (TMP_Text text in texts)
        {
            if (text != null && text.canvas != null)
                return text.canvas.rootCanvas;
        }

        return null;
    }

    // The biggest text size, up to size, at which text fits width
    static int FitSize(string text, int size, float width)
    {
        int columns = PixelFont.Measure(text, 1).x;

        for (int fit = size; fit > 2; fit--)
        {
            if (columns * fit <= width)
                return fit;
        }

        return 2;
    }

    static string OnOff(bool on)
    {
        return on ? "ON" : "OFF";
    }

    static string FormationName(TacticsManager.FormationType formation)
    {
        switch (formation)
        {
            case TacticsManager.FormationType.F433: return "4-3-3";
            case TacticsManager.FormationType.F352: return "3-5-2";
            case TacticsManager.FormationType.F532: return "5-3-2";
            default: return "4-4-2";
        }
    }

    // The formation row's help. Against the computer you only pick yours:
    // it picks its own, and this says what it'll start in (by its club's
    // code if the full name would make the line wider than width).
    static string FormationHelp(float width)
    {
        TacticsManager tactics = TacticsManager.Instance;

        if (tactics == null || !tactics.computerPicksOwn)
            return "HOW BOTH TEAMS LINE UP";

        Club them = Clubs.ClubOn(tactics.computerTeam);
        string start = " START IN " + FormationName(tactics.computerFormation);
        string help = "HOW YOU LINE UP. " + them.name + start;

        // The help line is written at size 4
        if (PixelFont.Measure(help, 1).x * 4 > width)
            help = "HOW YOU LINE UP. " + them.code + start;

        return help;
    }

    static int Wrap(int value, int count)
    {
        return ((value % count) + count) % count;
    }

    // The next (or previous) option after current
    static int Step(int[] options, int current, int change)
    {
        int index = Array.IndexOf(options, current);

        if (index < 0)
            index = 0;

        return options[Wrap(index + change, options.Length)];
    }

    Canvas NewCanvas(string name, int order, bool clickable)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));

        int uiLayer = LayerMask.NameToLayer("UI");

        if (uiLayer >= 0)
            go.layer = uiLayer;

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;

        // Laid out for 1920 x 1080 and scaled to fit the screen
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (clickable)
            go.AddComponent<GraphicRaycaster>();

        return canvas;
    }

    RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;

        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Middle;
        rect.anchorMax = Middle;
        rect.pivot = Middle;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;

        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    Image NewImage(string name, Transform parent, Color colour, bool catchesMouse)
    {
        RectTransform rect = NewRect(name, parent);

        Image image = rect.gameObject.AddComponent<Image>();
        image.color = colour;
        image.raycastTarget = catchesMouse;

        return image;
    }

    // A crisp (unsmoothed) image for small pixel art, centred on position
    RawImage NewPixelImage(string name, Transform parent, Vector2 position)
    {
        RectTransform rect = NewRect(name, parent);
        rect.anchoredPosition = position;

        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        image.enabled = false;

        return image;
    }

    RawImage NewRawImage(string name, Transform parent, Texture texture)
    {
        RectTransform rect = NewRect(name, parent);
        Stretch(rect);

        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;

        return image;
    }

    PixelText NewText(string name, Transform parent, Vector2 position, Vector2 pivot)
    {
        PixelText text = PixelText.Create(name, parent);

        RectTransform rect = text.Rect;
        rect.anchorMin = Middle;
        rect.anchorMax = Middle;
        rect.pivot = pivot;
        rect.anchoredPosition = position;

        return text;
    }

    // A see-through dark box with a chunky double border
    void NewPanel(Vector2 position, Vector2 size, float opacity)
    {
        Image panel = NewImage("Panel", pageRoot,
            RetroStyle.WithAlpha(RetroStyle.Navy, opacity), false);

        RectTransform rect = panel.rectTransform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        RetroStyle.AddBorder(rect, RetroStyle.Yellow, 6f, 0f);
        RetroStyle.AddBorder(rect, RetroStyle.Orange, 2f, 12f);
    }

    void PageTitle(string text, float y, int size)
    {
        PixelText title = NewText("Title", pageRoot, new Vector2(0f, y), Middle);
        title.Set(text, RetroStyle.Yellow, RetroStyle.Orange, size, 1, RetroStyle.Shadow,
            true, 0.5f, RetroStyle.Ink);
    }

    void Hint(string text, float y)
    {
        PixelText hint = NewText("Hint", pageRoot, new Vector2(0f, y), Middle);
        hint.Set(text, Color.Lerp(RetroStyle.Grey, RetroStyle.White, 0.4f), 3);
    }
}
