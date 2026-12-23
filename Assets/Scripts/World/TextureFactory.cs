using UnityEngine;

namespace IranHighway.World
{
    /// <summary>Procedural textures so the project needs no imported art to run.</summary>
    public static class TextureFactory
    {
        static Texture2D _asphalt;
        static Texture2D _asphaltRough;
        static Texture2D _concrete;
        static Texture2D _ground;
        static Texture2D _sand;
        static Texture2D _treeBark;
        static Texture2D _softCircle;
        static Texture2D _roundedRect;
        static Texture2D _skid;

        public static Texture2D Asphalt => _asphalt ?? (_asphalt = BuildAsphalt(512, 0.34f));
        public static Texture2D AsphaltRough => _asphaltRough ?? (_asphaltRough = BuildAsphalt(512, 0.22f));
        public static Texture2D Concrete => _concrete ?? (_concrete = BuildNoise(256, new Color(0.62f, 0.62f, 0.60f), 0.18f, 5));
        public static Texture2D Ground => _ground ?? (_ground = BuildGround(512));
        public static Texture2D Sand => _sand ?? (_sand = BuildNoise(256, new Color(0.55f, 0.49f, 0.36f), 0.22f, 3));
        public static Texture2D TreeBark => _treeBark ?? (_treeBark = BuildNoise(128, new Color(0.26f, 0.19f, 0.13f), 0.3f, 1));
        public static Texture2D SoftCircle => _softCircle ?? (_softCircle = BuildSoftCircle(64));
        public static Texture2D RoundedRect => _roundedRect ?? (_roundedRect = BuildRoundedRect(64, 14));
        public static Texture2D Skid => _skid ?? (_skid = BuildSkid(64));

        static Texture2D NewTex(int w, int h, bool repeat = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            return t;
        }

        static Texture2D BuildAsphalt(int size, float baseValue)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            var rng = new System.Random(7411);
            float[] grain = new float[size * size];
            for (int i = 0; i < grain.Length; i++) grain[i] = (float)rng.NextDouble();

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = grain[y * size + x];
                    float blotch = Mathf.PerlinNoise(x * 0.02f, y * 0.02f);
                    float streaks = Mathf.PerlinNoise(x * 0.005f, y * 0.11f);
                    float v = baseValue + (n - 0.5f) * 0.18f + (blotch - 0.5f) * 0.10f + (streaks - 0.5f) * 0.05f;
                    v = Mathf.Clamp01(v);
                    byte b = (byte)(v * 255f);
                    px[y * size + x] = new Color32(b, b, (byte)Mathf.Min(255, b + 2), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static Texture2D BuildNoise(int size, Color baseColor, float amount, int seed)
        {
            var tex = NewTex(size, size);
            var rng = new System.Random(seed * 977 + 13);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)rng.NextDouble() - 0.5f;
                    float p = Mathf.PerlinNoise(x * 0.08f + seed, y * 0.08f + seed) - 0.5f;
                    float k = 1f + n * amount + p * amount * 0.8f;
                    px[y * size + x] = new Color(
                        Mathf.Clamp01(baseColor.r * k),
                        Mathf.Clamp01(baseColor.g * k),
                        Mathf.Clamp01(baseColor.b * k), 1f);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static Texture2D BuildGround(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float big = Mathf.PerlinNoise(x * 0.012f, y * 0.012f);
                    float small = Mathf.PerlinNoise(x * 0.16f, y * 0.16f);
                    float dry = Mathf.PerlinNoise(x * 0.05f + 11f, y * 0.05f + 7f);
                    Color grass = Color.Lerp(new Color(0.30f, 0.33f, 0.17f), new Color(0.42f, 0.44f, 0.22f), small);
                    Color dirt = Color.Lerp(new Color(0.44f, 0.38f, 0.27f), new Color(0.52f, 0.45f, 0.31f), small);
                    Color c = Color.Lerp(grass, dirt, Mathf.Clamp01((dry - 0.42f) * 2.2f));
                    c = Color.Lerp(c, c * 0.82f, big * 0.5f);
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static Texture2D BuildSoftCircle(int size)
        {
            var tex = NewTex(size, size, false);
            var px = new Color[size * size];
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / r;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        static Texture2D BuildRoundedRect(int size, int radius)
        {
            var tex = NewTex(size, size, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        static Texture2D BuildSkid(int size)
        {
            var tex = NewTex(size, size, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(x - size * 0.5f) / (size * 0.35f));
                    float grain = 0.7f + Mathf.PerlinNoise(x * 0.5f, y * 0.5f) * 0.3f;
                    px[y * size + x] = new Color(0f, 0f, 0f, edge * grain * 0.8f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }
    }
}
