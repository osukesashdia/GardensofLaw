// Soft sound effects, generated in code (no audio files needed).
// Usage: Sfx.Play(Sfx.Click);  Sounds are gentle sine tones with a slow fade, suited to children.
using System.Collections.Generic;
using UnityEngine;

namespace GardenOfLaws
{
    public static class Sfx
    {
        public const string Hover = "hover", Click = "click", Snap = "snap", Success = "success",
                            Oops = "oops", Whoosh = "whoosh", Unlock = "unlock", Tick = "tick";

        public static float Volume = 0.55f;

        static AudioSource source;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        const int Rate = 44100;

        public static void Play(string name, float volume = 1f)
        {
            if (!Application.isPlaying) return;
            var src = Source();
            var clip = Get(name);
            if (clip != null) src.PlayOneShot(clip, Volume * volume);
        }

        static AudioSource Source()
        {
            if (source != null) return source;
            clips.Clear();
            if (Object.FindAnyObjectByType<AudioListener>() == null)
            {
                var cam = Camera.main;
                if (cam != null) cam.gameObject.AddComponent<AudioListener>();
                else new GameObject("AudioListener").AddComponent<AudioListener>();
            }
            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        static AudioClip Get(string name)
        {
            // "c != null" also catches clips destroyed when Play mode ended (domain reload is off in this project)
            if (clips.TryGetValue(name, out var c) && c != null) return c;
            float[] data;
            switch (name)
            {
                case Hover: data = Tone(new[] { 880f }, 0.07f, 0.12f); break;
                case Tick: data = Tone(new[] { 1320f }, 0.04f, 0.10f); break;
                case Click: data = Tone(new[] { 660f, 990f }, 0.12f, 0.25f); break;
                case Snap: data = Tone(new[] { 523f, 784f }, 0.10f, 0.30f); break;
                case Success: data = Arp(new[] { 523.3f, 659.3f, 784f, 1046.5f }, 0.09f, 0.55f, 0.32f); break;
                case Unlock: data = Arp(new[] { 784f, 987.8f, 1174.7f, 1568f, 1975.5f }, 0.07f, 0.8f, 0.26f); break;
                case Oops: data = Arp(new[] { 392f, 329.6f }, 0.14f, 0.35f, 0.28f); break;
                case Whoosh: data = Noise(0.9f, 0.35f); break;
                default: return null;
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
            return clip;
        }

        // ---- background music: a slow, quiet pentatonic lullaby, made once and looped ----
        static AudioSource music;
        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt("GardenOfLaws.music", 1) == 1;
            set { PlayerPrefs.SetInt("GardenOfLaws.music", value ? 1 : 0); PlayerPrefs.Save(); StartMusic(); }
        }

        public static void StartMusic()
        {
            if (!Application.isPlaying) return;
            Source();
            if (music == null)
            {
                var go = new GameObject("Music");
                Object.DontDestroyOnLoad(go);
                music = go.AddComponent<AudioSource>();
                music.loop = true;
                music.playOnAwake = false;
                music.volume = 0.22f;
            }
            if (music.clip == null) music.clip = MakeMusic();
            if (MusicOn && !music.isPlaying) music.Play();
            if (!MusicOn && music.isPlaying) music.Stop();
        }

        static AudioClip MakeMusic()
        {
            // C major pentatonic, 72 bpm, 8 bars of 4 beats; soft bell melody over a warm pad.
            float beat = 60f / 72f;
            int bars = 8, n = (int)(Rate * beat * 4 * bars);
            var d = new float[n];
            float[] scale = { 261.6f, 293.7f, 329.6f, 392f, 440f, 523.3f, 587.3f, 659.3f };
            int[] melody = { 4, 3, 2, -1, 3, 4, 5, -1, 4, 2, 1, -1, 2, 3, 2, -1,
                             2, 3, 4, -1, 5, 4, 3, -1, 2, 1, 0, -1, 1, 2, 0, -1 };
            float[][] chords = {
                new[] { 130.8f, 196f, 261.6f }, new[] { 110f, 164.8f, 220f },
                new[] { 98f, 146.8f, 196f }, new[] { 130.8f, 196f, 261.6f } };
            // pad: one chord per two bars, slow fade in and out
            for (int b = 0; b < bars; b++)
            {
                var ch = chords[(b / 2) % chords.Length];
                int start = (int)(Rate * beat * 4 * b), len = (int)(Rate * beat * 4);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / Rate, k = (float)i / len;
                    float env = Mathf.Sin(Mathf.PI * k);
                    float v = 0;
                    foreach (var f in ch) v += Mathf.Sin(2 * Mathf.PI * f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 2.001f * t) * 0.15f;
                    d[start + i] += v / ch.Length * env * 0.16f;
                }
            }
            // melody: one note per beat
            for (int k = 0; k < melody.Length; k++)
            {
                if (melody[k] < 0) continue;
                float f = scale[melody[k]];
                int start = (int)(Rate * beat * k), len = (int)(Rate * beat * 1.8f);
                for (int i = 0; i < len; i++)
                {
                    int j = (start + i) % n;
                    float t = (float)i / Rate;
                    float env = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-2.2f * t);
                    d[j] += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * f * t)) * env * 0.12f;
                }
            }
            var clip = AudioClip.Create("music", n, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        // ---- tiny synth ----

        static float Env(float t, float len) =>
            Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-4.5f * t / len);

        /// <summary>Notes played together (a soft bell: sine + a quiet octave).</summary>
        static float[] Tone(float[] freqs, float len, float amp)
        {
            int n = (int)(Rate * len * 2.2f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, e = Env(t, len * 2.2f), v = 0;
                foreach (var f in freqs) v += Mathf.Sin(2 * Mathf.PI * f * t) + 0.25f * Mathf.Sin(4 * Mathf.PI * f * t);
                d[i] = v / freqs.Length * e * amp;
            }
            return d;
        }

        /// <summary>Notes one after the other (a little melody).</summary>
        static float[] Arp(float[] freqs, float step, float tail, float amp)
        {
            int n = (int)(Rate * (step * freqs.Length + tail));
            var d = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = (int)(Rate * step * k);
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / Rate;
                    float e = Env(t, tail);
                    d[i] += (Mathf.Sin(2 * Mathf.PI * freqs[k] * t) + 0.2f * Mathf.Sin(4 * Mathf.PI * freqs[k] * t)) * e * amp * 0.6f;
                }
            }
            return d;
        }

        /// <summary>Soft wind: filtered noise that swells and fades.</summary>
        static float[] Noise(float len, float amp)
        {
            int n = (int)(Rate * len);
            var d = new float[n];
            var rnd = new System.Random(3);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float cutoff = 0.02f + 0.06f * Mathf.Sin(Mathf.PI * t);
                lp += ((float)rnd.NextDouble() * 2 - 1 - lp) * cutoff;
                d[i] = lp * Mathf.Sin(Mathf.PI * t) * amp * 4f;
            }
            return d;
        }
    }
}
