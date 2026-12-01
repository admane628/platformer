using System.Collections.Generic;
using UnityEngine;

public enum Sfx { Good, Water, Junk, Streak, Wave, Shield, HillWarning, Win, Lose }

/// <summary>Effets sonores synthétisés au lancement : aucun fichier audio à fournir.</summary>
[RequireComponent(typeof(AudioSource))]
public class SfxPlayer : MonoBehaviour
{
    const int Rate = 22050;
    readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        clips[Sfx.Good] = Make("bon", 0f, new[] { 660f, 880f }, 0.07f);
        clips[Sfx.Water] = Make("eau", 0f, new[] { 520f, 620f }, 0.06f);
        clips[Sfx.Junk] = Make("croustillant", 0.6f, new[] { 220f, 150f }, 0.08f);
        clips[Sfx.Streak] = Make("serie", 0f, new[] { 523f, 659f, 784f, 1047f }, 0.08f);
        clips[Sfx.Wave] = Make("vague", 0.25f, new[] { 180f, 130f, 100f }, 0.1f);
        clips[Sfx.Shield] = Make("bouclier", 0f, new[] { 990f, 1320f }, 0.09f);
        clips[Sfx.HillWarning] = Make("montee", 0f, new[] { 440f, 440f, 590f }, 0.12f);
        clips[Sfx.Win] = Make("victoire", 0f, new[] { 523f, 659f, 784f, 659f, 784f, 1047f }, 0.12f);
        clips[Sfx.Lose] = Make("defaite", 0f, new[] { 392f, 330f, 262f, 196f }, 0.16f);
    }

    static AudioClip Make(string name, float noise, float[] notes, float noteLength)
    {
        int perNote = (int)(Rate * noteLength);
        var data = new float[perNote * notes.Length];
        var random = new System.Random(name.Length);
        for (int n = 0; n < notes.Length; n++)
        {
            for (int i = 0; i < perNote; i++)
            {
                float envelope = Mathf.Min(1f, i / 200f) * (1f - i / (float)perNote);
                float tone = Mathf.Sin(2f * Mathf.PI * notes[n] * i / Rate);
                float grain = (float)(random.NextDouble() * 2.0 - 1.0);
                data[n * perNote + i] = 0.35f * envelope * Mathf.Lerp(tone, grain, noise);
            }
        }
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void Play(Sfx sfx)
    {
        AudioClip clip;
        if (source != null && clips.TryGetValue(sfx, out clip)) source.PlayOneShot(clip);
    }
}
