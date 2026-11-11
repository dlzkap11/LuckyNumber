using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Upgrade
{
    public string id, name, description;
    public int cost;
    public bool owned;
}

/// <summary>Owns clover, luck, upgrades and the flow of the day: slots -> fairy's rest -> lottery.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    [Header("Day")]
    public TimeSlotData[] slots;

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
        new Upgrade { id = "bighand", name = "Big Hand", description = "Cover / grab area +30%", cost = 20 },
        new Upgrade { id = "wings", name = "Swift Wings", description = "Gaze takes +0.5s to arrive", cost = 35 },
        new Upgrade { id = "eye", name = "Lucky Eye", description = "Lucky signs get a green outline", cost = 45 },
        new Upgrade { id = "charm", name = "Clover Charm", description = "Auto-blocks 1 jinx per time slot", cost = 60 },
    };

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

    int good, total, blocked, missed;
    bool charmAvailable;
    bool shopOpen;

    // Slot clock shown in the HUD. Runs in Update so walking and waiting count too.
    bool clockRunning;
    float clockLeft;
    string clockSlot, clockPlace;

    /// <summary>Luck index in percent. Starts at 50% and converges on the share of correct calls.</summary>
    public float Luck => (good + 2f) / (total + 4f) * 100f;

    bool Owns(string id) => Upgrades.Find(u => u.id == id).owned;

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
        RefreshHud();
        if (slots != null && slots.Length > 0) ApplyBackground(slots[0]);
        StageTitle();
        Sfx.Music("title");
        ui.ShowTitle(() => StartCoroutine(RunDay()));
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
        if (first.action == StationAction.WakeUp) hero.LieDown(RoomBuilder.Origin(0) + (Vector3)first.startSpot);
        else hero.ResetPose(RoomBuilder.Origin(0) + (Vector3)first.heroSpot);
    }

    IEnumerator RunDay()
    {
        Sfx.Music("day");
        for (int i = 0; i < slots.Length; i++)
        {
            yield return RunSlot(slots[i]);
            if (i < slots.Length - 1)
            {
                shopOpen = true;
                ui.ShowShop(this, () => shopOpen = false);
                yield return new WaitUntil(() => !shopOpen);
            }
        }
        ShowEnding();
    }

    void Update()
    {
        if (!clockRunning) return;
        clockLeft -= Time.deltaTime;
        ui.SetSlot(clockSlot, clockPlace, clockLeft);
    }

    void StartClock(TimeSlotData slot, string place, float seconds)
    {
        clockSlot = slot.displayName;
        clockPlace = place;
        clockLeft = seconds;
        clockRunning = true;
    }

    IEnumerator RunSlot(TimeSlotData slot)
    {
        ApplyBackground(slot);
        charmAvailable = Owns("charm");
        sparkles.enabled = true;

        if (slot.IsScripted) yield return RunStations(slot);
        else yield return RunFree(slot);

        yield return new WaitUntil(() => active.Count == 0);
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
        ui.ShowMessage($"{slot.displayName} - {slot.place}", 2f);
        StartClock(slot, slot.place, slot.duration);

        float spawnTimer = 2.5f;
        int spawned = 0;
        while (clockLeft > 0f)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = slot.spawnInterval * Random.Range(0.85f, 1.15f);
                while (active.Count < slot.maxConcurrent && SpawnFree(slot, spawned)) spawned++;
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
        if (first.action == StationAction.WakeUp) hero.LieDown(RoomBuilder.Origin(0) + (Vector3)first.startSpot);
        else if (WalksIn(first)) hero.ResetPose(RoomBuilder.Origin(0) + (Vector3)first.startSpot);
        else hero.ResetPose(RoomBuilder.Origin(0) + (Vector3)first.heroSpot);

        ui.ShowMessage($"{slot.displayName} - {slot.place}", 2f);
        yield return new WaitForSeconds(1.2f);
        StartClock(slot, first.name, planned);

        for (int i = 0; i < stations.Length; i++)
        {
            var station = stations[i];
            var origin = RoomBuilder.Origin(i);
            var spot = origin + (Vector3)station.heroSpot;
            clockPlace = station.name;

            if (i > 0)
            {
                // Walk into the next room; the camera pans along.
                float time = Mathf.Abs(spot.x - hero.transform.position.x) / WalkSpeed;
                var walk = hero.WalkTo(spot, WalkSpeed);
                camRig.DOMoveX(origin.x, time).SetEase(Ease.InOutSine);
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

            float spawnTimer = 1.2f;
            int spawned = 0;
            // Every room shows at least one of its jinxes, even if earlier rooms ate its time.
            while (planned - clockLeft < deadlines[i] || spawned == 0)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    spawnTimer = station.spawnInterval * Random.Range(0.85f, 1.15f);
                    while (active.Count < slot.maxConcurrent && SpawnStation(station, origin, spawned)) spawned++;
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

    /// <summary>A jinx that belongs to this room, at its own spot (e.g. the phone on the nightstand).</summary>
    bool SpawnStation(Station station, Vector3 origin, int index)
    {
        var entries = station.jinxes;
        if (entries == null || entries.Length == 0) return false;

        StationJinx entry = index < entries.Length ? entries[index] : null;
        for (int tries = 0; tries < 10 && (entry == null || active.Exists(a => a.Data == entry.jinx)); tries++)
            entry = entries[Random.Range(0, entries.Length)];
        if (entry == null || entry.jinx == null || active.Exists(a => a.Data == entry.jinx)) return false;

        // Two entries can share a spot (6:44 and 7:07 both show up on the phone); never stack them.
        var pos = origin + (Vector3)entry.position;
        if (active.Exists(a => (a.transform.position - pos).sqrMagnitude < 0.5f)) return false;

        SpawnAt(entry.jinx, pos, -1);
        hero.LookAt(pos);
        return true;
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

        float limit = data.timeLimit + (Owns("wings") ? swiftWingsBonus : 0f);
        block.AnchorIndex = anchor;
        block.Init(data, limit, hero.Eye, hero.Shoulder, Owns("bighand"), Owns("eye"));
        block.Resolved += OnResolved;

        active.Add(block);
        if (!encountered.Contains(data)) encountered.Add(data);
    }

    void OnResolved(JinxBlock block, bool blockedByPlayer)
    {
        active.Remove(block);
        if (block.AnchorIndex >= 0) anchorUsed[block.AnchorIndex] = false;
        Vector3 pos = block.transform.position + Vector3.up * 0.9f;
        total++;

        if (block.Data.isLucky)
        {
            if (blockedByPlayer)
            {
                FloatingText.Spawn(pos, "That was LUCKY...", new Color(0.9f, 0.5f, 0.1f));
                hero.React(Protagonist.Calm, false);
                Juice.Fail(block.transform.position);
                Sfx.Play("oops", 0.8f);
                fairy.React(FairyMood.Oops);
            }
            else
            {
                good++;
                FloatingText.Spawn(pos, "Lucky sign!", new Color(0.2f, 0.7f, 0.25f));
                hero.React(Protagonist.Happy, false);
                Juice.Ring(block.transform.position, new Color(0.4f, 0.95f, 0.45f, 0.8f), 3f);
                Juice.Burst(block.transform.position, new Color(0.4f, 0.95f, 0.45f), 12, 1.6f);
                Sfx.Play("lucky", 0.8f, 1f, 0f);
                fairy.React(FairyMood.Happy);
            }
        }
        else
        {
            if (!blockedByPlayer && charmAvailable)
            {
                charmAvailable = false;
                blockedByPlayer = true;
                ui.ShowMessage("Clover Charm saved the day!", 1.5f);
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
                Sfx.Play("block", 0.8f);
                fairy.React(FairyMood.Happy);
            }
            else
            {
                missed++;
                FloatingText.Spawn(pos, "JINXED!", new Color(0.8f, 0.15f, 0.15f), 0.6f);
                hero.React(Protagonist.Shocked, true);
                Juice.Fail(block.transform.position);
                Sfx.Play("jinxed", 0.9f);
                fairy.React(FairyMood.Sad);
            }
        }
        RefreshHud();
    }

    /// <summary>World position of the HUD clover counter (flying clovers land here).</summary>
    public Vector3 CloverTarget => ui.CloverIconPosition;

    /// <summary>Clover icons fly from <paramref name="from"/> into the HUD counter, which bumps as each lands.</summary>
    public void FlyClovers(Vector3 from, int count)
    {
        Juice.FlyIcons(cloverSprite, from, CloverTarget, count, 0.55f, () =>
        {
            ui.BumpCloverIcon();
            Sfx.Clover();
        });
    }

    public void CollectSparkle(Vector3 pos)
    {
        Clover += cloverPerSparkle;
        FloatingText.Spawn(pos, $"+{cloverPerSparkle}", new Color(0.2f, 0.6f, 0.2f), 0.32f);
        RefreshHud();
    }

    public bool TryBuy(Upgrade upgrade)
    {
        if (upgrade.owned || Clover < upgrade.cost) return false;
        Clover -= upgrade.cost;
        upgrade.owned = true;
        RefreshHud();
        return true;
    }

    void RefreshHud()
    {
        ui.SetClover(Clover);
        ui.SetLuck(Luck);
    }

    void ShowEnding()
    {
        float luck = Luck;
        string grade, numbers, line;
        if (luck >= gradeS) { grade = "S"; numbers = "777"; line = "JACKPOT!!!"; }
        else if (luck >= gradeA) { grade = "A"; numbers = "773"; line = "A small win. \"Lucky day.\""; }
        else if (luck >= gradeB) { grade = "B"; numbers = "295"; line = "Nothing. \"Not a bad day, though.\""; }
        else { grade = "C"; numbers = "666"; line = "...oh no."; }

        var codex = new System.Text.StringBuilder();
        foreach (var j in encountered)
            codex.AppendLine($"{(j.isLucky ? "[LUCKY] " : "")}{j.displayName} ({j.origin}) - {j.codexLine}");

        Sfx.Music("ending");
        string stats = $"Grade {grade}   Luck {luck:0}%   Blocked {blocked}   Missed {missed}";
        ui.ShowEnding(numbers, line, stats, codex.ToString(), grade,
            () =>
            {
                DOTween.KillAll();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
    }
}
