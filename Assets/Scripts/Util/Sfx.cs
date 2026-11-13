using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sound hub, built in code like <see cref="Juice"/>. Every sound is played by id.
/// A clip at Resources/Sfx/&lt;id&gt; (e.g. Assets/Audio/Resources/Sfx/block.wav) replaces the synthesized
/// placeholder from <see cref="SfxSynth"/>, so real sounds drop in without touching code.
/// Music works the same way from Resources/Music/&lt;id&gt; and stays silent until a file exists.
/// </summary>
public class Sfx : MonoBehaviour
{
    public enum Bus { Sfx, UI, Music }

    const int VoiceCount = 16;
    const float DuckedMusic = 0.35f;

    // Pentatonic steps for chained clover pickups: each one lands a note higher, up to one octave
    // (higher than that the kalimba turns thin and beepy, so long streaks stay on the top note).
    static readonly int[] CloverScale = { 0, 2, 4, 7, 9, 12 };

    static Sfx I;
    static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

    public static float Master = 1f, SfxVolume = 1f, UIVolume = 0.8f, MusicVolume = 0.6f;

    readonly AudioSource[] voices = new AudioSource[VoiceCount];
    int nextVoice;

    AudioSource tension;
    float gazeThisFrame, gazeLevel;

    AudioSource music, musicOld;
    float duckUntil, duck = 1f;

    int cloverStep;
    float cloverLast = -10f;

    public static void Setup(Camera cam)
    {
        LoadVolumes();
        if (!FindAnyObjectByType<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();

        I = new GameObject("Sfx").AddComponent<Sfx>();
        for (int i = 0; i < VoiceCount; i++) I.voices[i] = I.NewSource();

        I.tension = I.NewSource();
        I.tension.clip = Clip("tension");
        I.tension.loop = true;

        I.music = I.NewSource();
        I.music.loop = true;
        I.musicOld = I.NewSource();
        I.musicOld.loop = true;
    }

    AudioSource NewSource()
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        return src;
    }

    // ---------- One-shots ----------

    /// <param name="jitter">Random pitch spread (0.05 = ±5%) so repeats don't sound copy-pasted.</param>
    public static void Play(string id, float volume = 1f, float pitch = 1f, float jitter = 0.05f, Bus bus = Bus.Sfx)
    {
        if (!I) return;
        var clip = Clip(id);
        if (!clip) return;

        var src = I.NextVoice();
        src.clip = clip;
        src.volume = volume * BusVolume(bus);
        src.pitch = pitch * Random.Range(1f - jitter, 1f + jitter);
        src.Play();
    }

    public static void UI(string id, float volume = 1f) => Play(id, volume, 1f, 0.03f, Bus.UI);

    /// <summary>Clover lands on the counter. Pickups in quick succession climb a scale.</summary>
    public static void Clover()
    {
        if (!I) return;
        float now = Time.unscaledTime;
        I.cloverStep = now - I.cloverLast > 0.6f ? 0 : Mathf.Min(I.cloverStep + 1, CloverScale.Length - 1);
        I.cloverLast = now;
        Play("clover", 0.55f, Mathf.Pow(2f, CloverScale[I.cloverStep] / 12f), 0f);
    }

    AudioSource NextVoice()
    {
        for (int i = 0; i < VoiceCount; i++)
        {
            var v = voices[(nextVoice + i) % VoiceCount];
            if (!v.isPlaying)
            {
                nextVoice = (nextVoice + i + 1) % VoiceCount;
                return v;
            }
        }
        // All busy: steal the oldest.
        var steal = voices[nextVoice];
        nextVoice = (nextVoice + 1) % VoiceCount;
        return steal;
    }

    // ---------- Gaze tension ----------

    /// <summary>
    /// Report how far a gaze line has travelled (0..1) this frame. The loudest report drives one shared
    /// tension drone, so several jinxes on screen don't turn into a wall of noise.
    /// </summary>
    public static void Gaze(float t)
    {
        if (I && t > I.gazeThisFrame) I.gazeThisFrame = Mathf.Clamp01(t);
    }

