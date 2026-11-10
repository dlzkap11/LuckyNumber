using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Generates the prototype's data assets (jinxes, time slots) and the single Main scene.
/// Re-run from the menu after changing the tables below. Hand-edited assets are overwritten.
/// </summary>
public static class PrototypeSetup
{
    const string JinxDir = "Assets/Data/Jinxes";
    const string SlotDir = "Assets/Data/TimeSlots";
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string CloverArtPath = "Assets/Art/Aseprite/Clover.aseprite";

    [MenuItem("LuckyNumber/Rebuild Prototype Data and Scene")]
    public static void Build()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder(JinxDir);
        EnsureFolder(SlotDir);
        EnsureFolder("Assets/Scenes");

        // ---- Morning (home) ----
        var clock444 = Jinx("Clock_444", "4:44 Alarm Clock", "East Asia",
            "4 sounds like the word for \"death\" in Korean, Chinese and Japanese.",
            InteractionType.Hold, 3.5f, false, new Color(0.25f, 0.3f, 0.5f), "4:44", "HOLD to cover");
        var calendar = Jinx("Calendar_Fri13", "Friday the 13th", "Western",
            "The unluckiest date on the Western calendar.",
            InteractionType.Click, 3.2f, false, new Color(0.6f, 0.25f, 0.25f), "FRI\n13", "CLICK to flip");
        var mirror = Jinx("Mirror", "Broken Mirror", "Western",
            "Breaking a mirror brings seven years of bad luck.",
            InteractionType.Click, 2.8f, false, new Color(0.35f, 0.55f, 0.65f), "MIRROR", "CLICK to catch");
        mirror.fallDistance = 1.3f;
        var clock1111 = Jinx("Clock_1111", "11:11", "Modern",
            "Catching 11:11 on the clock - make a wish.",
            InteractionType.Hold, 3.5f, true, new Color(0.25f, 0.3f, 0.5f), "11:11", "HOLD to cover");

        // ---- Commute (street) ----
        var cat = Jinx("BlackCat", "Black Cat", "Western",
            "Linked to witches in medieval Europe. (In parts of the UK it's actually lucky!)",
            InteractionType.Drag, 4.5f, false, new Color(0.12f, 0.12f, 0.15f), "BLACK\nCAT", "DRAG the yarn away");
        cat.dragLabel = "YARN";
        cat.dropLabel = "LURE\nHERE";
        var ladder = Jinx("Ladder", "Walking Under a Ladder", "Western",
            "A leaning ladder forms a triangle - breaking it was said to tempt fate.",
            InteractionType.Drag, 4.5f, false, new Color(0.6f, 0.4f, 0.2f), "LADDER", "DRAG it aside");
        ladder.dropLabel = "MOVE\nHERE";
        var tails = Jinx("Coin_Tails", "Tails-up Coin", "Western",
            "Only pick up a penny if it's heads up.",
            InteractionType.Click, 3f, false, new Color(0.55f, 0.45f, 0.15f), "COIN\ntails", "CLICK to flip");
        var heads = Jinx("Coin_Heads", "Heads-up Coin", "Western",
            "Find a penny, pick it up, all day long you'll have good luck.",
            InteractionType.Click, 3f, true, new Color(0.55f, 0.45f, 0.15f), "COIN\nheads", "CLICK to flip");

        // ---- Daytime (office) ----
        var floor13 = Jinx("Elevator_13", "13th Floor", "Western",
            "Many buildings skip the 13th floor entirely.",
            InteractionType.Drag, 4.5f, false, new Color(0.4f, 0.4f, 0.45f), "FLOOR\n13", "DRAG the finger");
        floor13.dragLabel = "FINGER";
        floor13.dropLabel = "14";
        var vend666 = Jinx("Vending_666", "$6.66", "Western",
            "666 is the Number of the Beast.",
            InteractionType.Drag, 4.5f, false, new Color(0.55f, 0.2f, 0.35f), "$6.66", "DRAG a coin in");
        vend666.dragLabel = "COIN";
        vend666.dropOnSelf = true;
        var knock = Jinx("KnockOnWood", "\"Going great today\"", "Western",
            "Said something too optimistic? Knock on wood so you don't jinx it.",
            InteractionType.Mash, 3.2f, false, new Color(0.5f, 0.32f, 0.18f), "KNOCK", "MASH the desk");
        var vend777 = Jinx("Vending_777", "$7.77", "Western",
            "Triple sevens - the jackpot number.",
            InteractionType.Drag, 4.5f, true, new Color(0.55f, 0.2f, 0.35f), "$7.77", "DRAG a coin in");
        vend777.dragLabel = "COIN";
        vend777.dropOnSelf = true;

        var slots = new[]
        {
            Slot("1_Morning", "MORNING", "HOME", new Color(0.96f, 0.88f, 0.72f), 6f, 1,
                "Hm. Slept surprisingly well.", clock444, calendar, mirror, clock1111),
            Slot("2_Commute", "COMMUTE", "STREET", new Color(0.72f, 0.86f, 0.93f), 5f, 1,
                "Weird... today's going strangely well.", cat, ladder, tails, heads),
            Slot("3_Daytime", "DAYTIME", "OFFICE", new Color(0.82f, 0.84f, 0.8f), 5.5f, 2,
                "Maybe I should buy a lottery ticket.", floor13, vend666, knock, vend777),
        };

        AssetDatabase.SaveAssets();
        BuildScene(slots);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PrototypeSetup] Data and scene rebuilt: " + ScenePath);
    }

    static JinxData Jinx(string file, string name, string origin, string codex, InteractionType type,
        float timeLimit, bool lucky, Color color, string label, string hint)
    {
        var j = ScriptableObject.CreateInstance<JinxData>();
        j.displayName = name;
        j.origin = origin;
        j.codexLine = codex;
        j.interaction = type;
        j.timeLimit = timeLimit;
        j.isLucky = lucky;
        j.placeholderColor = color;
        j.label = label;
        j.hint = hint;
        AssetDatabase.CreateAsset(j, $"{JinxDir}/Jinx_{file}.asset");
        return j;
    }

    static TimeSlotData Slot(string file, string name, string place, Color background, float interval,
        int concurrent, string monologue, params JinxData[] jinxes)
    {
        var s = ScriptableObject.CreateInstance<TimeSlotData>();
        s.displayName = name;
        s.place = place;
        s.backgroundColor = background;
        s.spawnInterval = interval;
        s.duration = 90f;
        s.maxConcurrent = concurrent;
        s.monologue = monologue;
        s.jinxes = jinxes;
        AssetDatabase.CreateAsset(s, $"{SlotDir}/Slot_{file}.asset");
        return s;
    }

    static void BuildScene(TimeSlotData[] slots)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.position = new Vector3(0, 0, -10);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.4f; // 19.2 x 10.8 world units at 16:9
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = slots[0].backgroundColor;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<UniversalAdditionalCameraData>();
        camGo.AddComponent<Physics2DRaycaster>();

        var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.slots = slots;
        gm.cloverSprite = LoadSprite(CloverArtPath);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    /// <summary>First sprite generated from an asset (the Aseprite importer names it after the frame).</summary>
    static Sprite LoadSprite(string path)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite sprite) return sprite;
        return null;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
