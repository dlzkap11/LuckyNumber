using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sound hub, built in code like <see cref="Juice"/>. Every sound is played by id.
/// A clip at Resources/Sfx/&lt;id&gt; (e.g. Assets/Audio/Resources/Sfx/block.wav) replaces the synthesized
/// placeholder from <see cref="SfxSynth"/>, so real sounds drop in without touching code.
/// Music works the same way from Resources/Music/&lt;id&gt; and stays silent until a file exists.
///
/// Every effect is leveled to <see cref="ReferenceLoudness"/> when it loads, so how loud a file happens to be
/// doesn't matter: the volume passed to <see cref="Play"/> alone sets its place in the mix. Pass one of the
/// <see cref="Level"/> tiers rather than a raw number so sounds of the same weight stay equally loud.
/// </summary>
public class Sfx : MonoBehaviour
{
    public enum Bus { Sfx, UI, Music }

    /// <summary>
    /// Mix tiers for <see cref="Play"/>'s volume, about 3-4 dB apart. Measured against the music
    /// (-20 LUFS files at <see cref="MusicVolume"/> 0.6), Big sits ~8 dB over it, Feedback ~2 dB over and Soft just under.
    /// </summary>
    public static class Level
    {
        /// <summary>Rare, defining moments: jackpot, lottery miss, the day card, Fever Time.</summary>
        public const float Big = 1f;
        /// <summary>A result the player should notice: blocked, jinxed, lucky sign, purchase, game start.</summary>
        public const float Event = 0.7f;
        /// <summary>Direct response to an action, heard often: knock, cover, grab, clover, buttons, pages.</summary>
        public const float Feedback = 0.5f;
        /// <summary>Background detail: cursor taps, hover, the countdown tick, the gaze drone at full.</summary>
        public const float Soft = 0.32f;
        /// <summary>Rapid repeats that would get tiring any louder: the lottery spin ticks, jinx hops.</summary>
        public const float Faint = 0.2f;
    }

    /// <summary>
    /// Every clip is scaled so it measures this at volume 1: the mean of its loudest 100 ms and 400 ms
    /// K-weighted windows (LUFS-style), which treats a 30 ms click and a 2 s jingle fairly.
    /// </summary>
    const float ReferenceLoudness = -16f;

    const int VoiceCount = 16;
    const float DuckedMusic = 0.35f;

    // Pentatonic steps for chained clover pickups: each one lands a note higher, up to one octave
    // (higher than that the kalimba turns thin and beepy, so long streaks stay on the top note).
    static readonly int[] CloverScale = { 0, 2, 4, 7, 9, 12 };

    static Sfx I;
    static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
    static readonly Dictionary<AudioClip, float> Gain = new Dictionary<AudioClip, float>();

    // Master starts at 0.7 (-3 dB) to leave the player room to turn it up.
    // UI starts at 1 like Sfx so the Level tiers mean the same on both buses.
    public static float Master = 0.7f, SfxVolume = 1f, UIVolume = 1f, MusicVolume = 0.6f;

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

    /// <param name="volume">Place in the mix, normally a <see cref="Level"/> tier.</param>
    /// <param name="jitter">Random pitch spread (0.05 = ±5%) so repeats don't sound copy-pasted.</param>
    public static void Play(string id, float volume = Level.Event, float pitch = 1f, float jitter = 0.05f, Bus bus = Bus.Sfx)
    {
        if (!I) return;
        var clip = Clip(id);
        if (!clip) return;

        var src = I.NextVoice();
        src.clip = clip;
        src.volume = volume * GainOf(clip) * BusVolume(bus);
        src.pitch = pitch * Random.Range(1f - jitter, 1f + jitter);
        src.Play();
    }

    public static void UI(string id, float volume = Level.Event) => Play(id, volume, 1f, 0.03f, Bus.UI);

