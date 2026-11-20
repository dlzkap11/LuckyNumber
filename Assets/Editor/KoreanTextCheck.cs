using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Lists the text in the game's data (jinxes, time slots, days, shop items) that has no Korean entry in
/// Strings.Ko.cs. Text written in code is not covered; Loc.T warns about that in the Console as it shows up.
/// </summary>
public static class KoreanTextCheck
{
    const string MainScene = "Assets/Scenes/Main.unity";

    [MenuItem("LuckyNumber/Check Korean Text")]
    public static void Check()
    {
        var missing = new List<string>();
        void Need(string text, Object context, string field)
        {
            if (!Loc.HasKorean(text)) missing.Add($"{(context ? context.name : "?")}.{field}: \"{text}\"");
        }

        foreach (var guid in AssetDatabase.FindAssets("t:JinxData"))
        {
            var j = AssetDatabase.LoadAssetAtPath<JinxData>(AssetDatabase.GUIDToAssetPath(guid));
            Need(j.displayName, j, "displayName");
            Need(j.origin, j, "origin");
            Need(j.codexLine, j, "codexLine");
            Need(j.hint, j, "hint");
            Need(j.label, j, "label");
            Need(j.dragLabel, j, "dragLabel");
            Need(j.dropLabel, j, "dropLabel");
        }

        foreach (var guid in AssetDatabase.FindAssets("t:TimeSlotData"))
        {
            var s = AssetDatabase.LoadAssetAtPath<TimeSlotData>(AssetDatabase.GUIDToAssetPath(guid));
            Need(s.displayName, s, "displayName");
            Need(s.place, s, "place");
            Need(s.monologue, s, "monologue");
            if (s.stations == null) continue;
            foreach (var station in s.stations)
            {
                Need(station.name, s, "station");
                if (station.props == null) continue;
                foreach (var prop in station.props)
                    if (!prop.sprite) Need(prop.label, s, "prop");
            }
        }

        if (!Application.isPlaying && EditorSceneManager.GetActiveScene().path != MainScene)
        {
            if (Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(MainScene);
        }
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm)
        {
            for (int i = 0; i < gm.days.Length; i++)
            {
                var d = gm.days[i];
                Need(d.name, gm, $"days[{i}].name");
                Need(d.shortName, gm, $"days[{i}].shortName");
                Need(d.intro, gm, $"days[{i}].intro");
                if (i > 0) Need($"ON TO {d.name.Split(' ')[0]}", gm, "night button");
            }
            foreach (var u in gm.Upgrades)
            {
                Need(u.name, gm, $"upgrade {u.id}");
                Need(u.description, gm, $"upgrade {u.id} description");
            }
        }
        else missing.Add($"(no GameManager in {MainScene}: days and shop items not checked)");

        if (missing.Count == 0) Debug.Log("[KoreanTextCheck] Every piece of data text has Korean.");
        else Debug.LogWarning($"[KoreanTextCheck] {missing.Count} without Korean:\n" + string.Join("\n", missing));
        if (Application.isBatchMode) EditorApplication.Exit(missing.Count == 0 ? 0 : 1);
    }
}