    // ---------- Music ----------

    /// <summary>
    /// Crossfade to Resources/Music/&lt;id&gt;, or to <paramref name="fallback"/> when that file doesn't exist
    /// (e.g. a Friday-the-13th track that falls back to the normal day music). Nothing found fades out.
    /// </summary>
    public static void Music(string id, string fallback = null)
    {
        if (!I) return;
        var clip = string.IsNullOrEmpty(id) ? null : Resources.Load<AudioClip>("Music/" + id);
        if (!clip && !string.IsNullOrEmpty(fallback)) clip = Resources.Load<AudioClip>("Music/" + fallback);
        if (clip && I.music.clip == clip && I.music.isPlaying) return;

        // Swap roles: the current track fades out on musicOld, the new one fades in.
        (I.music, I.musicOld) = (I.musicOld, I.music);
        I.music.Stop();
        I.music.clip = clip;
        I.music.volume = 0f;
        if (clip) I.music.Play();
    }

    /// <summary>Speeds the music up (Fever Time) or back to normal with 1.</summary>
    public static void MusicPitch(float pitch)
    {
        if (I) I.music.pitch = I.musicOld.pitch = pitch;
    }

    /// <summary>Lower the music for a moment so a big sound cuts through.</summary>
    public static void Duck(float seconds)
    {
        if (I) I.duckUntil = Mathf.Max(I.duckUntil, Time.unscaledTime + seconds);
    }

    // ---------- Volume ----------

    public static float BusVolume(Bus bus) => Master * (bus == Bus.UI ? UIVolume : bus == Bus.Music ? MusicVolume : SfxVolume);

    public static void SetVolume(Bus bus, float value)
    {
        value = Mathf.Clamp01(value);
        if (bus == Bus.UI) UIVolume = value;
        else if (bus == Bus.Music) MusicVolume = value;
        else SfxVolume = value;
        PlayerPrefs.SetFloat("vol_" + bus, value);
    }

    public static void SetMaster(float value)
    {
        Master = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("vol_master", Master);
    }

    static void LoadVolumes()
    {
        Master = PlayerPrefs.GetFloat("vol_master", Master);
        SfxVolume = PlayerPrefs.GetFloat("vol_" + Bus.Sfx, SfxVolume);
        UIVolume = PlayerPrefs.GetFloat("vol_" + Bus.UI, UIVolume);
        MusicVolume = PlayerPrefs.GetFloat("vol_" + Bus.Music, MusicVolume);
    }

    // ---------- Clips ----------

    static AudioClip Clip(string id)
    {
        if (Cache.TryGetValue(id, out var clip) && clip) return clip;
        clip = Resources.Load<AudioClip>("Sfx/" + id);
        if (!clip) clip = SfxSynth.Make(id);
        Cache[id] = clip;
        return clip;
    }

    // ---------- Per frame ----------

    void LateUpdate()
    {
        // Unscaled: hit-stop freezes time, the drone should keep breathing.
        float dt = Time.unscaledDeltaTime;

        float target = gazeThisFrame;
        gazeThisFrame = 0f;
        gazeLevel = Mathf.MoveTowards(gazeLevel, target, dt * (target > gazeLevel ? 4f : 6f));
        if (gazeLevel > 0.01f)
        {
            if (!tension.isPlaying) tension.Play();
            tension.volume = gazeLevel * gazeLevel * 0.3f * BusVolume(Bus.Sfx);
            tension.pitch = 0.8f + gazeLevel * 0.8f;
        }
        else if (tension.isPlaying) tension.Stop();

        duck = Mathf.MoveTowards(duck, Time.unscaledTime < duckUntil ? DuckedMusic : 1f, dt * 3f);
        music.volume = Mathf.MoveTowards(music.volume, BusVolume(Bus.Music) * duck, dt * 0.8f);
        if (musicOld.isPlaying)
        {
            musicOld.volume = Mathf.MoveTowards(musicOld.volume, 0f, dt * 0.8f);
            if (musicOld.volume <= 0f) musicOld.Stop();
        }
    }
}
