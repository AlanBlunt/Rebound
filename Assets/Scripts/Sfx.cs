using UnityEngine;

// All sound is generated from maths at startup. No audio files.
public class Sfx : MonoBehaviour
{
    const int SR = 44100;
    static Sfx I;

    AudioSource sfx, music;
    AudioClip bounce, rescue, upgrade, over;
    AudioClip[] perfect = new AudioClip[8];
    bool musicOff;

    // pentatonic notes: every extra combo step plays the next note up
    static readonly float[] Pent = { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f, 1174.7f, 1318.5f };

    void Awake()
    {
        I = this;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.volume = 0.35f;

        bounce = Tone(260f, 420f, 0.13f, 0.5f, false);
        for (int i = 0; i < perfect.Length; i++)
            perfect[i] = Tone(Pent[i], Pent[i] * 1.02f, 0.22f, 0.45f, false);
        rescue = Tone(120f, 900f, 0.6f, 0.3f, true);
        over = Tone(400f, 50f, 0.9f, 0.3f, true);
        upgrade = Seq(new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.4f);

        float[] tune =
        {
            261.6f, 329.6f, 392.0f, 329.6f,
            293.7f, 349.2f, 440.0f, 349.2f,
            261.6f, 329.6f, 392.0f, 523.3f,
            392.0f, 329.6f, 293.7f, 329.6f
        };
        music.clip = Seq(tune, 0.2f, 0.25f);
    }

    // A single sweeping note (f0 -> f1). square = harsher retro sound.
    static AudioClip Tone(float f0, float f1, float dur, float vol, bool square)
    {
        int n = (int)(SR * dur);
        float[] data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = Mathf.Lerp(f0, f1, t);
            phase += 2f * Mathf.PI * f / SR;
            float s = Mathf.Sin(phase);
            if (square) s = (s >= 0f ? 1f : -1f) * 0.5f;
            float env = Mathf.Clamp01(t * 20f) * (1f - t);
            data[i] = s * env * vol;
        }
        AudioClip c = AudioClip.Create("tone", n, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    // A row of notes played one after another.
    static AudioClip Seq(float[] freqs, float noteDur, float vol)
    {
        int per = (int)(SR * noteDur);
        float[] data = new float[per * freqs.Length];
        for (int n = 0; n < freqs.Length; n++)
        {
            float phase = 0f;
            for (int i = 0; i < per; i++)
            {
                float t = i / (float)per;
                phase += 2f * Mathf.PI * freqs[n] / SR;
                float env = Mathf.Clamp01(t * 30f) * Mathf.Pow(1f - t, 1.5f);
                float s = Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f);
                data[n * per + i] = s * env * vol;
            }
        }
        AudioClip c = AudioClip.Create("seq", data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    public static void Bounce() { if (I != null) I.sfx.PlayOneShot(I.bounce, 0.8f); }

    public static void Perfect(int combo)
    {
        if (I == null) return;
        int idx = Mathf.Clamp(combo - 1, 0, I.perfect.Length - 1);
        I.sfx.PlayOneShot(I.perfect[idx], 0.9f);
    }

    public static void Rescue() { if (I != null) I.sfx.PlayOneShot(I.rescue, 0.9f); }
    public static void Upgrade() { if (I != null) I.sfx.PlayOneShot(I.upgrade, 0.9f); }
    public static void GameOver() { if (I != null) I.sfx.PlayOneShot(I.over, 0.9f); }

    public static void StartMusic()
    {
        if (I != null && !I.musicOff && !I.music.isPlaying) I.music.Play();
    }

    public static void StopMusic()
    {
        if (I != null) I.music.Stop();
    }

    public static void ToggleMusic()
    {
        if (I == null) return;
        I.musicOff = !I.musicOff;
        if (I.musicOff) I.music.Pause();
        else I.music.Play();
    }
}
