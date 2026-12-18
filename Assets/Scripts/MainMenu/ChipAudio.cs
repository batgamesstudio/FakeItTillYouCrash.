using UnityEngine;

namespace FakeItTillYouCrash.MainMenu
{
    /// <summary>
    /// Dış ses dosyası gerektirmeyen prosedürel chiptune ses motoru.
    /// Kare/üçgen dalga ile menü SFX'leri ve kısa bir döngü müzik üretir (yer tutucu).
    /// </summary>
    public sealed class ChipAudio : MonoBehaviour
    {
        const int SR = 44100;
        enum Wave { Square, Pulse, Tri, Saw, Noise }

        static readonly System.Random Rng = new System.Random(7);

        AudioSource _sfx, _music;
        AudioClip _hover, _click, _back, _error, _boot, _tick, _key, _bgm;
        float _master = 0.7f;

        void Awake()
        {
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;

            _hover = Seq("hover", new[] { 880f }, 0.045f, 0.35f, Wave.Square);
            _tick = Seq("tick", new[] { 1320f }, 0.025f, 0.22f, Wave.Pulse);
            _click = Seq("click", new[] { 660f, 990f }, 0.05f, 0.45f, Wave.Square);
            _back = Seq("back", new[] { 520f, 390f }, 0.05f, 0.4f, Wave.Square);
            _error = Seq("error", new[] { 150f, 110f, 150f, 100f }, 0.06f, 0.5f, Wave.Saw);
            _boot = Seq("boot", new[] { 262f, 330f, 392f, 523f, 659f, 784f }, 0.07f, 0.4f, Wave.Tri);
            _key = Seq("key", new[] { 0f }, 0.014f, 0.28f, Wave.Noise);
            
_bgm = MakeMusic();
            ApplyVolume();
        }

        public void SetVolume(float v)
        {
            _master = Mathf.Clamp01(v);
            ApplyVolume();
        }

        void ApplyVolume()
        {
            if (_sfx != null) _sfx.volume = _master;
            if (_music != null) _music.volume = _master * 0.35f;
        }

        public void StartMusic()
        {
            if (_music.isPlaying) return;
            _music.clip = _bgm;
            _music.Play();
        }

        public void Hover() { _sfx.PlayOneShot(_hover, 0.5f); }
        public void Tick() { _sfx.PlayOneShot(_tick, 0.5f); }
        public void Click() { _sfx.PlayOneShot(_click, 0.8f); }
        public void Back() { _sfx.PlayOneShot(_back, 0.8f); }
        public void Error() { _sfx.PlayOneShot(_error, 0.8f); }
        public void Key() { _sfx.PlayOneShot(_key, 0.6f); }
        
public void Boot() { _sfx.PlayOneShot(_boot, 0.8f); }

        static AudioClip Seq(string name, float[] freqs, float noteDur, float vol, Wave wave)
        {
            int per = Mathf.Max(1, (int)(noteDur * SR));
            var d = new float[per * freqs.Length];
            for (int n = 0; n < freqs.Length; n++)
            {
                double ph = 0;
                for (int i = 0; i < per; i++)
                {
                    float env = 1f - i / (float)per;
                    env *= env;
                    float atk = Mathf.Min(1f, i / (0.002f * SR));
                    ph += freqs[n] / SR;
                    ph -= System.Math.Floor(ph);
                    d[n * per + i] = Osc(wave, (float)ph) * env * atk * vol;
                }
            }
            var c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static float Osc(Wave w, float ph)
        {
            switch (w)
            {
                case Wave.Square: return ph < 0.5f ? 1f : -1f;
                case Wave.Pulse: return ph < 0.25f ? 1f : -1f;
                case Wave.Tri: return 4f * Mathf.Abs(ph - 0.5f) - 1f;
                case Wave.Saw: return 2f * ph - 1f;
                default: return (float)(Rng.NextDouble() * 2.0 - 1.0);
            }
        }

        static float Freq(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }

        /// <summary>Am - F - C - G üzerinde arpej + bas + hi-hat, 4 ölçülük döngü.</summary>
        static AudioClip MakeMusic()
        {
            float bpm = 104f;
            int stepSamples = (int)(60f / bpm / 4f * SR);
            int steps = 64;
            var data = new float[stepSamples * steps];
            int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 60, 64, 67 }, new[] { 55, 59, 62 } };
            int[] bass = { 45, 41, 48, 43 };
            int[] pattern = { 0, 1, 2, 1, 2, 1, 0, 1, 0, 1, 2, 1, 2, 1, 2, 1 };
            float atkSamples = 0.004f * SR;

            for (int s = 0; s < steps; s++)
            {
                int bar = (s / 16) % 4;
                int st = s % 16;
                float fa = Freq(chords[bar][pattern[st]] + 12);
                float fb = Freq(bass[bar]);
                bool bassOn = true;
                bool hat = st % 4 == 2;
                double phA = 0;
                for (int i = 0; i < stepSamples; i++)
                {
                    float tt = i / (float)stepSamples;
                    float envA = Mathf.Pow(1f - tt, 1.8f) * Mathf.Min(1f, i / atkSamples);
                    phA += fa / SR; phA -= System.Math.Floor(phA);
                    float a = ((float)phA < 0.25f ? 1f : -1f) * 0.10f * envA;

                    float b = 0f;
                    if (bassOn)
                    {
                        int qi = (st % 4) * stepSamples + i;
                        float qt = qi / (4f * stepSamples);
                        float phB = (float)((fb * (double)qi / SR) % 1.0);
                        b = Mathf.Sin(phB * Mathf.PI * 2f) * 0.22f * Mathf.Pow(1f - qt, 0.9f);
                    }
                    float h = hat ? (float)(Rng.NextDouble() * 2.0 - 1.0) * 0.05f * Mathf.Pow(1f - tt, 4f) : 0f;
                    data[s * stepSamples + i] = a + b + h;
                }
            }
            var clip = AudioClip.Create("fityc_bgm", data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
