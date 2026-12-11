using System.Collections.Generic;
using UnityEngine;

// 80s-style sound effects, made in code: menu bleeps, jingles, the
// referee's whistle and the crowd. No audio files needed.
public static class RetroAudio
{
    // Switched off by the Sound option
    public static bool Enabled = true;

    private const int Rate = 44100;

    private static AudioSource source;

    private static readonly Dictionary<string, AudioClip> clips =
        new Dictionary<string, AudioClip>();

    // Static values survive between plays in the editor, so start fresh
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Enabled = true;
        source = null;
        clips.Clear();
    }

    // ---------------- Menus ----------------

    public static void Move()
    {
        Play("move", () => Beeps(0.09f, 0.25f, (880f, 0.03f)));
    }

    public static void Change()
    {
        Play("change", () => Beeps(0.09f, 0.25f, (1320f, 0.035f)));
    }

    public static void Select()
    {
        Play("select", () => Beeps(0.1f, 0.25f, (660f, 0.05f), (990f, 0.09f)));
    }

    public static void Back()
    {
        Play("back", () => Beeps(0.1f, 0.25f, (660f, 0.05f), (440f, 0.09f)));
    }

    // A cheery arpeggio as the menus open
    public static void Jingle()
    {
        Play("jingle", () => Beeps(0.09f, 0.5f,
            (523.25f, 0.08f), (659.25f, 0.08f), (783.99f, 0.08f),
            (1046.5f, 0.08f), (783.99f, 0.08f), (1046.5f, 0.3f)));
    }

    // ---------------- The match ----------------

    public static void KickOffWhistle()
    {
        Play("whistle kick off", () => Whistle(0.55f));
    }

    public static void FoulWhistle()
    {
        Play("whistle foul", () => Whistle(0.16f, 0.4f));
    }

    public static void HalfTimeWhistle()
    {
        Play("whistle half time", () => Whistle(0.3f, 0.8f));
    }

    public static void FullTimeWhistle()
    {
        Play("whistle full time", () => Whistle(0.3f, 0.3f, 1.1f));
    }

    // The crowd roars and a fanfare plays
    public static void Goal()
    {
        Play("crowd", Crowd);

        Play("goal fanfare", () => Beeps(0.08f, 0.25f,
            (392f, 0.07f), (523.25f, 0.07f), (659.25f, 0.07f), (783.99f, 0.07f),
            (1046.5f, 0.07f), (783.99f, 0.07f), (1046.5f, 0.45f)));
    }

    // ---------------- Playing ----------------

    static void Play(string key, System.Func<float[]> make)
    {
        if (!Enabled)
            return;

        if (!clips.TryGetValue(key, out AudioClip clip) || clip == null)
        {
            float[] samples = make();

            clip = AudioClip.Create(key, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);

            clips[key] = clip;
        }

        Source().PlayOneShot(clip);
    }

    static AudioSource Source()
    {
        if (source != null)
            return source;

        // Kept between scenes, so a sound can finish as a new match loads
        GameObject go = new GameObject("Retro Audio");
        Object.DontDestroyOnLoad(go);

        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        return source;
    }

    // ---------------- Making the sounds ----------------

    // Square-wave beeps, one note after another, like an old games
    // machine. duty is how "thin" the square wave sounds.
    static float[] Beeps(
        float volume,
        float duty,
        params (float frequency, float seconds)[] notes)
    {
        int total = 0;

        foreach (var note in notes)
            total += Mathf.CeilToInt(note.seconds * Rate);

        float[] samples = new float[total];
        int i = 0;
        double phase = 0.0;

        foreach (var note in notes)
        {
            int count = Mathf.CeilToInt(note.seconds * Rate);

            for (int n = 0; n < count; n++, i++)
            {
                float t = n / (float)Rate;

                float wave = phase < duty ? 1f : -1f;

                // Keep the wave centred on zero
                wave -= 2f * duty - 1f;

                // Quick fades stop clicks; a gentle decay sounds plucky
                float envelope =
                    Mathf.Min(1f, t / 0.003f) *
                    Mathf.Clamp01((note.seconds - t) / 0.01f) *
                    (1f - 0.4f * t / note.seconds);

                samples[i] = wave * envelope * volume;

                phase += note.frequency / Rate;

                if (phase >= 1.0)
                    phase -= 1.0;
            }
        }

        return samples;
    }

    // A referee's pea whistle: a high note with a fast trill. Each
    // number is one blast, in seconds.
    static float[] Whistle(params float[] blasts)
    {
        const float volume = 0.22f;
        int gap = Mathf.CeilToInt(0.12f * Rate);

        int total = 0;

        foreach (float blast in blasts)
            total += Mathf.CeilToInt(blast * Rate) + gap;

        float[] samples = new float[total];
        System.Random random = new System.Random(7);

        int i = 0;
        double phase = 0.0;

        foreach (float blast in blasts)
        {
            int count = Mathf.CeilToInt(blast * Rate);

            for (int n = 0; n < count; n++, i++)
            {
                float t = n / (float)Rate;

                // The pea rattling inside makes the pitch wobble quickly
                float trill = Mathf.Sin(2f * Mathf.PI * 27f * t);
                float frequency = 2850f + 220f * trill;

                float envelope =
                    Mathf.Min(1f, t / 0.02f) *
                    Mathf.Clamp01((blast - t) / 0.05f);

                float tone = Mathf.Sin((float)(phase * 2.0 * System.Math.PI));
                float breath = ((float)random.NextDouble() * 2f - 1f) * 0.12f;

                samples[i] =
                    (tone * (0.8f + 0.2f * trill) + breath) *
                    envelope * volume;

                phase += frequency / Rate;

                if (phase >= 1.0)
                    phase -= 1.0;
            }

            // A short silence between blasts
            i += gap;
        }

        return samples;
    }

    // A crowd roar: filtered noise that swells up and dies away
    static float[] Crowd()
    {
        const float seconds = 3.2f;
        const float loudest = 0.45f;

        int count = Mathf.CeilToInt(seconds * Rate);
        float[] samples = new float[count];
        System.Random random = new System.Random(11);

        float low1 = 0f;
        float low2 = 0f;
        float rumble = 0f;
        float peak = 0.0001f;

        for (int n = 0; n < count; n++)
        {
            float t = n / (float)Rate;
            float white = (float)random.NextDouble() * 2f - 1f;

            // Smoothing the hiss twice turns it into a roar...
            low1 += (white - low1) * 0.12f;
            low2 += (low1 - low2) * 0.12f;

            // ...and taking out the deep rumble stops it sounding like wind
            rumble += (low2 - rumble) * 0.01f;

            float roar = low2 - rumble;

            float swell =
                t < 0.25f ? t / 0.25f :
                t < 1.3f ? 1f :
                Mathf.Exp(-(t - 1.3f) * 2.2f);

            // Voices rising and falling
            float wobble =
                0.85f + 0.15f *
                Mathf.Sin(2f * Mathf.PI * 2.3f * t) *
                Mathf.Sin(2f * Mathf.PI * 0.7f * t + 1f);

            samples[n] = roar * swell * wobble;
            peak = Mathf.Max(peak, Mathf.Abs(samples[n]));
        }

        float scale = loudest / peak;

        for (int n = 0; n < count; n++)
            samples[n] *= scale;

        return samples;
    }
}
