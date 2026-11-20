using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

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
/// The shop, Fever Time and jinx spawning live in the other GameManager.*.cs files; every Inspector field is
/// declared here so their order in the Inspector does not depend on the file split.
/// </summary>
public partial class GameManager : MonoBehaviour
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

    static readonly Vector3 HeroHome = new Vector3(-7.2f, -2.3f, 0);
    /// <summary>From the protagonist's feet to about their face, where the iris wipe centres.</summary>
    static readonly Vector3 IrisHeight = new Vector3(0f, 1.2f, 0f);
    const float WalkSpeed = 6.5f;
    static readonly DayRule NoDay = new DayRule { name = "", shortName = "" };

    public int Clover { get; private set; }

    readonly List<JinxData> encountered = new List<JinxData>();   // met today, for the night card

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
    readonly List<Grade> dayGrades = new List<Grade>();
    int day;                                       // index into days
    int streak;                                    // jinxes blocked in a row today (Lucky Streak)

    DayRule Today => days != null && days.Length > 0 ? days[Mathf.Clamp(day, 0, days.Length - 1)] : NoDay;
    bool LastDay => days == null || day >= days.Length - 1;

    // Slot clock shown in the HUD. Runs in Update so walking and waiting count too.
    bool clockRunning;
    float clockLeft;
    string clockSlot, clockIcon, clockPlace;

    /// <summary>
    /// The slot clock is running and has time left. After 0:00 the slot is only waiting for the last jinxes to
    /// leave, so Fever Time must not start (it would hold the slot open for its whole length).
    /// </summary>
    public bool SlotTimeLeft => clockRunning && clockLeft > 0f;

    /// <summary>Today's luck in percent. Starts at 50% each morning and converges on the share of correct calls.</summary>
    public float Luck => (good + 2f) / (total + 4f) * 100f;

    /// <summary>The whole week's luck, for Friday night's big draw.</summary>
    float WeekLuck => (weekGood + 2f) / (weekTotal + 4f) * 100f;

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
        BorrowShopIcons();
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
                // A new morning: the human is back in bed behind the day's card, and the night's iris opens on them.
                StageTitle();
                ui.OpenIris(hero.transform.position);
                Sfx.Music("title");
                bool go = false;
                ui.ShowDayIntro(day + 1, dayCount, Loc.T(Today.name), Loc.T(Today.intro), () => go = true);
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
        if (rooms) Destroy(rooms.gameObject);
        rooms = RoomBuilder.Build(slots[0]);
        StageFirstStation(slots[0].stations[0], walkIn: false);
    }

    /// <summary>
    /// Camera on the first room and the protagonist where the slot starts: in bed, at the spot they walk in from
    /// (only with <paramref name="walkIn"/>: behind the title they already stand in the room), or at their spot.
    /// </summary>
    void StageFirstStation(Station first, bool walkIn)
    {
        var origin = RoomBuilder.Origin(0);
        camRig.position = new Vector3(origin.x, 0f, 0f);
        hero.SetPajamas(first.pajamas);
        if (first.action == StationAction.WakeUp) hero.LieDown(origin + (Vector3)first.startSpot);
        else hero.ResetPose(origin + (Vector3)(walkIn && WalksIn(first) ? first.startSpot : first.heroSpot));
    }

    IEnumerator RunDay()
    {
        if (slots == null) yield break;
        // day1 / day2 / day3 if those files exist (e.g. a tenser Friday the 13th), else the shared day track.
        Sfx.Music($"day{day + 1}", "day");
        for (int i = 0; i < slots.Length; i++)
        {
            yield return RunSlot(slots[i]);
            if (i == slots.Length - 1) break;
            // The Fairy's Rest between time slots.
            bool resting = true;
            ui.ShowShop(this, PickShopOffers(), () => resting = false);
            yield return new WaitUntil(() => !resting);
        }
    }

    void Update()
    {
        if (TickFever()) return; // game time is stopped: only the fever's own timer runs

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
        clockSlot = $"{Loc.T(Today.shortName)} {Loc.T(slot.displayName)}".Trim();
        clockIcon = slot.displayName; // the HUD icon is picked by the slot alone, without the day in front
        clockPlace = Loc.T(place);
        clockLeft = seconds;
        clockRunning = running;
        ui.SetSlot(clockSlot, clockIcon, clockPlace, clockLeft);
    }

    IEnumerator RunSlot(TimeSlotData slot)
    {
        ApplyBackground(slot);
        charmAvailable = Owns(UpgradeId.Charm);
        feverRest = 0f;
        sparkles.enabled = true;

        if (slot.IsScripted) yield return RunStations(slot);
        else yield return RunFree(slot);

        yield return new WaitUntil(() => active.Count == 0 && !InFever);
        clockRunning = false;
        sparkles.enabled = false;
        sparkles.Clear();
        ui.ShowMessage($"\"{Loc.T(slot.monologue)}\"", 3f);
        yield return new WaitForSeconds(3f);
        // Close on where the human left, then swap the stage behind the dark screen. The next place (or the
        // lottery night and the next morning) opens it again.
        yield return ui.CloseIris(hero.transform.position + IrisHeight).WaitForCompletion();
        ResetStage();
    }

    /// <summary>The message a slot opens with, e.g. "MONDAY - MORNING" (just the slot when the day has no name).</summary>
    string SlotTitle(TimeSlotData slot) => $"{Loc.T(Today.name)} - {Loc.T(slot.displayName)}".TrimStart(' ', '-');

    /// <summary>Free mode: jinxes from the slot's list appear at random spots on one screen.</summary>
    IEnumerator RunFree(TimeSlotData slot)
    {
        ui.OpenIris(hero.transform.position + IrisHeight);
        ui.ShowMessage(SlotTitle(slot), 2f);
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
        StageFirstStation(first, walkIn: true);
        // The iris opens on the spot the human is about to walk to (they come in from off-screen).
        ui.OpenIris(RoomBuilder.Origin(0) + (Vector3)first.heroSpot + IrisHeight);

        ui.ShowMessage(SlotTitle(slot), 2f);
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
            clockPlace = Loc.T(station.name);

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

            ui.ShowMessage(Loc.T(station.name), 1.5f);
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

    void OnResolved(JinxBlock block, bool blockedByPlayer)
    {
        active.Remove(block);
        if (block.AnchorIndex >= 0) anchorUsed[block.AnchorIndex] = false;
        total++;
        if (block.Data.isLucky) ResolveLucky(block, blockedByPlayer);
        else ResolveJinx(block, blockedByPlayer);
        RefreshHud();
    }

    /// <summary>A lucky sign is a good call only when the protagonist got to see it.</summary>
    /// <param name="covered">The player blocked it, or scared a shy one back into hiding.</param>
    void ResolveLucky(JinxBlock block, bool covered)
    {
        Vector3 at = block.transform.position, textAt = at + Vector3.up * 0.9f;
        if (!covered)
        {
            good++;
            FloatingText.Spawn(textAt, Loc.T("Lucky sign!"), new Color(0.2f, 0.7f, 0.25f));
            hero.React(Protagonist.Happy, false);
            Juice.Ring(at, new Color(0.4f, 0.95f, 0.45f, 0.8f), 3f);
            Juice.Burst(at, new Color(0.4f, 0.95f, 0.45f), 12, 1.6f);
            Sfx.Play("lucky", Sfx.Level.Event, 1f, 0f);
            fairy.React(FairyMood.Happy);
        }
        // Only a covered sign: a shy one the fairy scared off is not what the Horseshoe forgives.
        else if (!block.ScaredAway && SpendHorseshoe())
        {
            // The Horseshoe takes the blame: this one is left out of today's luck, and the streak goes on.
            total--;
            FloatingText.Spawn(textAt, Loc.T("Horseshoe! No harm done"), new Color(0.55f, 0.55f, 0.7f));
            ui.ShowMessage(Loc.T("The Horseshoe caught that one!"), 1.5f);
            Sfx.Play("cover", Sfx.Level.Feedback, 0.8f);
            fairy.React(FairyMood.Oops);
        }
        else
        {
            streak = 0;
            FloatingText.Spawn(textAt, Loc.T(block.ScaredAway ? "Scared it off..." : "That was LUCKY..."), new Color(0.9f, 0.5f, 0.1f));
            hero.React(Protagonist.Calm, false);
            Juice.Fail(at);
            Sfx.Play("oops", Sfx.Level.Event);
            fairy.React(FairyMood.Oops);
        }
    }

    /// <summary>A jinx is a good call when it was blocked: by the player, or by a charm when it got through.</summary>
    void ResolveJinx(JinxBlock block, bool blockedByPlayer)
    {
        Vector3 at = block.transform.position, textAt = at + Vector3.up * 0.9f;
        string charm = blockedByPlayer ? null : SpendCharm();
        if (charm != null)
        {
            block.MarkBlocked(); // leave with the "blocked" pop, not the red jinxed shake
            ui.ShowMessage(Loc.F("{0} saved the day!", Loc.T(charm)), 1.5f);
        }

        if (blockedByPlayer || charm != null)
        {
            good++;
            blocked++;
            Clover += cloverPerBlock;
            FloatingText.Spawn(textAt, Loc.F("BLOCKED! +{0}", cloverPerBlock), new Color(0.15f, 0.55f, 0.2f));
            FlyClovers(at, cloverPerBlock);
            Juice.Ring(at, new Color(1f, 1f, 0.6f, 0.8f));
            Juice.Burst(at, new Color(1f, 0.9f, 0.35f));
            Juice.Success(at);
            Sfx.Play("block", Sfx.Level.Event);
            fairy.React(FairyMood.Happy);
            CountStreak(at);
        }
        else
        {
            missed++;
            streak = 0;
            FloatingText.Spawn(textAt, Loc.T("JINXED!"), new Color(0.8f, 0.15f, 0.15f), 0.6f);
            hero.React(Protagonist.Shocked, true);
            Juice.Fail(at);
            Sfx.Play("jinxed", Sfx.Level.Event);
            fairy.React(FairyMood.Sad);
        }
    }

    /// <summary>
    /// A jinx was blocked: one more in today's streak. With Lucky Streak, every <see cref="streakLength"/> in a row
    /// pays out <see cref="streakClover"/>. A jinx that gets through, or a covered lucky sign, resets it.
    /// </summary>
    void CountStreak(Vector3 at)
    {
        streak++;
        if (!Owns(UpgradeId.Streak) || streakLength <= 0 || streak % streakLength != 0) return;
        Clover += streakClover;
        FloatingText.Spawn(at + Vector3.up * 1.6f, Loc.F("STREAK x{0}! +{1}", streak, streakClover), new Color(0.85f, 0.6f, 0.1f), 0.4f);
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
        float ticket = BoughtToday(UpgradeId.Ticket) ? ticketLuck : 0f;
        float dayLuck = Mathf.Min(100f, Luck + ticket);
        Grade dayGrade = GradeFor(dayLuck);
        dayGrades.Add(dayGrade);

        bool final = LastDay;
        float luck = final ? Mathf.Min(100f, WeekLuck + ticket) : dayLuck;
        var card = new NightCard { grade = final ? GradeFor(luck) : dayGrade, met = encountered };
        switch (card.grade)
        {
            case Grade.S: card.numbers = "777"; card.resultLine = final ? "THE WEEK'S JACKPOT!!!" : "JACKPOT!!!"; break;
            case Grade.A: card.numbers = "773"; card.resultLine = final ? "A lucky week. \"Not bad at all.\"" : "A small win. \"Lucky day.\""; break;
            case Grade.B: card.numbers = "295"; card.resultLine = final ? "Nothing. \"Still, I made it through Friday the 13th.\"" : "Nothing. \"Not a bad day, though.\""; break;
            default: card.numbers = "666"; card.resultLine = final ? "...what a week." : "...oh no."; break;
        }
        card.resultLine = Loc.T(card.resultLine);

        // The entries that joined the book today are the last ones Codex recorded: they are the card's tiles.
        int newCount = Mathf.Clamp(newInBook, 0, Codex.NewThisRun.Count);
        card.fresh = Codex.NewThisRun.GetRange(Codex.NewThisRun.Count - newCount, newCount);
        var book = CodexPage.AllEntries(ui.CodexPages);
        card.bookLine = Loc.F("Jinx book {0}/{1}", Codex.CountFound(book), book.Count);

        string ticketNote = ticket > 0f ? " " + Loc.F("(+{0:0} ticket)", ticket) : "";
        if (final)
        {
            // Each day's grade with its day in front ("MON A / WED B / FRI 13 S"), so they read without counting.
            var weekGrades = new List<string>();
            for (int i = 0; i < dayGrades.Count; i++)
                weekGrades.Add(days != null && i < days.Length ? $"{Loc.T(days[i].shortName)} {dayGrades[i]}" : dayGrades[i].ToString());
            card.heading = Loc.T("THIS WEEK'S BIG DRAW");
            card.stats = Loc.F("{0}   Week luck {1:0}%{2}", string.Join(" / ", weekGrades), luck, ticketNote);
            card.buttonLabel = Loc.T("PLAY AGAIN");
            card.onButton = () =>
            {
                DOTween.KillAll();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            };
        }
        else
        {
            card.heading = Loc.F("{0} NIGHT'S DRAW", Loc.T(Today.name));
            card.stats = Loc.F("{0}   Grade {1}   Luck {2:0}%{3}   Blocked {4}   Missed {5}", Loc.T(Today.name), card.grade, luck, ticketNote, blocked, missed);
            card.buttonLabel = Loc.T($"ON TO {days[day + 1].name.Split(' ')[0]}");
            card.onButton = onNextDay;
        }

        Sfx.Music(final ? "ending_week" : "ending", "ending");
        ui.ShowEnding(card);
    }

    Grade GradeFor(float luck) => luck >= gradeS ? Grade.S : luck >= gradeA ? Grade.A : luck >= gradeB ? Grade.B : Grade.C;
}