    /// <summary>Clover lands on the counter. Pickups in quick succession climb a scale.</summary>
    public static void Clover()
    {
        if (!I) return;
        float now = Time.unscaledTime;
        I.cloverStep = now - I.cloverLast > 0.6f ? 0 : Mathf.Min(I.cloverStep + 1, CloverScale.Length - 1);
        I.cloverLast = now;
        Play("clover", Level.Feedback, Mathf.Pow(2f, CloverScale[I.cloverStep] / 12f), 0f);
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

    /// <summary>Linear gain that brings <paramref name="clip"/> to <see cref="ReferenceLoudness"/>, measured once.</summary>
    static float GainOf(AudioClip clip)
    {
        if (!clip) return 1f;
        if (Gain.TryGetValue(clip, out float gain)) return gain;

        float? loudness = MeasureLoudness(clip);
        if (loudness == null) return 1f; // samples not readable yet: play as-is and try again next time
        gain = loudness.Value < -70f ? 1f : Mathf.Clamp(Mathf.Pow(10f, (ReferenceLoudness - loudness.Value) / 20f), 0.05f, 4f);
        Gain[clip] = gain;
        return gain;
    }

    /// <summary>
    /// Mean of the loudest 100 ms and 400 ms windows after BS.1770 K-weighting, in LUFS. Clips shorter than a
    /// window count as padded with silence, so a 30 ms click isn't scored like a held note. Null when the
    /// samples can't be read (the clip must be Decompress On Load, which is the import default here).
    /// </summary>
    static float? MeasureLoudness(AudioClip clip)
    {
        if (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData()) return null;
        if (clip.loadState != AudioDataLoadState.Loaded) return null;

        int channels = clip.channels, frames = clip.samples, fs = clip.frequency;
        if (frames == 0 || channels == 0) return null;
        var data = new float[frames * channels];
        if (!clip.GetData(data, 0)) return null;

        // K-weighting: high shelf (+4 dB above ~1.7 kHz) then a ~38 Hz high-pass, coefficients for any rate.
        double A = System.Math.Pow(10, 3.99984385397 / 40), w = 2 * System.Math.PI * 1681.9744509555319 / fs;
        double alpha = System.Math.Sin(w) / (2 * 0.7071752369554193), cos = System.Math.Cos(w), sq = 2 * System.Math.Sqrt(A) * alpha;
        double a0 = (A + 1) - (A - 1) * cos + sq;
        double sb0 = A * ((A + 1) + (A - 1) * cos + sq) / a0, sb1 = -2 * A * ((A - 1) + (A + 1) * cos) / a0;
        double sb2 = A * ((A + 1) + (A - 1) * cos - sq) / a0, sa1 = 2 * ((A - 1) - (A + 1) * cos) / a0;
        double sa2 = ((A + 1) - (A - 1) * cos - sq) / a0;

        w = 2 * System.Math.PI * 38.13547087613982 / fs;
        alpha = System.Math.Sin(w) / (2 * 0.5003270373253953);
        cos = System.Math.Cos(w);
        a0 = 1 + alpha;
        double hb0 = (1 + cos) / 2 / a0, hb1 = -(1 + cos) / a0, hb2 = hb0, ha1 = -2 * cos / a0, ha2 = (1 - alpha) / a0;

        // Per-frame power, summed over channels (all weighted 1, as BS.1770 does for L/R).
        var power = new double[frames];
        for (int c = 0; c < channels; c++)
        {
            double sx1 = 0, sx2 = 0, sy1 = 0, sy2 = 0, hx1 = 0, hx2 = 0, hy1 = 0, hy2 = 0;
            for (int i = 0; i < frames; i++)
            {
                double x = data[i * channels + c];
                double s = sb0 * x + sb1 * sx1 + sb2 * sx2 - sa1 * sy1 - sa2 * sy2;
                sx2 = sx1; sx1 = x; sy2 = sy1; sy1 = s;
                double h = hb0 * s + hb1 * hx1 + hb2 * hx2 - ha1 * hy1 - ha2 * hy2;
                hx2 = hx1; hx1 = s; hy2 = hy1; hy1 = h;
                power[i] += h * h;
            }
        }

        return (float)((LoudestWindow(power, fs / 10) + LoudestWindow(power, fs * 2 / 5)) / 2);
    }

    static double LoudestWindow(double[] power, int window)
    {
        double sum = 0, best = 0;
        for (int i = 0; i < power.Length; i++)
        {
            sum += power[i];
            if (i >= window) sum -= power[i - window];
            if (sum > best) best = sum;
        }
        return -0.691 + 10 * System.Math.Log10(System.Math.Max(best / window, 1e-12));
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
            tension.volume = gazeLevel * gazeLevel * Level.Soft * GainOf(tension.clip) * BusVolume(Bus.Sfx);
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
