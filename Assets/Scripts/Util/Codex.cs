using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The jinx book: every jinx or lucky sign the player has ever met, kept across runs in PlayerPrefs
/// (browser storage on WebGL). Entries are keyed by the JinxData asset name.
/// </summary>
public static class Codex
{
    const string Key = "jinxBook.v1";
    static HashSet<string> found;

    /// <summary>Entries discovered since the scene loaded (cleared by <see cref="BeginRun"/>).</summary>
    public static readonly List<JinxData> NewThisRun = new List<JinxData>();

    static HashSet<string> Found
    {
        get
        {
            if (found != null) return found;
            found = new HashSet<string>();
            foreach (var id in PlayerPrefs.GetString(Key, "").Split('|'))
                if (id.Length > 0) found.Add(id);
            return found;
        }
    }

    public static void BeginRun() => NewThisRun.Clear();

    public static bool IsFound(JinxData jinx) => jinx && Found.Contains(jinx.name);

    /// <summary>Records a jinx the first time it is met. Returns true when it is new to the book.</summary>
    public static bool Discover(JinxData jinx)
    {
        if (!jinx || !Found.Add(jinx.name)) return false;
        NewThisRun.Add(jinx);
        try
        {
            PlayerPrefs.SetString(Key, string.Join("|", Found));
            PlayerPrefs.Save();
        }
        catch (System.Exception e)
        {
            // Storage can be blocked (private browsing); the book then only lasts this session.
            Debug.LogWarning("Jinx book not saved: " + e.Message);
        }
        return true;
    }

    /// <summary>How many of <paramref name="all"/> are in the book.</summary>
    public static int CountFound(IEnumerable<JinxData> all)
    {
        int n = 0;
        foreach (var j in all) if (IsFound(j)) n++;
        return n;
    }
}

/// <summary>One tab of the jinx book: a time slot and the jinxes that can appear in it, in order.</summary>
public class CodexPage
{
    public string title;
    public List<JinxData> entries = new List<JinxData>();

    /// <summary>Every jinx in <paramref name="pages"/>, once each (the magpie is in two rooms' worth of pages).</summary>
    public static List<JinxData> AllEntries(IEnumerable<CodexPage> pages)
    {
        var all = new List<JinxData>();
        if (pages == null) return all;
        foreach (var page in pages)
            foreach (var jinx in page.entries)
                if (!all.Contains(jinx)) all.Add(jinx);
        return all;
    }
}
