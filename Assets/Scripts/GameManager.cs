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

    readonly List<JinxBlock> active = new List<JinxBlock>();
    readonly bool[] anchorUsed = new bool[Anchors.Length];
    readonly List<JinxData> encountered = new List<JinxData>();

    Camera cam;
    Protagonist hero;
    GameUI ui;
    SparkleSpawner sparkles;
    SpriteRenderer backdrop;

    int good, total, blocked, missed;
    bool charmAvailable;
    bool shopOpen;

    /// <summary>Luck index in percent. Starts at 50% and converges on the share of correct calls.</summary>
    public float Luck => (good + 2f) / (total + 4f) * 100f;

    bool Owns(string id) => Upgrades.Find(u => u.id == id).owned;

    void Awake()
    {
        I = this;
        cam = Camera.main;
        Juice.Setup(cam);

        backdrop = Placeholder.Box(null, "Backdrop", new Vector2(19.2f, 10.8f), Color.white, -100);
        backdrop.enabled = false;

        hero = Protagonist.Create(new Vector3(-7.2f, -2.3f, 0));
        ui = new GameObject("GameUI").AddComponent<GameUI>();
        ui.Build(cam, cloverSprite);
        sparkles = new GameObject("Sparkles").AddComponent<SparkleSpawner>();
        sparkles.enabled = false;
        new GameObject("FairyCursor").AddComponent<FairyCursor>();
    }

    void Start()
    {
        RefreshHud();
        if (slots != null && slots.Length > 0) ApplyBackground(slots[0]);
        ui.ShowTitle(() => StartCoroutine(RunDay()));
    }

    IEnumerator RunDay()
    {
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

    IEnumerator RunSlot(TimeSlotData slot)
    {
        ApplyBackground(slot);
        charmAvailable = Owns("charm");
        ui.ShowMessage($"{slot.displayName} - {slot.place}", 2f);
        sparkles.enabled = true;

        float left = slot.duration;
        float spawnTimer = 2.5f;
        int spawned = 0;

        while (left > 0f)
        {
            left -= Time.deltaTime;
            ui.SetSlot(slot.displayName, slot.place, left);

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = slot.spawnInterval * Random.Range(0.85f, 1.15f);
                while (active.Count < slot.maxConcurrent && Spawn(slot, spawned)) spawned++;
            }
            yield return null;
        }

        yield return new WaitUntil(() => active.Count == 0);
        sparkles.enabled = false;
        sparkles.Clear();
        ui.ShowMessage($"\"{slot.monologue}\"", 3f);
        yield return new WaitForSeconds(3f);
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

    bool Spawn(TimeSlotData slot, int index)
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

        var go = new GameObject($"Jinx_{data.displayName}");
        go.transform.position = Anchors[anchor];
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
        block.Init(data, limit, hero.Eye, Owns("bighand"), Owns("eye"));
        block.Resolved += OnResolved;

        anchorUsed[anchor] = true;
        active.Add(block);
        if (!encountered.Contains(data)) encountered.Add(data);
        return true;
    }

    void OnResolved(JinxBlock block, bool blockedByPlayer)
    {
        active.Remove(block);
        anchorUsed[block.AnchorIndex] = false;
        Vector3 pos = block.transform.position + Vector3.up * 0.9f;
        total++;

        if (block.Data.isLucky)
        {
            if (blockedByPlayer)
            {
                FloatingText.Spawn(pos, "That was LUCKY...", new Color(0.9f, 0.5f, 0.1f));
                hero.React(Protagonist.Calm, false);
                Juice.Fail(block.transform.position);
            }
            else
            {
                good++;
                FloatingText.Spawn(pos, "Lucky sign!", new Color(0.2f, 0.7f, 0.25f));
                hero.React(Protagonist.Happy, false);
                Juice.Ring(block.transform.position, new Color(0.4f, 0.95f, 0.45f, 0.8f), 3f);
                Juice.Burst(block.transform.position, new Color(0.4f, 0.95f, 0.45f), 12, 1.6f);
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
            }
            else
            {
                missed++;
                FloatingText.Spawn(pos, "JINXED!", new Color(0.8f, 0.15f, 0.15f), 0.6f);
                hero.React(Protagonist.Shocked, true);
                Juice.Fail(block.transform.position);
            }
        }
        RefreshHud();
    }

    /// <summary>World position of the HUD clover counter (flying clovers land here).</summary>
    public Vector3 CloverTarget => ui.CloverIconPosition;

    /// <summary>Clover icons fly from <paramref name="from"/> into the HUD counter, which bumps as each lands.</summary>
    public void FlyClovers(Vector3 from, int count)
    {
        Juice.FlyIcons(cloverSprite, from, CloverTarget, count, 0.55f, ui.BumpCloverIcon);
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

        string stats = $"Grade {grade}   Luck {luck:0}%   Blocked {blocked}   Missed {missed}";
        ui.ShowEnding(numbers, line, stats, codex.ToString(), grade,
            () =>
            {
                DOTween.KillAll();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
    }
}
