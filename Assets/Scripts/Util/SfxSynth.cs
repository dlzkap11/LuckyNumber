using UnityEngine;

/// <summary>
/// Runtime-synthesized placeholder sounds (chiptune style), so the prototype needs no audio assets.
/// Each one stands in until a real file with the same id is put in Resources/Sfx (see <see cref="Sfx"/>).
/// </summary>
public static class SfxSynth
{
    const int Rate = 44100;

    enum Wave { Sine, Triangle, Square, Saw }

    // Note frequencies (Hz).
    const float E4 = 329.63f, F4 = 349.23f, Fs4 = 369.99f, G4 = 392f;
    const float C5 = 523.25f, E5 = 659.25f, G5 = 783.99f, B5 = 987.77f;
    const float C6 = 1046.5f, E6 = 1318.51f, G6 = 1567.98f, C7 = 2093f;

    public static AudioClip Make(string id)
    {
        float[] b;
        switch (id)
        {
            // ----- Jinx outcomes -----
            case "block": // fairy saves the day: bright rising arpeggio
                b = Buffer(0.45f);
                Tone(b, 0.00f, 0.20f, C6, C6, Wave.Triangle, 0.5f, decay: 2f);
                Tone(b, 0.05f, 0.20f, E6, E6, Wave.Triangle, 0.5f, decay: 2f);
                Tone(b, 0.10f, 0.20f, G6, G6, Wave.Triangle, 0.5f, decay: 2f);
                Tone(b, 0.15f, 0.30f, C7, C7, Wave.Triangle, 0.5f, decay: 2.5f);
                Tone(b, 0.15f, 0.30f, C7 * 1.5f, C7 * 1.5f, Wave.Sine, 0.15f, decay: 3f);
                break;

            case "jinxed": // comedic "wah-wahh"
                b = Buffer(0.75f);
                Noise(b, 0f, 0.06f, 0.35f, smooth: 0.8f);
                Tone(b, 0.00f, 0.22f, 330f, 250f, Wave.Square, 0.3f, decay: 0.6f, vibrato: 0.02f, vibratoRate: 7f);
                Tone(b, 0.22f, 0.50f, 250f, 130f, Wave.Square, 0.3f, decay: 1.2f, vibrato: 0.035f, vibratoRate: 7f);
                LowPass(b, 0.55f);
                break;

            case "lucky": // a lucky sign was seen: soft bell chord
                b = Buffer(1.0f);
                Bell(b, 0.00f, G5, 0.45f);
                Bell(b, 0.09f, C6, 0.4f);
                Bell(b, 0.18f, E6, 0.35f);
                break;

            case "oops": // blocked a lucky sign: "uh-oh"
                b = Buffer(0.5f);
                Tone(b, 0.00f, 0.14f, E5, E5, Wave.Triangle, 0.5f, decay: 1f);
                Tone(b, 0.14f, 0.32f, C5, C5 * 0.97f, Wave.Triangle, 0.5f, decay: 1.5f);
                break;

            case "spawn": // a jinx pops into the room
                b = Buffer(0.14f);
                Tone(b, 0f, 0.12f, 280f, 640f, Wave.Sine, 0.6f, decay: 1.2f);
                break;

            case "tension": // seamless 1 s loop; Sfx raises its pitch and volume as the gaze closes in
                b = Buffer(1f);
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    float tremolo = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 8f * t);
                    float tri = 4f * Mathf.Abs(Frac(220f * t) - 0.5f) - 1f;
                    b[i] = (tri * 0.6f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.25f) * tremolo;
                }
                return Finish(id, b, fadeOut: false);

            // ----- Interactions -----
            case "tap": // fairy cursor click
                b = Buffer(0.05f);
                Tone(b, 0f, 0.04f, 1400f, 900f, Wave.Sine, 0.5f, decay: 2f);
                break;

