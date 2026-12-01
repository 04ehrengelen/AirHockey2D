using UnityEngine;

/// <summary>
/// Generates and plays lightweight procedural arcade SFX for hits, goals, and match wins.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ArcadeSfxManager : MonoBehaviour
{
    private const int SampleRate = 44100;

    private AudioSource audioSource;
    private AudioClip paddleHitClip;
    private AudioClip wallHitClip;
    private AudioClip playerGoalClip;
    private AudioClip opponentGoalClip;
    private AudioClip victoryClip;

    private float lastHitTime = -1f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        paddleHitClip = BuildHitClip("SfxPaddleHit", 0.085f, 480f, 170f, 0.55f);
        wallHitClip = BuildHitClip("SfxWallHit", 0.07f, 260f, 105f, 0.40f);
        playerGoalClip = BuildArpeggioClip("SfxPlayerGoal", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f, 0.45f);
        opponentGoalClip = BuildArpeggioClip("SfxOpponentGoal", new[] { 440f, 523.25f, 659.25f }, 0.12f, 0.42f);
        victoryClip = BuildArpeggioClip("SfxVictory", new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f }, 0.13f, 0.50f);
    }

    public void PlayPaddleHit(float speed)
    {
        if (Time.unscaledTime - lastHitTime < 0.045f)
            return;

        lastHitTime = Time.unscaledTime;
        float t = Mathf.Clamp01(speed / 12f);
        audioSource.pitch = Mathf.Lerp(0.92f, 1.18f, t);
        audioSource.PlayOneShot(paddleHitClip, Mathf.Lerp(0.45f, 0.85f, t));
    }

    public void PlayWallHit(float speed)
    {
        if (Time.unscaledTime - lastHitTime < 0.045f)
            return;

        lastHitTime = Time.unscaledTime;
        float t = Mathf.Clamp01(speed / 12f);
        audioSource.pitch = Mathf.Lerp(0.95f, 1.12f, t);
        audioSource.PlayOneShot(wallHitClip, Mathf.Lerp(0.35f, 0.70f, t));
    }

    public void PlayGoal(bool isPlayer1Scorer)
    {
        audioSource.pitch = 1f;
        audioSource.PlayOneShot(isPlayer1Scorer ? playerGoalClip : opponentGoalClip, 0.85f);
    }

    public void PlayVictory()
    {
        audioSource.pitch = 1f;
        audioSource.PlayOneShot(victoryClip, 0.9f);
    }

    private static AudioClip BuildHitClip(string name, float duration, float startFreq, float endFreq, float volume)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float progress = (float)i / samples;
            float freq = Mathf.Lerp(startFreq, endFreq, progress);
            phase += 2f * Mathf.PI * freq / SampleRate;

            float attack = Mathf.Clamp01(i / (SampleRate * 0.004f));
            float decay = Mathf.Exp(-progress * 6.5f);
            float sample = Mathf.Sin(phase) * attack * decay * volume;
            data[i] = Mathf.Clamp(sample, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildArpeggioClip(string name, float[] notes, float noteDuration, float volume)
    {
        int samplesPerNote = Mathf.CeilToInt(SampleRate * noteDuration);
        int tailSamples = Mathf.CeilToInt(SampleRate * 0.18f);
        int totalSamples = notes.Length * samplesPerNote + tailSamples;
        float[] data = new float[totalSamples];

        for (int n = 0; n < notes.Length; n++)
        {
            float freq = notes[n];
            int start = n * samplesPerNote;
            int length = (n == notes.Length - 1) ? samplesPerNote + tailSamples : samplesPerNote + (int)(SampleRate * 0.06f);
            float phase = 0f;

            for (int i = 0; i < length && start + i < totalSamples; i++)
            {
                float t = (float)i / length;
                phase += 2f * Mathf.PI * freq / SampleRate;

                float attack = Mathf.Clamp01(i / (SampleRate * 0.008f));
                float decay = Mathf.Exp(-t * 4.5f);
                float tone = (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f)) * 0.77f;
                data[start + i] = Mathf.Clamp(data[start + i] + tone * attack * decay * volume, -1f, 1f);
            }
        }

        AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
