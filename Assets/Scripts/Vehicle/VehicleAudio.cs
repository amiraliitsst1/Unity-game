using UnityEngine;

namespace IranHighway.Vehicle
{
    /// <summary>
    /// Engine, horn, wind and crash sounds generated at runtime. No audio files are imported,
    /// so the project stays self-contained.
    /// </summary>
    public class VehicleAudio : MonoBehaviour
    {
        AudioSource _engine;
        AudioSource _wind;
        AudioSource _horn;
        AudioSource _oneShot;

        AudioClip _crashClip;
        float _hornCooldown;

        public void Initialize()
        {
            _engine = CreateSource("Engine", ProceduralAudio.EngineLoop(), 0.32f, true);
            _wind = CreateSource("Wind", ProceduralAudio.WindLoop(), 0.0f, true);
            _horn = CreateSource("Horn", ProceduralAudio.HornLoop(), 0.0f, true);
            _oneShot = CreateSource("OneShot", null, 0.85f, false);
            _crashClip = ProceduralAudio.Crash();
            if (_engine != null) _engine.Play();
            if (_wind != null) _wind.Play();
            if (_horn != null) _horn.Play();
        }

        AudioSource CreateSource(string name, AudioClip clip, float volume, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = loop;
            src.playOnAwake = false;
            src.volume = volume;
            src.spatialBlend = 0f;
            return src;
        }

        public void UpdateEngine(float rpm, float throttle, float speedKmh, bool driving)
        {
            if (_engine == null) return;
            float rpmNorm = Mathf.InverseLerp(CarSpec.IdleRpm, CarSpec.MaxEngineRpm, rpm);
            _engine.pitch = Mathf.Lerp(0.62f, 2.55f, rpmNorm) + throttle * 0.08f;
            _engine.volume = driving ? Mathf.Lerp(0.10f, 0.42f, rpmNorm) * (0.65f + throttle * 0.35f) : 0.06f;

            if (_wind != null)
            {
                float s = Mathf.Clamp01(speedKmh / 180f);
                _wind.volume = driving ? s * s * 0.16f : 0f;
                _wind.pitch = 0.9f + s * 0.5f;
            }
        }

        public void SetHorn(bool on, bool driving)
        {
            if (_horn == null) return;
            _horn.volume = (on && driving) ? 0.42f : 0f;
        }

        public void PlayCrash(float strength)
        {
            if (_oneShot == null || _crashClip == null) return;
            if (_hornCooldown > 0f) return;
            _hornCooldown = 0.25f;
            _oneShot.PlayOneShot(_crashClip, Mathf.Clamp01(0.35f + strength));
        }

        void Update()
        {
            if (_hornCooldown > 0f) _hornCooldown -= Time.deltaTime;
        }
    }

    /// <summary>Small helpers that build short looping AudioClips from maths.</summary>
    public static class ProceduralAudio
    {
        const int SampleRate = 44100;

        public static AudioClip EngineLoop()
        {
            const float seconds = 1.0f;
            int count = Mathf.RoundToInt(SampleRate * seconds);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                // A four-cylinder engine at 3000 rpm fires 100 times a second.
                float fire = 100f * t;
                float pulse = Mathf.Repeat(fire, 1f);
                float envelope = Mathf.Exp(-pulse * 7f);
                float fundamental = Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.45f;
                float second = Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.22f;
                float third = Mathf.Sin(2f * Mathf.PI * 300f * t) * 0.10f;
                float growl = Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.18f;
                data[i] = (fundamental + second + third + growl) * (0.45f + envelope * 0.55f) * 0.5f;
            }
            return MakeClip("EngineLoop", data);
        }

        public static AudioClip WindLoop()
        {
            int count = SampleRate;
            var data = new float[count];
            var rng = new System.Random(4242);
            float filtered = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                filtered = Mathf.Lerp(filtered, white, 0.06f);
                data[i] = filtered * 0.6f;
            }
            // fade the ends so the loop does not click
            int fade = 2000;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] *= k;
                data[count - 1 - i] *= k;
            }
            return MakeClip("WindLoop", data);
        }

        public static AudioClip HornLoop()
        {
            int count = SampleRate / 2;
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float a = Mathf.Sin(2f * Mathf.PI * 415f * t);
                float b = Mathf.Sin(2f * Mathf.PI * 520f * t);
                data[i] = Mathf.Sign(a * 0.6f + b * 0.5f) * 0.28f;
            }
            int fade = 400;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] *= k;
                data[count - 1 - i] *= k;
            }
            return MakeClip("HornLoop", data);
        }

        public static AudioClip Crash()
        {
            int count = (int)(SampleRate * 0.7f);
            var data = new float[count];
            var rng = new System.Random(777);
            float filtered = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)rng.NextDouble() * 2f - 1f;
                filtered = Mathf.Lerp(filtered, white, 0.35f);
                float metal = Mathf.Sin(2f * Mathf.PI * 180f * t * (1f - t)) * 0.3f;
                data[i] = (filtered * 0.7f + metal) * Mathf.Exp(-t * 5f);
            }
            return MakeClip("Crash", data);
        }

        static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
