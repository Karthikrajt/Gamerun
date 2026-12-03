using UnityEngine;

namespace WildRun
{
    public enum Sfx
    {
        Coin = 0,
        Gem,
        Jump,
        Slide,
        Lane,
        Stumble,
        Crash,
        Click,
        CountdownTick,
        CountdownGo
    }

    /// <summary>
    /// Plays sound effects from a small pool of AudioSources plus a looping jungle ambience. The clips are
    /// synthesised at start-up so the prototype ships without audio files; swap in recorded clips later.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private const int VoiceCount = 8;

        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];
        private AudioClip[] _clips;
        private AudioSource _ambience;
        private int _nextVoice;
        private int _coinStreak;
        private float _lastCoinTime = -10f;

        public bool Muted { get; private set; }

        public static AudioService Create(Transform parent)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            var service = go.AddComponent<AudioService>();
            service.Initialize();
            return service;
        }

        private void Initialize()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
                // Menu clicks must still be heard while the game (and its ambience) is paused.
                _voices[i].ignoreListenerPause = true;
            }

            _clips = new AudioClip[10];
            _clips[(int)Sfx.Coin] = Tone("Coin", 0.16f, new[] { 1318.5f, 1975.5f }, 18f, 0.5f);
            _clips[(int)Sfx.Gem] = Arpeggio("Gem", new[] { 1046.5f, 1318.5f, 1568f, 2093f }, 0.06f, 0.5f);
            _clips[(int)Sfx.Jump] = Sweep("Jump", 0.22f, 260f, 620f, 0.35f, 0.15f);
            _clips[(int)Sfx.Slide] = Noise("Slide", 0.35f, 0.25f, 6f, 0.6f);
            _clips[(int)Sfx.Lane] = Noise("Lane", 0.12f, 0.15f, 25f, 0.9f);
            _clips[(int)Sfx.Stumble] = Sweep("Stumble", 0.25f, 220f, 110f, 0.5f, 0.4f);
            _clips[(int)Sfx.Crash] = Crash("Crash", 0.7f);
            _clips[(int)Sfx.Click] = Tone("Click", 0.05f, new[] { 880f }, 60f, 0.35f);
            _clips[(int)Sfx.CountdownTick] = Tone("Tick", 0.15f, new[] { 660f }, 20f, 0.45f);
            _clips[(int)Sfx.CountdownGo] = Tone("Go", 0.35f, new[] { 988f, 1318.5f }, 8f, 0.5f);

            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.clip = JungleAmbience("JungleAmbience", 8f);
            _ambience.loop = true;
            _ambience.volume = 0.35f;
            _ambience.playOnAwake = false;
            _ambience.Play();
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            AudioListener.volume = muted ? 0f : 1f;
        }

        public void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            AudioClip clip = _clips[(int)sfx];
            if (clip == null) return;
            AudioSource voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % VoiceCount;
            voice.pitch = pitch;
            voice.volume = volume;
            voice.clip = clip;
            voice.Play();
        }

        /// <summary>Coin pickups rise in pitch when collected in quick succession.</summary>
        public void PlayCoin()
        {
            float now = Time.time;
            _coinStreak = now - _lastCoinTime < 0.6f ? Mathf.Min(_coinStreak + 1, 12) : 0;
            _lastCoinTime = now;
            Play(Sfx.Coin, 0.55f, Mathf.Pow(1.0293f, _coinStreak));
        }

        // ---- Synthesis helpers ----

        private static AudioClip Create(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float[] Buffer(float seconds)
        {
            return new float[Mathf.Max(1, Mathf.CeilToInt(seconds * SampleRate))];
        }

        private static AudioClip Tone(string name, float seconds, float[] frequencies, float decay, float gain)
        {
            float[] data = Buffer(seconds);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-decay * t) * Mathf.Clamp01(t * 400f);
                float v = 0f;
                for (int f = 0; f < frequencies.Length; f++)
                {
                    // Second partial enters slightly later for a "ka-ching".
                    float delay = f * 0.035f;
                    if (t >= delay) v += Mathf.Sin(2f * Mathf.PI * frequencies[f] * (t - delay)) / frequencies.Length;
                }

                data[i] = v * env * gain;
            }

            return Create(name, data);
        }

        private static AudioClip Arpeggio(string name, float[] notes, float step, float gain)
        {
            float seconds = notes.Length * step + 0.3f;
            float[] data = Buffer(seconds);
            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.RoundToInt(n * step * SampleRate);
                for (int i = start; i < data.Length; i++)
                {
                    float t = (i - start) / (float)SampleRate;
                    data[i] += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * Mathf.Exp(-9f * t) * gain / notes.Length * 1.8f;
                }
            }

            return Create(name, data);
        }

        private static AudioClip Sweep(string name, float seconds, float from, float to, float gain, float noise)
        {
            float[] data = Buffer(seconds);
            var random = new System.Random(name.Length);
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                float freq = Mathf.Lerp(from, to, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.2f));
                float n = (float)(random.NextDouble() * 2.0 - 1.0) * noise;
                data[i] = (Mathf.Sin(phase) * (1f - noise) + n) * env * gain;
            }

            return Create(name, data);
        }

        private static AudioClip Noise(string name, float seconds, float gain, float smoothing, float brightness)
        {
            float[] data = Buffer(seconds);
            var random = new System.Random(name.GetHashCode());
            float last = 0f;
            float alpha = Mathf.Clamp01(brightness);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                last = Mathf.Lerp(last, white, alpha);
                float env = Mathf.Sin(Mathf.PI * t) * Mathf.Exp(-t * smoothing * 0.1f);
                data[i] = last * env * gain;
            }

            return Create(name, data);
        }

        private static AudioClip Crash(string name, float seconds)
        {
            float[] data = Buffer(seconds);
            var random = new System.Random(7);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, white, 0.08f);
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 40f, t / seconds) * t) * Mathf.Exp(-6f * t);
                data[i] = (thump * 0.7f + low * 1.6f * Mathf.Exp(-5f * t)) * 0.6f;
            }

            return Create(name, data);
        }

        /// <summary>Soft wind/leaf noise with occasional bird calls and a faint insect buzz; loops seamlessly.</summary>
        private static AudioClip JungleAmbience(string name, float seconds)
        {
            float[] data = Buffer(seconds);
            var random = new System.Random(1234);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, white, 0.02f);
                float sway = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f);
                float insects = Mathf.Sin(2f * Mathf.PI * 4200f * t) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 23f * t)) * 0.012f;
                data[i] = low * 0.55f * sway + insects;
            }

            // Bird calls placed away from the loop seam.
            for (int b = 0; b < 6; b++)
            {
                float start = 0.5f + (float)random.NextDouble() * (seconds - 1.5f);
                float baseFreq = 1800f + (float)random.NextDouble() * 1600f;
                int chirps = 2 + random.Next(0, 3);
                for (int c = 0; c < chirps; c++)
                {
                    int s0 = Mathf.RoundToInt((start + c * 0.14f) * SampleRate);
                    int length = Mathf.RoundToInt(0.09f * SampleRate);
                    float phase = 0f;
                    for (int i = 0; i < length && s0 + i < data.Length; i++)
                    {
                        float u = i / (float)length;
                        phase += 2f * Mathf.PI * baseFreq * (1f + 0.35f * Mathf.Sin(u * Mathf.PI)) / SampleRate;
                        data[s0 + i] += Mathf.Sin(phase) * Mathf.Sin(u * Mathf.PI) * 0.08f;
                    }
                }
            }

            return Create(name, data);
        }
    }
}
