using System;
using System.Collections.Generic;
using UnityEngine;

public enum Language { English, Korean }

/// <summary>
/// The game's language. Text is written in English in code and data; <see cref="T"/> looks up its Korean
/// translation (Strings.Ko.cs) by that English text, so a string without a translation shows in English.
/// The choice is kept in PlayerPrefs. Changing it reloads the scene, since the UI is built once in code.
/// </summary>
public static class Loc
{
    const string Key = "language";
    static Language? current;

    public static Language Current
    {
        get
        {
            if (current.HasValue) return current.Value;
            Language lang;
            try
            {
                // First visit: follow the system (on WebGL, the browser) language.
                lang = PlayerPrefs.HasKey(Key)
                    ? (Language)PlayerPrefs.GetInt(Key)
                    : Application.systemLanguage == SystemLanguage.Korean ? Language.Korean : Language.English;
            }
            catch (Exception)
            {
                lang = Language.English;
            }
            current = lang;
            return lang;
        }
    }

    public static bool Korean => Current == Language.Korean;

    public static void Set(Language language)
    {
        current = language;
        try
        {
            PlayerPrefs.SetInt(Key, (int)language);
            PlayerPrefs.Save();
        }
        catch (Exception e)
        {
            // Storage can be blocked (private browsing); the choice then only lasts this session.
            Debug.LogWarning("Language not saved: " + e.Message);
        }
    }

    /// <summary>The text in the current language: <paramref name="english"/> itself, or its translation.</summary>
    public static string T(string english)
    {
        if (!Korean || string.IsNullOrEmpty(english)) return english;
        if (Strings.Ko.TryGetValue(Normalize(english), out var ko)) return ko;
        if (HasHangul(english)) return english;   // built from Korean text already (e.g. a shop description)
#if UNITY_EDITOR
        if (warned.Add(english)) Debug.LogWarning($"[Loc] No Korean text for \"{english}\"");
#endif
        return english;
    }

    /// <summary><see cref="string.Format(string, object[])"/> on the translated format string.</summary>
    public static string F(string englishFormat, params object[] args) => string.Format(T(englishFormat), args);

    /// <summary>True when <paramref name="english"/> has a Korean translation (for the editor check).</summary>
    public static bool HasKorean(string english) =>
        string.IsNullOrEmpty(english) || Strings.Ko.ContainsKey(Normalize(english));

    // Text from assets may carry Windows line endings or a trailing space; match on the plain text.
    static string Normalize(string s) => s.Replace("\r\n", "\n").Trim();

    static bool HasHangul(string s)
    {
        foreach (char c in s)
            if (c >= '가' && c <= '힣') return true;
        return false;
    }

#if UNITY_EDITOR
    static readonly HashSet<string> warned = new HashSet<string>();
#endif
}