            case "knock": // knock on wood
                b = Buffer(0.12f);
                Tone(b, 0f, 0.10f, 230f, 140f, Wave.Sine, 0.9f, decay: 3f);
                Tone(b, 0f, 0.04f, 900f, 600f, Wave.Triangle, 0.25f, decay: 3f);
                Noise(b, 0f, 0.03f, 0.35f, smooth: 0.6f);
                break;

            case "cover": // the fairy's hand slaps down
                b = Buffer(0.15f);
                Tone(b, 0f, 0.13f, 170f, 70f, Wave.Sine, 0.9f, decay: 2f);
                Noise(b, 0f, 0.07f, 0.5f, smooth: 0.85f);
                break;

            case "grab":
                b = Buffer(0.08f);
                Tone(b, 0f, 0.07f, 500f, 950f, Wave.Sine, 0.6f, decay: 1.5f);
                break;

            case "hop": // a moving jinx hops (the magpie on the wire): a soft wooden boop, unlike the cursor's tap
                b = Buffer(0.1f);
                Tone(b, 0f, 0.09f, 260f, 420f, Wave.Triangle, 0.5f, decay: 1.8f);
                LowPass(b, 0.5f);
                break;

            case "sparkle":
                b = Buffer(0.2f);
                Tone(b, 0.00f, 0.12f, 1800f, 2600f, Wave.Sine, 0.5f, decay: 2f);
                Tone(b, 0.03f, 0.16f, 3600f, 3600f, Wave.Sine, 0.25f, decay: 3f);
                break;

            case "clover": // pitched by Sfx.Clover() to climb a scale
                b = Buffer(0.14f);
                Tone(b, 0f, 0.13f, C6, C6, Wave.Triangle, 0.6f, decay: 2.5f);
                Tone(b, 0f, 0.10f, C7, C7, Wave.Sine, 0.2f, decay: 3f);
                break;

            case "tick": // clock tick (last seconds, lottery reels)
                b = Buffer(0.03f);
                Noise(b, 0f, 0.012f, 0.5f, smooth: 0f);
                Tone(b, 0f, 0.025f, 3000f, 2600f, Wave.Sine, 0.4f, decay: 3f);
                break;

            // ----- UI -----
            case "ui_hover":
                b = Buffer(0.04f);
                Tone(b, 0f, 0.03f, 2000f, 2200f, Wave.Sine, 0.4f, decay: 2f);
                break;

            case "ui_click":
                b = Buffer(0.06f);
                Tone(b, 0f, 0.05f, 900f, 1250f, Wave.Square, 0.25f, decay: 2f);
                LowPass(b, 0.4f);
                break;

            case "buy": // ka-ching
                b = Buffer(0.5f);
                Tone(b, 0.00f, 0.08f, B5, B5, Wave.Square, 0.25f, decay: 0.5f);
                Tone(b, 0.08f, 0.40f, E6, E6, Wave.Square, 0.25f, decay: 2.5f);
                Tone(b, 0.08f, 0.40f, E6 * 2f, E6 * 2f, Wave.Sine, 0.12f, decay: 3f);
                LowPass(b, 0.3f);
                break;

            case "start":
                b = Buffer(0.55f);
                Tone(b, 0.00f, 0.25f, C5, C5, Wave.Triangle, 0.45f, decay: 2f);
                Tone(b, 0.07f, 0.25f, E5, E5, Wave.Triangle, 0.45f, decay: 2f);
                Tone(b, 0.14f, 0.25f, G5, G5, Wave.Triangle, 0.45f, decay: 2f);
                Tone(b, 0.21f, 0.34f, C6, C6, Wave.Triangle, 0.5f, decay: 2f);
                break;

            // ----- Week and jinx book -----
            case "morning": // a new day's card: wake-up chime
                b = Buffer(1.1f);
                Bell(b, 0.00f, C5, 0.35f);
                Bell(b, 0.12f, E5, 0.35f);
                Bell(b, 0.24f, G5, 0.35f);
                Bell(b, 0.36f, C6, 0.4f);
                break;

