using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>An item at the Fairy's Rest: a permanent upgrade, or a consumable that can be bought again.</summary>
public class Upgrade
{
    public string id, name, description;
    public int cost;
    public bool owned;       // permanent upgrades: bought once for the whole run
    public bool consumable;  // offered again once its effect is over (GameManager.IsActive)
    public Sprite icon;      // overrides UiArt.UpgradeIcon(id) when set

    // Leveled upgrades (maxLevel > 0) can be bought again until maxed; each level costs costStep more.
    public int level, maxLevel, costStep;
    public bool Leveled => maxLevel > 0;
    /// <summary>What the next purchase costs.</summary>
    public int Price => cost + level * costStep;
}

/// <summary>One day of the week: how much harder it is than Monday.</summary>
[System.Serializable]
public class DayRule
{
    public string name;       // "MONDAY"
    public string shortName;  // "MON", shown in the HUD
    [TextArea] public string intro;
    [Tooltip("Multiplies every jinx's time limit (lower = the gaze arrives sooner).")]
    public float gazeScale = 1f;
    [Tooltip("Multiplies the time between jinxes (lower = more of them).")]
    public float intervalScale = 1f;
    [Tooltip("Extra jinxes allowed on screen at once.")]
    public int extraConcurrent;
}

/// <summary>
/// Owns clover, luck, upgrades and the flow of the week: each day is slots -> fairy's rest -> a nightly
/// lottery, and Friday night draws the week's big ticket from the luck of all three days.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    [Header("Day")]
    public TimeSlotData[] slots;

    [Header("Week")]
    [Tooltip("The days played in order. Clover and upgrades carry over; luck starts at 50% each morning.")]
    public DayRule[] days =
    {
        new DayRule
        {
            name = "MONDAY", shortName = "MON",
            intro = "Just an ordinary Monday.",
        },
        new DayRule
        {
            name = "WEDNESDAY", shortName = "WED",
            intro = "Midweek. Everything moves a little faster,\nand new jinxes start turning up.",
            gazeScale = 0.88f, intervalScale = 0.85f,
        },
        new DayRule
        {
            name = "FRIDAY THE 13TH", shortName = "FRI 13",
            intro = "The unluckiest day of the year.\nFaster gazes, more jinxes at once.\nTonight's ticket is the big one.",
            gazeScale = 0.78f, intervalScale = 0.75f, extraConcurrent = 1,
        },
    };

    [Header("Art")]
    [Tooltip("Clover icon (Assets/Art/Aseprite/Clover.aseprite). Optional: placeholders are used when empty.")]
    public Sprite cloverSprite;
    [Tooltip("Protagonist sprites (Assets/Data/ProtagonistArt.asset). Optional: placeholders are used when empty.")]
    public ProtagonistArt heroArt;
    [Tooltip("Fairy cursor sprites (Assets/Data/FairyArt.asset). Optional: placeholder dots are used when empty.")]
    public FairyArt fairyArt;
    [Tooltip("Cover hand, drag handles, drop zone, lucky aura, gaze dot (Assets/Data/InteractionArt.asset). Optional.")]
    public InteractionArt interactionArt;
    [Tooltip("Luck sparkle, burst / tail particles, ring flash (Assets/Data/EffectArt.asset). Optional.")]
    public EffectArt effectArt;
    [Tooltip("Pixel font and UI frames (Assets/Data/UiArt.asset). Optional: built-in font and flat boxes when empty.")]
    public UiArt uiArt;

    [Header("Tuning")]
    public int cloverPerSparkle = 1;
    public int cloverPerBlock = 3;
    public float swiftWingsBonus = 0.5f;
    [Tooltip("Luck % thresholds for the lottery grade.")]
    public float gradeS = 90f, gradeA = 70f, gradeB = 40f;

    public int Clover { get; private set; }
    public readonly List<Upgrade> Upgrades = new List<Upgrade>
    {
        new Upgrade { id = "bighand", name = "Big Hand", description = "Click area on jinxes and handles +30%", cost = 20 },
        // Descriptions of items whose numbers are tunable below are written by RefreshShopText.
        new Upgrade { id = "wings", name = "Swift Wings", cost = 35 },
        new Upgrade { id = "eye", name = "Lucky Eye", description = "Lucky signs get a green outline today", cost = 25, consumable = true },
        new Upgrade { id = "charm", name = "Clover Charm", description = "Auto-blocks 1 jinx per time slot", cost = 60 },
        new Upgrade { id = "palm", name = "Steady Palm", description = "HOLD covered before the gaze = blocked at once", cost = 50 },
        new Upgrade { id = "streak", name = "Lucky Streak", cost = 45 },
        // Leveled: one level per visit until maxed.
        new Upgrade { id = "hourglass", name = "Fever Hourglass", cost = 30, costStep = 15, maxLevel = 3 },
        new Upgrade { id = "goldstar", name = "Star Magnet", cost = 25, costStep = 15, maxLevel = 3 },
        new Upgrade { id = "pouch", name = "Clover Pouch", cost = 45, costStep = 25, maxLevel = 3 },
        // Consumables: hidden from the shop while their effect is still running.
        new Upgrade { id = "coffee", name = "Morning Coffee", cost = 15, consumable = true },
        new Upgrade { id = "sparecharm", name = "Spare Charm", description = "Auto-blocks 1 more jinx, kept until used", cost = 20, consumable = true },
        new Upgrade { id = "ticket", name = "Lucky Ticket", cost = 40, consumable = true },
        new Upgrade { id = "horseshoe", name = "Horseshoe", description = "Forgives 1 covered lucky sign today", cost = 30, consumable = true },
    };

    [Tooltip("How many items the Fairy's Rest offers at a time, picked at random from what is still for sale.")]
    public int shopOffers = 3;
    [Tooltip("Morning Coffee: extra share of each jinx's time limit for the rest of the day.")]
    public float coffeeSlowdown = 0.15f;
    [Tooltip("Lucky Ticket: luck points added to that night's draw.")]
    public float ticketLuck = 5f;
    [Tooltip("Clover Pouch: extra clover per sparkle, per level.")]
    public int pouchClover = 1;
    [Tooltip("Lucky Streak: jinxes blocked in a row for each bonus.")]
    public int streakLength = 3;
    [Tooltip("Lucky Streak: clover paid out for each full streak.")]
    public int streakClover = 5;

    [Header("Fever Time")]
    [Tooltip("Base length of Fever Time in seconds. The slot clock, jinx spawns and every gaze stop meanwhile.")]
    public float feverDuration = 10f;
    [Tooltip("Fever Hourglass: seconds added per level.")]
    public float feverTimeStep = 3f;
    [Tooltip("Chance that a sparkle spawns as a golden Fever Star instead (per sparkle).")]
    [Range(0f, 0.2f)] public float feverStarChance = 0.012f;
    [Tooltip("Star Magnet: Fever Star chance multiplier added per level (0.5 = x1.5, x2, x2.5).")]
    public float feverChanceStep = 0.5f;
    [Tooltip("No new Fever Star for this long after a fever ends.")]
    public float feverCooldown = 8f;

    // Six spawn cells to the right of the protagonist; each leaves room for drag handles and drop zones.
    static readonly Vector3[] Anchors =
    {
        new Vector3(-2.2f, 1.9f), new Vector3(2.4f, 1.9f), new Vector3(7.0f, 1.9f),
        new Vector3(-2.2f, -2.5f), new Vector3(2.4f, -2.5f), new Vector3(7.0f, -2.5f),
    };

    static readonly Vector3 HeroHome = new Vector3(-7.2f, -2.3f, 0);
    const float WalkSpeed = 6.5f;

    readonly List<JinxBlock> active = new List<JinxBlock>();
    readonly bool[] anchorUsed = new bool[Anchors.Length];
    readonly List<JinxData> encountered = new List<JinxData>();

    Camera cam;
    Transform camRig;   // pans between rooms; the camera inside it only shakes
    Protagonist hero;
    FairyCursor fairy;
    GameUI ui;
    SparkleSpawner sparkles;
    SpriteRenderer backdrop;
    Transform rooms;

    int good, total, blocked, missed;              // this day
    int weekGood, weekTotal;                       // all days so far
    readonly List<string> dayGrades = new List<string>();
    int day;                                       // index into days
    bool charmAvailable;
    bool shopOpen;
    int coffeeDay = -1;   // day the Morning Coffee was bought: slower gaze for the rest of that day
    int ticketDay = -1;   // day the Lucky Ticket was bought: luck bonus in that night's draw
    int eyeDay = -1;      // day the Lucky Eye was bought: lucky signs outlined for the rest of that day
    int spareCharms;      // Spare Charm auto-blocks not used yet
    int horseshoeDay = -1;  // day the Horseshoe was bought: forgives one covered lucky sign that day
    bool horseshoeReady;    // the Horseshoe bought today has not been used yet
    int streak;           // jinxes blocked in a row today (Lucky Streak)

    /// <summary>Clover a sparkle gives, with the Clover Pouch.</summary>
    int SparkleClover => cloverPerSparkle + pouchClover * Level("pouch");

    DayRule Today => days != null && days.Length > 0 ? days[Mathf.Clamp(day, 0, days.Length - 1)] : new DayRule { name = "", shortName = "" };
    bool LastDay => days == null || day >= days.Length - 1;

    // Slot clock shown in the HUD. Runs in Update so walking and waiting count too.
    bool clockRunning;
    float clockLeft;
    string clockSlot, clockIcon, clockPlace;

    /// <summary>Today's luck in percent. Starts at 50% each morning and converges on the share of correct calls.</summary>
    public float Luck => (good + 2f) / (total + 4f) * 100f;

    /// <summary>The whole week's luck, for Friday night's big draw.</summary>
    float WeekLuck => (weekGood + 2f) / (weekTotal + 4f) * 100f;

    bool Owns(string id) => Upgrades.Exists(u => u.id == id && u.owned);
    int Level(string id) => Upgrades.Find(u => u.id == id)?.level ?? 0;

    // ---------- Fever Time ----------

    float feverLeft, feverTotal, feverRest;
    int feverClover;

    /// <summary>Fever Time is running: the slot clock, jinx spawns and gazes are stopped, sparkles pour out.</summary>
    public bool InFever => feverLeft > 0f;

    /// <summary>True while game time is stopped for Fever Time (jinx timers check this).</summary>
    public static bool TimeStopped => I && I.InFever;

    public float FeverDuration => feverDuration + feverTimeStep * Level("hourglass");
    float FeverMultiplier(int level) => 1f + feverChanceStep * level;
    public float FeverStarChance => feverStarChance * FeverMultiplier(Level("goldstar"));

    /// <summary>
    /// The slot clock is running and has time left. After 0:00 the slot is only waiting for the last jinxes to
    /// leave, so Fever Time must not start (it would hold the slot open for its whole length).
    /// </summary>
    public bool SlotTimeLeft => clockRunning && clockLeft > 0f;

    /// <summary>Whether a sparkle may spawn as a Fever Star right now.</summary>
    public bool CanSpawnFeverStar => SlotTimeLeft && !InFever && feverRest <= 0f && !GameUI.MenuOpen;

    /// <summary>Whether a consumable's effect is still running (so the shop does not offer it again yet).</summary>
    public bool IsActive(Upgrade item)
    {
        switch (item.id)
        {
            case "coffee": return coffeeDay == day;
            case "sparecharm": return spareCharms > 0;
            case "ticket": return ticketDay == day;
            case "eye": return eyeDay == day;
            case "horseshoe": return horseshoeDay == day;
            default: return false;
        }
    }

    /// <summary>
    /// The items one visit to the Fairy's Rest offers: up to <see cref="shopOffers"/>, picked at random from the
    /// upgrades not owned yet and the consumables whose effect is over.
    /// </summary>
    List<Upgrade> PickShopOffers()
    {
        var forSale = Upgrades.FindAll(u => u.consumable ? !IsActive(u) : !u.owned);
        for (int i = forSale.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (forSale[i], forSale[j]) = (forSale[j], forSale[i]);
        }
        if (forSale.Count > shopOffers) forSale.RemoveRange(shopOffers, forSale.Count - shopOffers);
        return forSale;
    }

    void Awake()
    {
        I = this;
        UiArt.Current = uiArt;
        cam = Camera.main;
        camRig = new GameObject("CameraRig").transform;
        camRig.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        cam.transform.SetParent(camRig, true);
        Juice.Setup(cam);
        Sfx.Setup(cam);

        backdrop = Placeholder.Box(null, "Backdrop", new Vector2(19.2f, 10.8f), Color.white, -100);
        backdrop.enabled = false;

        hero = Protagonist.Create(HeroHome, heroArt);
        ui = new GameObject("GameUI").AddComponent<GameUI>();
        ui.Build(cam, cloverSprite);
        sparkles = new GameObject("Sparkles").AddComponent<SparkleSpawner>();
        sparkles.enabled = false;
        InteractionArt.Current = interactionArt;
        EffectArt.Current = effectArt;
        fairy = FairyCursor.Create(fairyArt);
    }

    void Start()
    {
        Codex.BeginRun();
        ui.CodexPages = BuildCodexPages();
        // Shop icons for the consumables that have no UI art of their own, borrowed from jinx entries:
        // the coffee cup, and the triple-seven price display for the Lucky Ticket.
        foreach (var page in ui.CodexPages)
            foreach (var j in page.entries)
            {
                if (j.name == "Jinx_Coffee") Upgrades.Find(u => u.id == "coffee").icon = j.sprite;
                if (j.name == "Jinx_Vending_777") Upgrades.Find(u => u.id == "ticket").icon = j.sprite;
                if (j.name == "Jinx_Clock_711") Upgrades.Find(u => u.id == "hourglass").icon = j.sprite;
            }
        if (effectArt && effectArt.sparkle) Upgrades.Find(u => u.id == "goldstar").icon = effectArt.sparkle;
        RefreshShopText();
        RefreshHud();
        if (slots != null && slots.Length > 0) ApplyBackground(slots[0]);
        StageTitle();
        Sfx.Music("title");
        ui.ShowTitle(() => StartCoroutine(RunWeek()));
    }

    /// <summary>The jinx book's tabs: one per time slot, listing every jinx that slot can show.</summary>
    CodexPage[] BuildCodexPages()
    {
        var pages = new List<CodexPage>();
        if (slots == null) return pages.ToArray();
        foreach (var slot in slots)
        {
            var page = new CodexPage { title = slot.displayName };
            void Add(JinxData j) { if (j && !page.entries.Contains(j)) page.entries.Add(j); }
            if (slot.IsScripted)
                foreach (var station in slot.stations)
                    if (station.jinxes != null)
                        foreach (var e in station.jinxes) Add(e.jinx);
            if (slot.jinxes != null)
                foreach (var j in slot.jinxes) Add(j);
            if (page.entries.Count > 0) pages.Add(page);
        }
        return pages.ToArray();
    }

    /// <summary>Monday to Friday: each day, then its lottery night. The last night ends the run.</summary>
    IEnumerator RunWeek()
    {
        int dayCount = days != null && days.Length > 0 ? days.Length : 1;
        for (day = 0; day < dayCount; day++)
        {
            if (day > 0)
            {
                // A new morning: the human is back in bed behind the day's card.
                StageTitle();
                Sfx.Music("title");
                bool go = false;
                ui.ShowDayIntro(day + 1, dayCount, Today.name, Today.intro, () => go = true);
                yield return new WaitUntil(() => go);
            }

            good = total = blocked = missed = streak = 0;
            encountered.Clear();
            int bookBefore = Codex.NewThisRun.Count;
            RefreshHud();

            yield return RunDay();

            bool next = false;
            ShowNight(Codex.NewThisRun.Count - bookBefore, () => next = true);
            if (LastDay) yield break; // PLAY AGAIN reloads the scene
            yield return new WaitUntil(() => next);
        }
    }

    /// <summary>
    /// The title plays over the day's first room: the protagonist is still asleep in bed, and
    /// "START THE DAY" wakes them right there (RunStations reuses the rooms built here).
    /// </summary>
    void StageTitle()
    {
        if (slots == null || slots.Length == 0 || !slots[0].IsScripted) return;
        var first = slots[0].stations[0];
        rooms = RoomBuilder.Build(slots[0]);
        camRig.position = new Vector3(RoomBuilder.Origin(0).x, 0f, 0f);
        hero.SetPajamas(first.pajamas);
        if (first.action == StationAction.WakeUp) hero.LieDown(RoomBuilder.Origin(0) + (Vector3)first.startSpot);
        else hero.ResetPose(RoomBuilder.Origin(0) + (Vector3)first.heroSpot);
    }

    IEnumerator RunDay()
    {
        // day1 / day2 / day3 if those files exist (e.g. a tenser Friday the 13th), else the shared day track.
        Sfx.Music($"day{day + 1}", "day");
        for (int i = 0; i < slots.Length; i++)
        {
            yield return RunSlot(slots[i]);
            if (i < slots.Length - 1)
            {
                shopOpen = true;
                ui.ShowShop(this, PickShopOffers(), () => shopOpen = false);
                yield return new WaitUntil(() => !shopOpen);
            }
        }
    }

    void Update()
    {
        if (InFever)
        {
            // Game time is stopped: only the fever's own timer runs.
            feverLeft -= Time.deltaTime;
            ui.SetFever(Mathf.Max(0f, feverLeft), feverTotal);
            if (feverLeft <= 0f) EndFever();
            return;
        }
        if (feverRest > 0f) feverRest -= Time.deltaTime;

        // A moving jinx (a rolling coin, a hopping magpie) can run into a sparkle that was clear of its spawn
        // spot; the sparkle would then take the clicks meant for the jinx.
        for (int i = 0; i < active.Count; i++)
            if (active[i].Moving)
            {
                sparkles.ClearCovered();
                break;
            }

        if (!clockRunning) return;
        clockLeft -= Time.deltaTime;
        ui.SetSlot(clockSlot, clockIcon, clockPlace, clockLeft);
    }

    /// <summary>Sets the HUD slot clock and shows it at once; with <paramref name="running"/> false it waits, full.</summary>
    void StartClock(TimeSlotData slot, string place, float seconds, bool running = true)
    {
        clockSlot = $"{Today.shortName} {slot.displayName}".Trim();
        clockIcon = slot.displayName; // the HUD icon is picked by the slot alone, without the day in front
        clockPlace = place;
        clockLeft = seconds;
        clockRunning = running;
        ui.SetSlot(clockSlot, clockIcon, clockPlace, clockLeft);
    }

    IEnumerator RunSlot(TimeSlotData slot)
    {
        ApplyBackground(slot);
        charmAvailable = Owns("charm");
        feverRest = 0f;
        sparkles.enabled = true;

        if (slot.IsScripted) yield return RunStations(slot);
        else yield return RunFree(slot);

        yield return new WaitUntil(() => active.Count == 0 && !InFever);
        clockRunning = false;
        sparkles.enabled = false;
        sparkles.Clear();
        ui.ShowMessage($"\"{slot.monologue}\"", 3f);
        yield return new WaitForSeconds(3f);
        ResetStage();
    }

    /// <summary>Free mode: jinxes from the slot's list appear at random spots on one screen.</summary>
    IEnumerator RunFree(TimeSlotData slot)
    {
        ui.ShowMessage($"{Today.name} - {slot.displayName}".TrimStart(' ', '-'), 2f);
        StartClock(slot, slot.place, slot.duration);

        float spawnTimer = 2.5f;
        int spawned = 0;
        while (clockLeft > 0f)
        {
            if (!InFever) spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                bool ok = active.Count < MaxOnScreen(slot) && SpawnFree(slot, spawned);
                if (ok) spawned++;
                spawnTimer = NextSpawnDelay(slot.spawnInterval, ok && active.Count < MaxOnScreen(slot));
            }
            yield return null;
        }
    }

    /// <summary>
    /// Scripted mode: the protagonist goes through the stations in order (e.g. bed -> bathroom -> kitchen -> door).
    /// Each station is a room with its own jinxes; the camera follows as the protagonist walks between them.
    /// </summary>
    IEnumerator RunStations(TimeSlotData slot)
    {
        var stations = slot.stations;
        if (!rooms) rooms = RoomBuilder.Build(slot); // the first slot's rooms already stand behind the title

        // Clock = time at every station + the walks between them. Each station ends at a fixed point on
        // that clock (not after a fixed duration), so a room that runs long (waking up, a jinx still
        // playing out) makes the next rooms shorter instead of making the whole morning longer.
        float planned = 0f;
        var deadlines = new float[stations.Length];
        for (int i = 0; i < stations.Length; i++)
        {
            if (i > 0) planned += RoomBuilder.RoomWidth / WalkSpeed;
            if (stations[i].action == StationAction.WakeUp) planned += 2f; // getting out of bed
            else if (i == 0 && WalksIn(stations[0]))
                planned += Mathf.Abs(stations[0].heroSpot.x - stations[0].startSpot.x) / WalkSpeed;
            planned += stations[i].duration;
            deadlines[i] = planned;
        }

        var first = stations[0];
        camRig.position = new Vector3(RoomBuilder.Origin(0).x, 0f, 0f);
        hero.SetPajamas(first.pajamas);
        if (first.action == StationAction.WakeUp) hero.LieDown(RoomBuilder.Origin(0) + (Vector3)first.startSpot);
        else if (WalksIn(first)) hero.ResetPose(RoomBuilder.Origin(0) + (Vector3)first.startSpot);
        else hero.ResetPose(RoomBuilder.Origin(0) + (Vector3)first.heroSpot);

        ui.ShowMessage($"{Today.name} - {slot.displayName}".TrimStart(' ', '-'), 2f);
        // The HUD is already up: fill the slot chip now (it was blank until the clock started) and start
        // counting once the slot's title has had a moment on screen.
        StartClock(slot, first.name, planned, running: false);
        yield return new WaitForSeconds(1.2f);
        clockRunning = true;

        for (int i = 0; i < stations.Length; i++)
        {
            var station = stations[i];
            var origin = RoomBuilder.Origin(i);
            var spot = origin + (Vector3)station.heroSpot;
            clockPlace = station.name;

            if (i > 0)
            {
                // Walk into the next room; the camera pans along.
                // The pan takes as long as the walk itself (which covers any height change too).
                var walk = hero.WalkTo(spot, WalkSpeed);
                float time = walk.Duration();
                camRig.DOMoveX(origin.x, time).SetEase(Ease.InOutSine);
                // Dressed for work halfway through the doorway (in a puff), or back into pajamas.
                if (station.pajamas != hero.InPajamas)
                {
                    bool pajamas = station.pajamas;
                    DOVirtual.DelayedCall(time * 0.5f, () => hero.SetPajamas(pajamas, true)).SetLink(hero.gameObject);
                }
                yield return walk.WaitForCompletion();
            }
            else if (WalksIn(station))
            {
                // First room: stroll in from off-screen (e.g. stepping out of the house).
                yield return hero.WalkTo(spot, WalkSpeed).WaitForCompletion();
            }

            ui.ShowMessage(station.name, 1.5f);
            if (station.action == StationAction.WakeUp)
                yield return hero.WakeUp(spot).WaitForCompletion();
            hero.SetBusy(station.action);

            // Only the jinxes this room has unlocked by today (new ones join on later days).
            var entries = station.jinxes == null
                ? new StationJinx[0]
                : System.Array.FindAll(station.jinxes, e => e != null && e.jinx && e.fromDay <= day + 1);
            var objects = GroupVariants(entries);
            var intro = IntroOrder(objects);
            lastObject = null;

            float spawnTimer = 1.2f;
            int spawned = 0;
            // Every room shows at least one of its jinxes, even if earlier rooms ate its time
            // (a room with nothing to show today must not hold the day up forever).
            while (planned - clockLeft < deadlines[i] || (spawned == 0 && entries.Length > 0))
            {
                if (!InFever) spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    bool ok = active.Count < MaxOnScreen(slot) && SpawnStation(objects, intro, origin);
                    if (ok) spawned++;
                    spawnTimer = NextSpawnDelay(station.spawnInterval, ok && active.Count < MaxOnScreen(slot));
                }
                yield return null;
            }

            // Let the last jinx of the room play out before moving on.
            yield return new WaitUntil(() => active.Count == 0);
            yield return new WaitForSeconds(0.4f);
        }

        var last = stations[stations.Length - 1];
        if (last.exitSpot != Vector2.zero)
        {
            hero.StopBusy();
            var door = RoomBuilder.Origin(stations.Length - 1) + (Vector3)last.exitSpot;
            yield return hero.ExitThrough(door, WalkSpeed * 0.7f).WaitForCompletion();
        }
    }

    static bool WalksIn(Station station) =>
        station.action != StationAction.WakeUp && station.startSpot != Vector2.zero;

    /// <summary>Back to the single-screen layout for the next slot.</summary>
    void ResetStage()
    {
        if (rooms) Destroy(rooms.gameObject);
        rooms = null;
        camRig.DOKill();
        camRig.position = Vector3.zero;
        hero.ResetPose(HeroHome);
    }

    void ApplyBackground(TimeSlotData slot)
    {
        cam.DOKill();
        cam.DOColor(slot.backgroundColor, 0.8f).SetEase(Ease.InOutSine);
        backdrop.enabled = slot.background;
        if (slot.background)
        {
            backdrop.sprite = slot.background;
            backdrop.transform.localScale = Vector3.one;
        }
    }

    bool SpawnFree(TimeSlotData slot, int index)
    {
        if (slot.jinxes == null || slot.jinxes.Length == 0) return false;

        // First pass introduces every entry in order, after that it is random (no duplicates on screen).
        JinxData data = index < slot.jinxes.Length ? slot.jinxes[index] : null;
        for (int tries = 0; tries < 10 && (data == null || active.Exists(a => a.Data == data)); tries++)
            data = slot.jinxes[Random.Range(0, slot.jinxes.Length)];
        if (data == null || active.Exists(a => a.Data == data)) return false;

        var free = new List<int>();
        for (int i = 0; i < Anchors.Length; i++)
            if (!anchorUsed[i]) free.Add(i);
        if (free.Count == 0) return false;
        int anchor = free[Random.Range(0, free.Count)];

        anchorUsed[anchor] = true;
        SpawnAt(data, Anchors[anchor], anchor);
        return true;
    }

    /// <summary>
    /// The room's objects: entries that share a home spot are variants of one object (the phone at 6:44 or
    /// 7:07, the bus numbered 44 or 77), and only one variant of an object is out at a time.
    /// </summary>
    static List<StationJinx[]> GroupVariants(StationJinx[] entries)
    {
        var objects = new List<List<StationJinx>>();
        foreach (var e in entries)
        {
            var same = objects.Find(o => o[0].position == e.position);
            if (same != null) same.Add(e);
            else objects.Add(new List<StationJinx> { e });
        }
        return objects.ConvertAll(o => o.ToArray());
    }

    /// <summary>
    /// The order the room shows each object once before repeating: random, except that objects with a variant
    /// that joins today come first, so a new jinx still gets its moment early in the room.
    /// </summary>
    List<StationJinx[]> IntroOrder(List<StationJinx[]> objects)
    {
        var order = new List<StationJinx[]>(objects);
        Shuffle(order);
        // Stable partition: today's newcomers to the front, both halves keeping their shuffled order.
        var fresh = order.FindAll(HasNewToday);
        order.RemoveAll(HasNewToday);
        order.InsertRange(0, fresh);
        return order;
    }

    bool HasNewToday(StationJinx[] obj) => System.Array.Exists(obj, e => e.fromDay == day + 1);

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <summary>The object that showed up last in this room: not picked again while another one is free.</summary>
    StationJinx[] lastObject;

    bool OnScreen(StationJinx[] obj) => active.Exists(a => System.Array.Exists(obj, e => e.jinx == a.Data));

    /// <summary>
    /// A jinx that belongs to this room (e.g. the phone on the nightstand). First every object once in
    /// <paramref name="intro"/> order, then any object not already out. The variant and the spot are drawn
    /// each time, so the player has to read the object rather than remember the room.
    /// </summary>
    /// <param name="objects">The room's objects today (see <see cref="GroupVariants"/>).</param>
    /// <param name="intro">Objects not shown yet in this room; consumed as they appear.</param>
    bool SpawnStation(List<StationJinx[]> objects, List<StationJinx[]> intro, Vector3 origin)
    {
        if (objects.Count == 0) return false;

        var obj = intro.Find(o => !OnScreen(o));
        bool introducing = obj != null;
        if (!introducing)
        {
            var idle = objects.FindAll(o => !OnScreen(o));
            if (idle.Count > 1) idle.Remove(lastObject);
            if (idle.Count == 0) return false;
            obj = idle[Random.Range(0, idle.Count)];
        }

        // A variant that joins today goes first; after that, any variant (a lucky sign or its jinx twin).
        var pool = introducing ? System.Array.FindAll(obj, e => e.fromDay == day + 1) : obj;
        if (pool.Length == 0) pool = obj;
        var entry = pool[Random.Range(0, pool.Length)];

        if (!PickSpot(entry, origin, out var pos)) return false;

        if (introducing) intro.Remove(obj);
        lastObject = obj;
        SpawnAt(entry.jinx, pos, -1);
        hero.LookAt(pos);
        return true;
    }

    /// <summary>
    /// A random spot of the entry's (home or extra) where neither the new jinx nor its drag handle would overlap a
    /// jinx on screen or its handle (a handle on top of a body takes the clicks meant for it).
    /// </summary>
    bool PickSpot(StationJinx entry, Vector3 origin, out Vector3 pos)
    {
        var spots = new List<Vector2> { entry.position };
        if (entry.extraSpots != null) spots.AddRange(entry.extraSpots);
        Shuffle(spots);

        foreach (var s in spots)
        {
            var p = origin + (Vector3)s;
            var newHandle = DragBlock.HandleSpot(entry.jinx, p);
            if (!active.Exists(a => Overlaps(a, p) || (newHandle.HasValue && Overlaps(a, newHandle.Value))))
            {
                pos = p;
                return true;
            }
        }
        pos = default;
        return false;
    }

    /// <summary>Whether something at <paramref name="p"/> would sit on <paramref name="jinx"/>'s body or its drag handle.</summary>
    static bool Overlaps(JinxBlock jinx, Vector3 p)
    {
        var size = JinxBlock.BodySize;
        bool Near(Vector3 q) => Mathf.Abs(q.x - p.x) < size.x && Mathf.Abs(q.y - p.y) < size.y;
        var handle = jinx.HandlePosition;
        return Near(jinx.transform.position) || (handle.HasValue && Near(handle.Value));
    }

    /// <param name="anchor">Free-mode anchor index to release when resolved, or -1.</param>
    void SpawnAt(JinxData data, Vector3 position, int anchor)
    {
        var go = new GameObject($"Jinx_{data.displayName}");
        go.transform.position = position;
        JinxBlock block;
        switch (data.interaction)
        {
            case InteractionType.Hold: block = go.AddComponent<HoldBlock>(); break;
            case InteractionType.Drag: block = go.AddComponent<DragBlock>(); break;
            case InteractionType.Mash: block = go.AddComponent<MashBlock>(); break;
            default: block = go.AddComponent<ClickBlock>(); break;
        }

        float limit = data.timeLimit * Today.gazeScale * (coffeeDay == day ? 1f + coffeeSlowdown : 1f)
                      + (Owns("wings") ? swiftWingsBonus : 0f);
        block.AnchorIndex = anchor;
        block.Init(data, limit, hero.Eye, hero.Shoulder, Owns("bighand"), eyeDay == day);
        if (block is HoldBlock hold) hold.PreCoverBlocks = Owns("palm");
        block.Resolved += OnResolved;

        active.Add(block);
        // A sparkle left under the new jinx (or its drag handle) would take the clicks meant for it.
        sparkles.ClearCovered();
        if (!encountered.Contains(data)) encountered.Add(data);
        if (Codex.Discover(data))
        {
            FloatingText.Spawn(position + Vector3.up * 1.9f, "NEW in the jinx book!", new Color(0.85f, 0.65f, 0.1f), 0.3f);
            Sfx.Play("discover", Sfx.Level.Event, 1f, 0f);
        }
    }

    /// <summary>How many jinxes the slot allows at once today.</summary>
    int MaxOnScreen(TimeSlotData slot) => slot.maxConcurrent + Today.extraConcurrent;

    /// <summary>
    /// Time until the next jinx. Jinxes arrive one at a time: while there is still room on screen (more are
    /// allowed at once on later days) the next one follows after its own short random gap instead of all of them
    /// appearing together; once the screen is full, the room's full interval.
    /// </summary>
    float NextSpawnDelay(float interval, bool roomLeft) =>
        interval * Today.intervalScale * (roomLeft ? Random.Range(0.15f, 0.45f) : Random.Range(0.85f, 1.15f));

    void OnResolved(JinxBlock block, bool blockedByPlayer)
    {
        active.Remove(block);
        if (block.AnchorIndex >= 0) anchorUsed[block.AnchorIndex] = false;
        Vector3 pos = block.transform.position + Vector3.up * 0.9f;
        total++;

        if (block.Data.isLucky)
        {
            // Only a covered sign: a shy one the fairy scared off is not what the Horseshoe forgives.
            if (blockedByPlayer && !block.ScaredAway && horseshoeReady && horseshoeDay == day)
            {
                // The Horseshoe takes the blame: this one is left out of today's luck, and the streak goes on.
                horseshoeReady = false;
                total--;
                FloatingText.Spawn(pos, "Horseshoe! No harm done", new Color(0.55f, 0.55f, 0.7f));
                ui.ShowMessage("The Horseshoe caught that one!", 1.5f);
                Sfx.Play("cover", Sfx.Level.Feedback, 0.8f);
                fairy.React(FairyMood.Oops);
            }
            else if (blockedByPlayer)
            {
                streak = 0;
                FloatingText.Spawn(pos, block.ScaredAway ? "Scared it off..." : "That was LUCKY...", new Color(0.9f, 0.5f, 0.1f));
                hero.React(Protagonist.Calm, false);
                Juice.Fail(block.transform.position);
                Sfx.Play("oops", Sfx.Level.Event);
                fairy.React(FairyMood.Oops);
            }
            else
            {
                good++;
                FloatingText.Spawn(pos, "Lucky sign!", new Color(0.2f, 0.7f, 0.25f));
                hero.React(Protagonist.Happy, false);
                Juice.Ring(block.transform.position, new Color(0.4f, 0.95f, 0.45f, 0.8f), 3f);
                Juice.Burst(block.transform.position, new Color(0.4f, 0.95f, 0.45f), 12, 1.6f);
                Sfx.Play("lucky", Sfx.Level.Event, 1f, 0f);
                fairy.React(FairyMood.Happy);
            }
        }
        else
        {
            // The Clover Charm's per-slot block goes first; a Spare Charm is kept for when it is spent.
            if (!blockedByPlayer && (charmAvailable || spareCharms > 0))
            {
                bool spare = !charmAvailable;
                if (spare) spareCharms--;
                else charmAvailable = false;
                blockedByPlayer = true;
                block.MarkBlocked(); // leave with the "blocked" pop, not the red jinxed shake
                ui.ShowMessage(spare ? "Spare Charm saved the day!" : "Clover Charm saved the day!", 1.5f);
            }

            if (blockedByPlayer)
            {
                good++;
                blocked++;
                Clover += cloverPerBlock;
                FloatingText.Spawn(pos, $"BLOCKED! +{cloverPerBlock}", new Color(0.15f, 0.55f, 0.2f));
                FlyClovers(block.transform.position, cloverPerBlock);
                Juice.Ring(block.transform.position, new Color(1f, 1f, 0.6f, 0.8f));
                Juice.Burst(block.transform.position, new Color(1f, 0.9f, 0.35f));
                Juice.Success(block.transform.position);
                Sfx.Play("block", Sfx.Level.Event);
                fairy.React(FairyMood.Happy);
                CountStreak(block.transform.position);
            }
            else
            {
                missed++;
                streak = 0;
                FloatingText.Spawn(pos, "JINXED!", new Color(0.8f, 0.15f, 0.15f), 0.6f);
                hero.React(Protagonist.Shocked, true);
                Juice.Fail(block.transform.position);
                Sfx.Play("jinxed", Sfx.Level.Event);
                fairy.React(FairyMood.Sad);
            }
        }
        RefreshHud();
    }

    /// <summary>
    /// A jinx was blocked: one more in today's streak. With Lucky Streak, every <see cref="streakLength"/> in a row
    /// pays out <see cref="streakClover"/>. A jinx that gets through, or a covered lucky sign, resets it.
    /// </summary>
    void CountStreak(Vector3 at)
    {
        streak++;
        if (!Owns("streak") || streakLength <= 0 || streak % streakLength != 0) return;
        Clover += streakClover;
        FloatingText.Spawn(at + Vector3.up * 1.6f, $"STREAK x{streak}! +{streakClover}", new Color(0.85f, 0.6f, 0.1f), 0.4f);
        FlyClovers(at, streakClover);
        Sfx.Play("lucky", Sfx.Level.Event, 1.25f, 0f);
    }

    /// <summary>World position of the HUD clover counter (flying clovers land here).</summary>
    public Vector3 CloverTarget => ui.CloverIconPosition;

    /// <summary>Clover icons fly from <paramref name="from"/> into the HUD counter, which bumps as each lands.</summary>
    /// <param name="chimeOnLanding">Play the clover note as each one lands. Off when the pickup already chimed
    /// at the click (sparkles), so the player hears the clover the moment they get it.</param>
    public void FlyClovers(Vector3 from, int count, bool chimeOnLanding = true)
    {
        Juice.FlyIcons(cloverSprite, from, CloverTarget, count, 0.55f, () =>
        {
            ui.BumpCloverIcon();
            if (chimeOnLanding) Sfx.Clover();
        });
    }

    /// <returns>The clover it gave (more with the Clover Pouch), so the pickup can fly that many icons.</returns>
    public int CollectSparkle(Vector3 pos)
    {
        int clover = SparkleClover;
        Clover += clover;
        if (InFever) feverClover += clover;
        FloatingText.Spawn(pos, $"+{clover}", new Color(0.2f, 0.6f, 0.2f), 0.32f);
        ui.SetClover(Clover); // sparkles never change luck: leave the luck meter alone
        return clover;
    }

    /// <summary>A Fever Star was caught: stop game time and let the sparkles pour out.</summary>
    public void StartFever(Vector3 at)
    {
        if (InFever || !SlotTimeLeft) return;
        feverTotal = feverLeft = FeverDuration;
        feverClover = 0;

        var gold = new Color(1f, 0.8f, 0.25f);
        Juice.Ring(at, new Color(1f, 0.85f, 0.3f, 0.9f), 6f);
        Juice.Burst(at, gold, 24, 3f, 0.3f);
        Juice.Big();
        Sfx.Play("jackpot", Sfx.Level.Big, 1f, 0f);
        Sfx.MusicPitch(1.12f);
        ui.ShowFever();
        ui.ShowMessage("FEVER TIME!  Time stops - grab every sparkle!", 2f);
        hero.React(Protagonist.Happy, false);
        fairy.React(FairyMood.Happy);
    }

    void EndFever()
    {
        feverLeft = 0f;
        feverRest = feverCooldown;
        ui.HideFever();
        Sfx.MusicPitch(1f);
        Sfx.Play("lucky", Sfx.Level.Event, 1.2f, 0f);
        ui.ShowMessage(feverClover > 0 ? $"Fever over!  +{feverClover} clover" : "Fever over!", 1.6f);
    }

    /// <summary>
    /// Shop descriptions built from the tuning values (so Inspector changes show in the shop), and the leveled
    /// Fever items describe what their next level does.
    /// </summary>
    void RefreshShopText()
    {
        Upgrades.Find(u => u.id == "wings").description = $"Gaze takes +{swiftWingsBonus:0.##}s to arrive";
        Upgrades.Find(u => u.id == "coffee").description = $"Gaze {coffeeSlowdown * 100f:0}% slower for the rest of today";
        Upgrades.Find(u => u.id == "ticket").description = $"+{ticketLuck:0.#}% luck in tonight's draw";
        Upgrades.Find(u => u.id == "streak").description = $"Every {streakLength} jinxes blocked in a row: +{streakClover} clover";
        Upgrades.Find(u => u.id == "pouch").description = $"Sparkles give +{SparkleClover} -> +{SparkleClover + pouchClover} clover";

        var hourglass = Upgrades.Find(u => u.id == "hourglass");
        hourglass.description = $"Fever Time {FeverDuration:0}s -> {FeverDuration + feverTimeStep:0}s";
        var star = Upgrades.Find(u => u.id == "goldstar");
        star.description = $"Fever Stars x{FeverMultiplier(star.level):0.#} -> x{FeverMultiplier(star.level + 1):0.#} as often";
    }

    public bool TryBuy(Upgrade upgrade)
    {
        if (upgrade.owned || IsActive(upgrade) || Clover < upgrade.Price) return false;
        Clover -= upgrade.Price;
        if (upgrade.Leveled)
        {
            upgrade.level++;
            upgrade.owned = upgrade.level >= upgrade.maxLevel;
            RefreshShopText();
        }
        else if (!upgrade.consumable) upgrade.owned = true;
        else switch (upgrade.id)
        {
            case "coffee": coffeeDay = day; break;
            case "sparecharm": spareCharms++; break;
            case "ticket": ticketDay = day; break;
            case "eye": eyeDay = day; break;
            case "horseshoe": horseshoeDay = day; horseshoeReady = true; break;
        }
        RefreshHud();
        return true;
    }

    void RefreshHud()
    {
        ui.SetClover(Clover);
        ui.SetLuck(Luck);
    }

    /// <summary>
    /// The lottery at the end of a day. Monday and Wednesday draw on that day's luck and lead to the next
    /// morning; Friday night is the week's big draw, on the luck of all three days, and ends the run.
    /// </summary>
    void ShowNight(int newInBook, System.Action onNextDay)
    {
        weekGood += good;
        weekTotal += total;

        // A Lucky Ticket bought today adds to tonight's draw (today's grade, and the week's on Friday).
        float ticket = ticketDay == day ? ticketLuck : 0f;
        float dayLuck = Mathf.Min(100f, Luck + ticket);
        string dayGrade = GradeFor(dayLuck);
        dayGrades.Add(dayGrade);

        bool final = LastDay;
        float luck = final ? Mathf.Min(100f, WeekLuck + ticket) : dayLuck;
        string grade = final ? GradeFor(luck) : dayGrade;
        string numbers, line;
        switch (grade)
        {
            case "S": numbers = "777"; line = final ? "THE WEEK'S JACKPOT!!!" : "JACKPOT!!!"; break;
            case "A": numbers = "773"; line = final ? "A lucky week. \"Not bad at all.\"" : "A small win. \"Lucky day.\""; break;
            case "B": numbers = "295"; line = final ? "Nothing. \"Still, I made it through Friday the 13th.\"" : "Nothing. \"Not a bad day, though.\""; break;
            default: numbers = "666"; line = final ? "...what a week." : "...oh no."; break;
        }

        // The entries that joined the book today are the last ones Codex recorded.
        int newCount = Mathf.Clamp(newInBook, 0, Codex.NewThisRun.Count);
        var fresh = Codex.NewThisRun.GetRange(Codex.NewThisRun.Count - newCount, newCount);

        var pages = ui.CodexPages;
        int bookTotal = 0;
        var all = new List<JinxData>();
        foreach (var page in pages) foreach (var j in page.entries) if (!all.Contains(j)) all.Add(j);
        bookTotal = all.Count;
        string book = $"Jinx book {Codex.CountFound(all)}/{bookTotal}"; // today's new entries are the card's tiles

        // Each day's grade with its day in front ("MON A / WED B / FRI 13 S"), so they read without counting.
        var weekGrades = new List<string>();
        for (int i = 0; i < dayGrades.Count; i++)
            weekGrades.Add(days != null && i < days.Length ? $"{days[i].shortName} {dayGrades[i]}" : dayGrades[i]);
        string ticketNote = ticket > 0f ? $" (+{ticket:0} ticket)" : "";
        string stats = final
            ? $"{string.Join(" / ", weekGrades)}   Week luck {luck:0}%{ticketNote}"
            : $"{Today.name}   Grade {grade}   Luck {luck:0}%{ticketNote}   Blocked {blocked}   Missed {missed}";

        Sfx.Music(final ? "ending_week" : "ending", "ending");
        string button;
        System.Action onButton;
        if (final)
        {
            button = "PLAY AGAIN";
            onButton = () =>
            {
                DOTween.KillAll();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            };
        }
        else
        {
            button = $"ON TO {days[day + 1].name.Split(' ')[0]}";
            onButton = onNextDay;
        }
        string heading = final ? "THIS WEEK'S BIG DRAW" : $"{Today.name} NIGHT'S DRAW";
        ui.ShowEnding(numbers, line, stats, encountered, fresh, grade, heading, book, button, onButton);
    }

    string GradeFor(float luck) => luck >= gradeS ? "S" : luck >= gradeA ? "A" : luck >= gradeB ? "B" : "C";
}
