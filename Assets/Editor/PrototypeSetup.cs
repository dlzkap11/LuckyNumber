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
        pending.Clear();
        EnsureFolder("Assets/Data");
        EnsureFolder(JinxDir);
        EnsureFolder(SlotDir);
        EnsureFolder("Assets/Scenes");

        var morning = BuildMorning();
        var commute = BuildCommute();

        var daytime = BuildDaytime();

        var slots = new[]
        {
            morning,
            commute,
            daytime,
        };

        var savedSlots = CommitAssets();
        for (int i = 0; i < slots.Length; i++) slots[i] = savedSlots[slots[i]];
        AssetDatabase.SaveAssets();
        BuildScene(slots);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PrototypeSetup] Data and scene rebuilt: " + ScenePath);
    }

    /// <summary>
    /// Morning at home, scripted room by room: wake up -> bathroom -> breakfast -> front door.
    /// Each room only shows jinxes that fit what the protagonist is doing there.
    /// Positions are relative to the room centre (screen is 19.2 x 10.8, floor at y = -4.2).
    /// </summary>
    static TimeSlotData BuildMorning()
    {
        // Bedroom: the phone on the nightstand, the calendar on the wall.
        var phone644 = Jinx("Phone_644", "6:44 on the Phone", "East Asia",
            "4 sounds like the word for \"death\" in Korean, Chinese and Japanese.",
            InteractionType.Hold, 3.5f, false, new Color(0.18f, 0.2f, 0.28f), "6:44", "HOLD to cover");
        var phone707 = Jinx("Phone_707", "7:07 on the Phone", "Western",
            "Seven is the luckiest number in Western culture.",
            InteractionType.Hold, 3.5f, true, new Color(0.18f, 0.2f, 0.28f), "7:07", "HOLD to cover");
        var calendar = Jinx("Calendar_Fri13", "Friday the 13th", "Western",
            "The unluckiest date on the Western calendar.",
            InteractionType.Click, 3.2f, false, new Color(0.6f, 0.25f, 0.25f), "FRI\n13", "CLICK to flip");

        // Bathroom: brushing teeth in front of the mirror, the wall clock keeps ticking.
        var mirror = Jinx("Mirror", "Broken Mirror", "Western",
            "Breaking a mirror brings seven years of bad luck.",
            InteractionType.Click, 2.8f, false, new Color(0.35f, 0.55f, 0.65f), "MIRROR", "CLICK to catch");
        mirror.fallDistance = 1.3f;
        var clock744 = Jinx("Clock_744", "7:44 on the Clock", "East Asia",
            "Two 4s at once - double the bad luck in East Asia.",
            InteractionType.Hold, 3.5f, false, new Color(0.25f, 0.3f, 0.5f), "7:44", "HOLD to cover");
        var clock711 = Jinx("Clock_711", "7:11 on the Clock", "Western",
            "7 and 11 are the winning first rolls in dice games.",
            InteractionType.Hold, 3.5f, true, new Color(0.25f, 0.3f, 0.5f), "7:11", "HOLD to cover");

        // Kitchen: bread, salt, cutlery and coffee on the table.
        var salt = Jinx("Salt", "Spilled Salt", "Western",
            "Spilling salt is unlucky - toss a pinch over your left shoulder to blind the devil.",
            InteractionType.Drag, 5f, false, new Color(0.5f, 0.55f, 0.68f), "SALT\nspilled", "DRAG a pinch over\nhis left shoulder");
        salt.dragLabel = "PINCH";
        salt.dropLabel = "LEFT\nSHOULDER";
        salt.dropAtProtagonist = true;
        var knives = Jinx("Knives", "Crossed Knives", "Western",
            "Crossed knives on the table are said to bring a quarrel.",
            InteractionType.Click, 3.2f, false, new Color(0.45f, 0.47f, 0.52f), "KNIVES\ncrossed", "CLICK to uncross");
        var coffee = Jinx("Coffee", "Bubbles in Coffee", "Folk",
            "Bubbles floating in your coffee mean money is on its way.",
            InteractionType.Click, 3.2f, true, new Color(0.42f, 0.26f, 0.15f), "COFFEE\nbubbles", "CLICK to stir");

        // Front door: the umbrella stand and the horseshoe above the door.
        var umbrella = Jinx("Umbrella", "Umbrella Opened Indoors", "Western",
            "Opening an umbrella indoors invites bad luck.",
            InteractionType.Mash, 3.4f, false, new Color(0.7f, 0.2f, 0.3f), "UMBRELLA\nopening!", "MASH to keep shut");
        umbrella.mashCount = 4;
        var shoeDown = Jinx("Horseshoe_Down", "Upside-down Horseshoe", "Western",
            "Hung points-down, a horseshoe lets all its luck run out.",
            InteractionType.Click, 3f, false, new Color(0.45f, 0.4f, 0.36f), "SHOE\nn", "CLICK to flip");
        var shoeUp = Jinx("Horseshoe_Up", "Upright Horseshoe", "Western",
            "Hung points-up, a horseshoe holds your luck in.",
            InteractionType.Click, 3f, true, new Color(0.45f, 0.4f, 0.36f), "SHOE\nU", "CLICK to flip");

        var wood = new Color(0.6f, 0.42f, 0.28f);
        var white = new Color(0.95f, 0.95f, 0.96f);
        var glass = new Color(0.72f, 0.86f, 1f);

        var stations = new[]
        {
            new Station
            {
                name = "WAKE UP", action = StationAction.WakeUp, roomColor = new Color(0.86f, 0.83f, 0.95f),
                startSpot = new Vector2(-4.4f, -2.45f), heroSpot = new Vector2(-1.3f, -2.3f),
                duration = 20f, spawnInterval = 5f,
                jinxes = new[] { At(phone644, 1.6f, -1.75f), At(calendar, 5.8f, 1.2f), At(phone707, 1.6f, -1.75f) },
                props = new[]
                {
                    Prop("WINDOW", -4.5f, 2.0f, 3.2f, 2.4f, glass),
                    Prop("BED", -4.5f, -3.5f, 5.2f, 1.4f, new Color(0.45f, 0.55f, 0.82f)),
                    Prop("", -6.5f, -2.6f, 1.3f, 0.5f, white),
                    Prop("NIGHTSTAND", 1.6f, -3.4f, 1.8f, 1.6f, wood),
                },
            },
            new Station
            {
                name = "BRUSH TEETH", action = StationAction.BrushTeeth, roomColor = new Color(0.8f, 0.92f, 0.95f),
                heroSpot = new Vector2(1.0f, -2.3f),
                duration = 18f, spawnInterval = 5f,
                jinxes = new[] { At(mirror, 4.0f, 1.2f), At(clock744, -4.6f, 2.2f), At(clock711, -4.6f, 2.2f) },
                props = new[]
                {
                    Prop("MIRROR", 4.0f, 1.2f, 2.6f, 3.0f, new Color(0.75f, 0.82f, 0.88f)),
                    Prop("SINK", 4.0f, -3.3f, 3.0f, 1.8f, white),
                    Prop("TOILET", -6.5f, -3.1f, 1.6f, 2.2f, white),
                    Prop("TOWEL", -2.6f, 0.4f, 1.0f, 1.6f, new Color(0.95f, 0.62f, 0.62f)),
                },
            },
            new Station
            {
                name = "BREAKFAST", action = StationAction.EatBread, roomColor = new Color(0.98f, 0.9f, 0.75f),
                heroSpot = new Vector2(-3.0f, -2.3f),
                duration = 20f, spawnInterval = 5f,
                jinxes = new[] { At(salt, 2.4f, -1.9f), At(knives, 6.6f, -1.9f), At(coffee, 4.5f, -1.9f) },
                props = new[]
                {
                    Prop("FRIDGE", -7.6f, -1.6f, 2.2f, 5.2f, new Color(0.86f, 0.89f, 0.92f)),
                    Prop("WINDOW", 3.0f, 2.2f, 3.2f, 2.2f, glass),
                    Prop("TABLE", 3.0f, -3.5f, 7.6f, 1.4f, wood),
                },
            },
            new Station
            {
                name = "OFF TO WORK", action = StationAction.PutOnShoes, roomColor = new Color(0.9f, 0.85f, 0.78f),
                heroSpot = new Vector2(0.6f, -2.3f), exitSpot = new Vector2(5.6f, -2.3f),
                duration = 16f, spawnInterval = 5f,
                jinxes = new[] { At(umbrella, -5.0f, -1.3f), At(shoeDown, 5.6f, 2.8f), At(shoeUp, 5.6f, 2.8f) },
                props = new[]
                {
                    Prop("DOOR", 5.6f, -1.4f, 2.8f, 5.6f, new Color(0.5f, 0.32f, 0.2f)),
                    Prop("", 4.6f, -1.4f, 0.3f, 0.3f, new Color(0.95f, 0.8f, 0.3f)),
                    Prop("SHOES", -1.2f, -3.9f, 2.4f, 0.6f, new Color(0.35f, 0.3f, 0.3f)),
                    Prop("STAND", -5.0f, -3.4f, 1.0f, 1.6f, new Color(0.55f, 0.5f, 0.45f)),
                },
            },
        };

        return Slot("1_Morning", "MORNING", "HOME", new Color(0.96f, 0.88f, 0.72f), 5f, 1,
            "Hm. Slept surprisingly well.", stations, new JinxData[0]);
    }

    /// <summary>
    /// Commute, scripted spot by spot: alley -> construction sidewalk -> bus stop -> office entrance.
    /// The protagonist walks in from the left, as if he just stepped out of the house.
    /// </summary>
    static TimeSlotData BuildCommute()
    {
        // Alley: a cat on the path, magpies on the power line.
        var cat = Jinx("BlackCat", "Black Cat", "Western",
            "Linked to witches in medieval Europe. (In parts of the UK it's actually lucky!)",
            InteractionType.Drag, 4.5f, false, new Color(0.12f, 0.12f, 0.15f), "BLACK\nCAT", "DRAG the yarn away");
        cat.dragLabel = "YARN";
        cat.dropLabel = "LURE\nHERE";
        var magpie = Jinx("Magpie_One", "A Single Magpie", "UK",
            "From the rhyme: \"One for sorrow, two for joy.\"",
            InteractionType.Click, 3f, false, new Color(0.2f, 0.25f, 0.35f), "MAGPIE\nx1", "CLICK to call a friend");
        var magpies = Jinx("Magpie_Two", "Two Magpies", "UK",
            "\"...two for joy.\" A pair of magpies is a good sign.",
            InteractionType.Click, 3f, true, new Color(0.2f, 0.25f, 0.35f), "MAGPIE\nx2", "CLICK to call a friend");

        // Construction sidewalk: a ladder over the path, a coin on the ground.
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

        // Bus stop: the number on the arriving bus.
        var bus44 = Jinx("Bus_44", "Bus No. 44", "East Asia",
            "Double 4s - a number many in Korea, China and Japan would rather skip.",
            InteractionType.Hold, 3.5f, false, new Color(0.2f, 0.5f, 0.35f), "BUS\n44", "HOLD to cover");
        var bus77 = Jinx("Bus_77", "Bus No. 77", "Western",
            "Double sevens - a lucky ride.",
            InteractionType.Hold, 3.5f, true, new Color(0.2f, 0.5f, 0.35f), "BUS\n77", "HOLD to cover");

        // Office entrance: a crack in the pavement, a clover in the planter.
        var crack = Jinx("Crack", "Stepping on a Crack", "Western",
            "\"Step on a crack, break your mother's back.\"",
            InteractionType.Drag, 4.5f, false, new Color(0.38f, 0.36f, 0.34f), "CRACK", "DRAG the mat over it");
        crack.dragLabel = "MAT";
        crack.dropOnSelf = true;
        var clover = Jinx("FourLeafClover", "Four-leaf Clover", "Irish",
            "Only about 1 in 5,000 clovers has four leaves - finding one is pure luck.",
            InteractionType.Click, 3.2f, true, new Color(0.3f, 0.6f, 0.3f), "", "CLICK to pick");
        clover.sprite = LoadSprite(CloverArtPath);

        var sky = new Color(0.72f, 0.86f, 0.95f);
        var brick = new Color(0.7f, 0.45f, 0.38f);
        var concrete = new Color(0.72f, 0.72f, 0.74f);

        var stations = new[]
        {
            new Station
            {
                name = "ALLEY", action = StationAction.Whistle, roomColor = sky,
                startSpot = new Vector2(-11f, -2.3f), heroSpot = new Vector2(-3.5f, -2.3f),
                duration = 19f, spawnInterval = 5f,
                jinxes = new[] { At(cat, 2.5f, -3.3f), At(magpie, 4.5f, 2.4f), At(magpies, 4.5f, 2.4f) },
                props = new[]
                {
                    Prop("", 0f, 1.55f, 20f, 0.08f, new Color(0.2f, 0.2f, 0.2f)),  // power line
                    Prop("POLE", 7.5f, -0.5f, 0.4f, 7.4f, new Color(0.45f, 0.38f, 0.3f)),
                    Prop("BRICK WALL", -6.5f, -1.4f, 5f, 5.6f, brick),
                    Prop("TRASH", 0.2f, -3.5f, 1.2f, 1.4f, new Color(0.35f, 0.45f, 0.4f)),
                },
            },
            new Station
            {
                name = "SIDEWALK", action = StationAction.CheckWatch, roomColor = sky,
                heroSpot = new Vector2(-3.5f, -2.3f),
                duration = 18f, spawnInterval = 5f,
                jinxes = new[] { At(ladder, 1.0f, -1.4f), At(tails, 4.5f, -3.5f), At(heads, 4.5f, -3.5f) },
                props = new[]
                {
                    Prop("SCAFFOLD", 2.5f, 0.5f, 9f, 7f, new Color(0.85f, 0.75f, 0.45f)),
                    Prop("CONE", -7.0f, -3.6f, 0.8f, 1.2f, new Color(0.95f, 0.5f, 0.2f)),
                    Prop("CONE", 7.5f, -3.6f, 0.8f, 1.2f, new Color(0.95f, 0.5f, 0.2f)),
                },
            },
            new Station
            {
                name = "BUS STOP", action = StationAction.WaitForBus, roomColor = sky,
                heroSpot = new Vector2(-2.5f, -2.3f),
                duration = 19f, spawnInterval = 5f,
                jinxes = new[] { At(bus44, 4.8f, 0.2f), At(magpie, -6.5f, 2.4f), At(bus77, 4.8f, 0.2f) },
                props = new[]
                {
                    Prop("BUS", 5.2f, -1.0f, 8.4f, 5.4f, new Color(0.3f, 0.65f, 0.45f)),
                    Prop("BUS STOP", -5.0f, -0.2f, 0.3f, 8f, new Color(0.3f, 0.3f, 0.35f)),
                    Prop("BENCH", -5.5f, -3.7f, 3f, 0.6f, new Color(0.55f, 0.4f, 0.3f)),
                    Prop("", 0f, 1.55f, 20f, 0.08f, new Color(0.2f, 0.2f, 0.2f)),  // power line
                },
            },
            new Station
            {
                name = "OFFICE", action = StationAction.FixTie, roomColor = new Color(0.78f, 0.82f, 0.88f),
                heroSpot = new Vector2(-2.8f, -2.3f), exitSpot = new Vector2(5.5f, -2.3f),
                duration = 16f, spawnInterval = 5f,
                jinxes = new[] { At(crack, 1.8f, -3.5f), At(clover, -6.8f, -2.2f) },
                props = new[]
                {
                    Prop("", 4.5f, 0.6f, 9f, 9.6f, concrete),  // building
                    Prop("OFFICE", 5.5f, 2.6f, 3.4f, 0.9f, new Color(0.85f, 0.85f, 0.88f)),  // sign above the door
                    Prop("DOOR", 5.5f, -1.4f, 3f, 5.6f, new Color(0.6f, 0.8f, 0.9f)),
                    Prop("PLANTER", -6.8f, -3.6f, 2.4f, 1.2f, new Color(0.5f, 0.35f, 0.25f)),
                },
            },
        };

        return Slot("2_Commute", "COMMUTE", "STREET", sky, 5f, 1,
            "Weird... today's going strangely well.", stations, new JinxData[0]);
    }

    /// <summary>
    /// Office day, scripted room by room: elevator -> desk -> break room -> meeting room, then home.
    /// The busiest part of the day: up to two jinxes at once (maxConcurrent 2), so the desk, break
    /// room and meeting room each have at least two separate spots.
    /// </summary>
    static TimeSlotData BuildDaytime()
    {
        // Elevator: which button gets pressed.
        var floor13 = Jinx("Elevator_13", "13th Floor", "Western",
            "Many buildings skip the 13th floor entirely.",
            InteractionType.Drag, 4.5f, false, new Color(0.4f, 0.4f, 0.45f), "FLOOR\n13", "DRAG the finger");
        floor13.dragLabel = "FINGER";
        floor13.dropLabel = "14";
        var floor4 = Jinx("Elevator_4", "4th Floor", "East Asia",
            "Many buildings in Korea, China and Japan label the 4th floor \"F\" instead.",
            InteractionType.Drag, 4.5f, false, new Color(0.4f, 0.4f, 0.45f), "FLOOR\n4", "DRAG the finger");
        floor4.dragLabel = "FINGER";
        floor4.dropLabel = "5";
        var floor7 = Jinx("Elevator_7", "7th Floor", "Western",
            "Lucky seven - a good floor to work on.",
            InteractionType.Drag, 4.5f, true, new Color(0.4f, 0.4f, 0.45f), "FLOOR\n7", "DRAG the finger");
        floor7.dragLabel = "FINGER";
        floor7.dropLabel = "8";

        // Desk: tempting fate out loud, the wrong pen, a lucky cat on the shelf.
        var knock = Jinx("KnockOnWood", "\"Going great today\"", "Western",
            "Said something too optimistic? Knock on wood so you don't jinx it.",
            InteractionType.Mash, 3.2f, false, new Color(0.5f, 0.32f, 0.18f), "KNOCK", "MASH the desk");
        var redPen = Jinx("RedPen", "Name in Red Ink", "Korea",
            "Writing a living person's name in red is unlucky in Korea - red ink was used for the dead.",
            InteractionType.Click, 3.2f, false, new Color(0.75f, 0.15f, 0.15f), "RED\nPEN", "CLICK to swap pens");
        var luckyCat = Jinx("LuckyCat", "Beckoning Cat", "Japan",
            "The maneki-neko's waving paw beckons good fortune and customers.",
            InteractionType.Click, 3.2f, true, new Color(0.95f, 0.85f, 0.4f), "LUCKY\nCAT", "CLICK to stop it");

        // Break room: the vending machine price, a coworker's sneeze.
        var vend666 = Jinx("Vending_666", "$6.66", "Western",
            "666 is the Number of the Beast.",
            InteractionType.Drag, 4.5f, false, new Color(0.55f, 0.2f, 0.35f), "$6.66", "DRAG a coin in");
        vend666.dragLabel = "COIN";
        vend666.dropOnSelf = true;
        var vend777 = Jinx("Vending_777", "$7.77", "Western",
            "Triple sevens - the jackpot number.",
            InteractionType.Drag, 4.5f, true, new Color(0.55f, 0.2f, 0.35f), "$7.77", "DRAG a coin in");
        vend777.dragLabel = "COIN";
        vend777.dropOnSelf = true;
        var sneeze = Jinx("Sneeze", "Unanswered Sneeze", "Western",
            "\"Bless you!\" was once said to keep the soul from escaping with the sneeze.",
            InteractionType.Click, 3f, false, new Color(0.55f, 0.6f, 0.75f), "ACHOO!", "CLICK to say\n\"bless you\"");

        // Meeting room: thirteen at the table, the sales figure on the whiteboard.
        var seats13 = Jinx("Seats_13", "Thirteen at a Table", "Western",
            "Thirteen at the table recalls the Last Supper - the 13th guest is said to be doomed.",
            InteractionType.Click, 3.4f, false, new Color(0.45f, 0.35f, 0.3f), "SEATS\n13", "CLICK to add a chair");
        var sales888 = Jinx("Sales_888", "Sales of 888", "China",
            "8 sounds like \"prosper\" in Chinese - 888 is triple fortune.",
            InteractionType.Click, 3.4f, true, new Color(0.2f, 0.45f, 0.3f), "SALES\n888", "CLICK to erase");

        var wall = new Color(0.86f, 0.88f, 0.84f);
        var wood = new Color(0.6f, 0.42f, 0.28f);
        var metal = new Color(0.62f, 0.64f, 0.68f);

        var stations = new[]
        {
            new Station
            {
                name = "ELEVATOR", action = StationAction.WaitForBus, roomColor = new Color(0.82f, 0.82f, 0.86f),
                startSpot = new Vector2(-11f, -2.3f), heroSpot = new Vector2(-2.5f, -2.3f),
                duration = 18f, spawnInterval = 4.5f,
                jinxes = new[] { At(floor13, 3.2f, -0.6f), At(floor4, 3.2f, -0.6f), At(floor7, 3.2f, -0.6f) },
                props = new[]
                {
                    Prop("ELEVATOR", 4.7f, -1.4f, 6.4f, 5.6f, metal),
                    Prop("", 4.7f, 2.2f, 2.6f, 0.8f, new Color(0.2f, 0.2f, 0.25f)),  // floor display
                    Prop("PLANT", -7.2f, -3.0f, 1.2f, 2.4f, new Color(0.35f, 0.6f, 0.35f)),
                },
            },
            new Station
            {
                name = "MY DESK", action = StationAction.Typing, roomColor = wall,
                heroSpot = new Vector2(-3.0f, -2.3f),
                duration = 21f, spawnInterval = 4f,
                jinxes = new[] { At(knock, 4.8f, -2.0f), At(redPen, 1.3f, -2.0f), At(luckyCat, 6.5f, 2.2f) },
                props = new[]
                {
                    Prop("DESK", 2.6f, -3.5f, 8f, 1.4f, wood),
                    Prop("MONITOR", 3.0f, 0.2f, 2.4f, 1.8f, new Color(0.2f, 0.22f, 0.28f)),
                    Prop("SHELF", 6.5f, 1.3f, 3.2f, 0.3f, wood),
                    Prop("WINDOW", -5.5f, 2.0f, 3.4f, 2.4f, new Color(0.72f, 0.86f, 1f)),
                },
            },
            new Station
            {
                name = "BREAK ROOM", action = StationAction.SipCoffee, roomColor = new Color(0.95f, 0.88f, 0.8f),
                heroSpot = new Vector2(-1.5f, -2.3f),
                duration = 21f, spawnInterval = 4f,
                jinxes = new[] { At(vend666, 5.0f, 0.2f), At(sneeze, -6.2f, 1.6f), At(vend777, 5.0f, 0.2f) },
                props = new[]
                {
                    Prop("VENDING", 5.0f, -1.0f, 3.2f, 6.2f, new Color(0.75f, 0.3f, 0.35f)),
                    Prop("COWORKER", -6.2f, -1.9f, 1.8f, 4.4f, new Color(0.55f, 0.45f, 0.6f)),
                    Prop("SOFA", -3.2f, -3.6f, 3.0f, 1.2f, new Color(0.4f, 0.5f, 0.6f)),
                },
            },
            new Station
            {
                name = "MEETING", action = StationAction.Presenting, roomColor = new Color(0.84f, 0.86f, 0.92f),
                heroSpot = new Vector2(-1.4f, -2.3f), exitSpot = new Vector2(7.6f, -2.3f),
                duration = 18f, spawnInterval = 4f,
                jinxes = new[] { At(seats13, 3.6f, -1.9f), At(sales888, -4.6f, 1.4f) },
                props = new[]
                {
                    Prop("WHITEBOARD", -4.6f, 1.2f, 4.6f, 3.0f, new Color(0.97f, 0.97f, 0.97f)),
                    Prop("TABLE", 2.4f, -3.5f, 7.2f, 1.4f, wood),
                    Prop("EXIT", 7.6f, -1.4f, 2.4f, 5.6f, new Color(0.5f, 0.32f, 0.2f)),
                },
            },
        };

        return Slot("3_Daytime", "DAYTIME", "OFFICE", wall, 4f, 2,
            "Maybe I should buy a lottery ticket.", stations, new JinxData[0]);
    }

    static StationJinx At(JinxData jinx, float x, float y) => new StationJinx { jinx = jinx, position = new Vector2(x, y) };

    static PropBox Prop(string label, float x, float y, float w, float h, Color color) =>
        new PropBox { label = label, position = new Vector2(x, y), size = new Vector2(w, h), color = color };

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
        pending.Add((j, $"{JinxDir}/Jinx_{file}.asset"));
        return j;
    }

    static TimeSlotData Slot(string file, string name, string place, Color background, float interval,
        int concurrent, string monologue, params JinxData[] jinxes)
        => Slot(file, name, place, background, interval, concurrent, monologue, null, jinxes);

    static TimeSlotData Slot(string file, string name, string place, Color background, float interval,
        int concurrent, string monologue, Station[] stations, JinxData[] jinxes)
    {
        var s = ScriptableObject.CreateInstance<TimeSlotData>();
        s.displayName = name;
        s.place = place;
        s.backgroundColor = background;
        s.spawnInterval = interval;
        s.duration = 90f;
        s.maxConcurrent = concurrent;
        s.monologue = monologue;
        s.stations = stations;
        s.jinxes = jinxes;
        pending.Add((s, $"{SlotDir}/Slot_{file}.asset"));
        return s;
    }

    /// <summary>Instances created this run, written to disk together by <see cref="CommitAssets"/>.</summary>
    static readonly List<(ScriptableObject asset, string path)> pending = new List<(ScriptableObject, string)>();

    /// <remarks>
    /// Assets are written only after every field is set (fallDistance, dragLabel, stations ...).
    /// An existing asset is updated in place (same GUID, so .meta files and references stay stable);
    /// a new one is created. Jinxes go first and the time slots are re-pointed at the saved jinx
    /// assets. Finally any generated asset that wasn't produced this run is deleted.
    /// </remarks>
    /// <returns>Each time slot instance mapped to the asset it was saved as.</returns>
    static Dictionary<TimeSlotData, TimeSlotData> CommitAssets()
    {
        var savedSlots = new Dictionary<TimeSlotData, TimeSlotData>();
        var keep = new HashSet<string>();
        var saved = new Dictionary<JinxData, JinxData>();

        foreach (var (asset, path) in pending)
        {
            if (asset is JinxData jinx) saved[jinx] = (JinxData)Save(asset, path);
        }

        JinxData Saved(JinxData j) => j != null && saved.TryGetValue(j, out var s) ? s : j;
        foreach (var (asset, path) in pending)
        {
            if (!(asset is TimeSlotData slot)) continue;
            if (slot.jinxes != null)
                for (int i = 0; i < slot.jinxes.Length; i++) slot.jinxes[i] = Saved(slot.jinxes[i]);
            if (slot.stations != null)
                foreach (var station in slot.stations)
                    if (station.jinxes != null)
                        foreach (var entry in station.jinxes) entry.jinx = Saved(entry.jinx);
            savedSlots[slot] = (TimeSlotData)Save(asset, path);
        }

        ScriptableObject Save(ScriptableObject asset, string path)
        {
            keep.Add(path);
            var existing = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (existing != null && existing.GetType() == asset.GetType())
            {
                EditorUtility.CopySerialized(asset, existing);
                existing.name = System.IO.Path.GetFileNameWithoutExtension(path);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        foreach (var guid in AssetDatabase.FindAssets("", new[] { JinxDir, SlotDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!keep.Contains(path) && !AssetDatabase.IsValidFolder(path)) AssetDatabase.DeleteAsset(path);
        }
        pending.Clear();
        return savedSlots;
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