            case "ominous": // Friday the 13th: low tritone sting with a rumble
                b = Buffer(1.6f);
                Tone(b, 0f, 1.5f, 110f, 104f, Wave.Saw, 0.35f, decay: 1.2f, attack: 0.02f, vibrato: 0.01f, vibratoRate: 5f);
                Tone(b, 0f, 1.5f, 155.56f, 147f, Wave.Saw, 0.3f, decay: 1.2f, attack: 0.02f, vibrato: 0.01f, vibratoRate: 4.3f);
                Tone(b, 0f, 1.2f, 55f, 50f, Wave.Sine, 0.5f, decay: 1f, attack: 0.02f);
                Noise(b, 0f, 0.5f, 0.25f, smooth: 0.95f);
                LowPass(b, 0.8f);
                break;

            case "discover": // a jinx is new to the book
                b = Buffer(0.5f);
                Tone(b, 0.00f, 0.15f, G5, G5, Wave.Square, 0.2f, decay: 1.5f);
                Tone(b, 0.07f, 0.40f, G5 * 2f, G5 * 2f, Wave.Triangle, 0.4f, decay: 2.5f);
                Tone(b, 0.07f, 0.40f, G5 * 3f, G5 * 3f, Wave.Sine, 0.15f, decay: 3f);
                LowPass(b, 0.25f);
                break;

            case "page": // turning a page of the jinx book
                b = Buffer(0.22f);
                for (int i = 0; i < b.Length; i++)
                {
                    float k = i / (float)b.Length;
                    // Papery swish: noise that rises then falls, with a soft flutter.
                    b[i] = Random.Range(-1f, 1f) * Mathf.Sin(Mathf.PI * k) * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 30f * k));
                }
                LowPass(b, 0.6f);
                break;

            // ----- Lottery ending -----
            case "land": // a lottery digit lands
                b = Buffer(0.3f);
                Tone(b, 0f, 0.25f, C5, C5, Wave.Triangle, 0.5f, decay: 3f);
                Tone(b, 0f, 0.08f, 140f, 80f, Wave.Sine, 0.7f, decay: 2f);
                break;

            case "jackpot": // fanfare
                b = Buffer(1.2f);
                Tone(b, 0.00f, 0.12f, C5, C5, Wave.Square, 0.25f, decay: 0.8f);
                Tone(b, 0.10f, 0.12f, E5, E5, Wave.Square, 0.25f, decay: 0.8f);
                Tone(b, 0.20f, 0.12f, G5, G5, Wave.Square, 0.25f, decay: 0.8f);
                Tone(b, 0.30f, 0.85f, C6, C6, Wave.Square, 0.28f, decay: 0.8f, vibrato: 0.012f, vibratoRate: 6f);
                Tone(b, 0.30f, 0.85f, E5, E5, Wave.Triangle, 0.3f, decay: 0.8f);
                Tone(b, 0.30f, 0.85f, G5, G5, Wave.Triangle, 0.25f, decay: 0.8f);
                LowPass(b, 0.35f);
                break;

            case "sad": // sad trombone
                b = Buffer(1.9f);
                Tone(b, 0.00f, 0.30f, G4, G4, Wave.Saw, 0.3f, decay: 0.4f);
                Tone(b, 0.32f, 0.30f, Fs4, Fs4, Wave.Saw, 0.3f, decay: 0.4f);
                Tone(b, 0.64f, 0.30f, F4, F4, Wave.Saw, 0.3f, decay: 0.4f);
                Tone(b, 0.96f, 0.90f, E4, E4 * 0.98f, Wave.Saw, 0.32f, decay: 0.9f, vibrato: 0.03f, vibratoRate: 6f);
                LowPass(b, 0.75f);
                break;

            default:
                Debug.LogWarning($"Sfx: no placeholder for '{id}'. Add Resources/Sfx/{id} or a case in SfxSynth.");
                return null;
        }
        return Finish(id, b, fadeOut: true);
    }

    // ---------- Building blocks ----------

    static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

    static float Frac(float x) => x - Mathf.Floor(x);

    static float Osc(Wave wave, float phase)
    {
        switch (wave)
        {
            case Wave.Triangle: return 4f * Mathf.Abs(phase - 0.5f) - 1f;
            case Wave.Square: return phase < 0.5f ? 0.6f : -0.6f;
            case Wave.Saw: return (2f * phase - 1f) * 0.7f;
            default: return Mathf.Sin(2f * Mathf.PI * phase);
        }
    }

    /// <summary>A note sliding from f0 to f1 (exponentially, like pitch), with attack and a power-curve decay.</summary>
    /// <param name="decay">0 = held, 1 = linear fade, higher = plucky.</param>
    static void Tone(float[] buf, float start, float duration, float f0, float f1, Wave wave, float volume,
        float decay = 1f, float attack = 0.004f, float vibrato = 0f, float vibratoRate = 0f)
    {
        int s0 = (int)(start * Rate);
        int n = (int)(duration * Rate);
        float phase = 0f;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float k = i / (float)n;
            float t = i / (float)Rate;
            float f = f0 * Mathf.Pow(f1 / f0, k);
            if (vibrato > 0f) f *= 1f + vibrato * Mathf.Sin(2f * Mathf.PI * vibratoRate * t);
            phase = Frac(phase + f / Rate);

            float env = Mathf.Min(1f, t / attack) * Mathf.Pow(1f - k, decay);
            buf[s0 + i] += Osc(wave, phase) * volume * env;
        }
    }

    /// <summary>Struck bell: fundamental plus an inharmonic partial that dies faster.</summary>
    static void Bell(float[] buf, float start, float f, float volume)
    {
        Tone(buf, start, 0.75f, f, f, Wave.Sine, volume, decay: 3f);
        Tone(buf, start, 0.35f, f * 2.76f, f * 2.76f, Wave.Sine, volume * 0.3f, decay: 4f);
        Tone(buf, start, 0.2f, f * 5.4f, f * 5.4f, Wave.Sine, volume * 0.1f, decay: 4f);
    }

    /// <param name="smooth">0 = harsh hiss, close to 1 = dull thump.</param>
    static void Noise(float[] buf, float start, float duration, float volume, float smooth)
    {
        int s0 = (int)(start * Rate);
        int n = (int)(duration * Rate);
        float y = 0f;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            y = Mathf.Lerp(Random.Range(-1f, 1f), y, smooth);
            float env = 1f - i / (float)n;
            buf[s0 + i] += y * volume * env * (1f + smooth * 2f); // smoothing loses level; make it up
        }
    }

    /// <summary>One-pole low-pass over the whole buffer to take the edge off square and saw waves.</summary>
    static void LowPass(float[] buf, float amount)
    {
        float y = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            y = Mathf.Lerp(buf[i], y, amount);
            buf[i] = y;
        }
    }

    static AudioClip Finish(string id, float[] buf, bool fadeOut)
    {
        // Normalize so every placeholder sits at the same peak; loudness is set where it's played.
        float peak = 0f;
        foreach (var s in buf) peak = Mathf.Max(peak, Mathf.Abs(s));
        float gain = peak > 0f ? 0.8f / peak : 0f;

        int fade = fadeOut ? Mathf.Min(buf.Length, Rate / 200) : 0; // 5 ms, avoids an end click
        for (int i = 0; i < buf.Length; i++)
        {
            buf[i] *= gain;
            int fromEnd = buf.Length - 1 - i;
            if (fromEnd < fade) buf[i] *= fromEnd / (float)fade;
        }

        var clip = AudioClip.Create("Synth_" + id, buf.Length, 1, Rate, false);
        clip.SetData(buf, 0);
        return clip;
    }
}
