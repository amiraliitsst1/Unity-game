using UnityEngine;
using UnityEngine.Rendering;

namespace IranHighway.World
{
    /// <summary>Central place for every material. Uses the built-in Standard shader so the
    /// project has no render pipeline dependency.</summary>
    public static class MaterialLibrary
    {
        public static Material Asphalt { get; private set; }
        public static Material AsphaltShoulder { get; private set; }
        public static Material LaneWhite { get; private set; }
        public static Material LaneWhiteDashed { get; private set; }
        public static Material Concrete { get; private set; }
        public static Material Metal { get; private set; }
        public static Material DarkMetal { get; private set; }
        public static Material Ground { get; private set; }
        public static Material Sand { get; private set; }
        public static Material Bark { get; private set; }
        public static Material Leaves { get; private set; }
        public static Material LeavesDark { get; private set; }
        public static Material Mountain { get; private set; }
        public static Material LampGlow { get; private set; }
        public static Material CarGlass { get; private set; }
        public static Material CarTrim { get; private set; }
        public static Material CarChrome { get; private set; }
        public static Material Headlight { get; private set; }
        public static Material Taillight { get; private set; }
        public static Material Blinker { get; private set; }
        public static Material Tire { get; private set; }
        public static Material Rim { get; private set; }
        public static Material InteriorDark { get; private set; }
        public static Material InteriorLight { get; private set; }
        public static Material Screen { get; private set; }
        public static Material Needle { get; private set; }
        public static Material SignGreen { get; private set; }
        public static Material SignWhite { get; private set; }

        static bool _ready;
        static readonly System.Collections.Generic.List<Material> _paint = new System.Collections.Generic.List<Material>();

        public static void Initialize()
        {
            if (_ready) return;
            _ready = true;

            Asphalt = MakeStandard("Asphalt", new Color(0.28f, 0.28f, 0.29f), 0.22f, 0.10f, TextureFactory.Asphalt, new Vector2(3f, 6f));
            AsphaltShoulder = MakeStandard("AsphaltShoulder", new Color(0.24f, 0.24f, 0.25f), 0.15f, 0.08f, TextureFactory.AsphaltRough, new Vector2(2f, 6f));
            LaneWhite = Emissive("LaneWhite", new Color(0.93f, 0.93f, 0.90f), 0.35f);
            LaneWhiteDashed = Emissive("LaneWhiteDashed", new Color(0.90f, 0.90f, 0.87f), 0.35f);
            Concrete = MakeStandard("Concrete", new Color(0.70f, 0.69f, 0.66f), 0.05f, 0.35f, TextureFactory.Concrete, new Vector2(2f, 2f));
            Metal = MakeStandard("Metal", new Color(0.68f, 0.69f, 0.70f), 0.88f, 0.30f);
            DarkMetal = MakeStandard("DarkMetal", new Color(0.19f, 0.19f, 0.20f), 0.75f, 0.35f);
            Ground = MakeStandard("Ground", Color.white, 0.0f, 0.20f, TextureFactory.Ground, new Vector2(24f, 24f));
            Sand = MakeStandard("Sand", Color.white, 0.0f, 0.25f, TextureFactory.Sand, new Vector2(16f, 16f));
            Bark = MakeStandard("Bark", new Color(0.42f, 0.34f, 0.26f), 0.0f, 0.25f, TextureFactory.TreeBark, new Vector2(1f, 2f));
            Leaves = MakeStandard("Leaves", new Color(0.25f, 0.36f, 0.17f), 0.0f, 0.16f);
            LeavesDark = MakeStandard("LeavesDark", new Color(0.18f, 0.28f, 0.13f), 0.0f, 0.14f);
            Mountain = MakeStandard("Mountain", new Color(0.36f, 0.38f, 0.42f), 0.0f, 0.08f);
            LampGlow = Emissive("LampGlow", new Color(1f, 0.94f, 0.78f), 0.9f);
            CarGlass = Glass("CarGlass", new Color(0.09f, 0.11f, 0.13f), 0.25f, 0.9f);
            CarTrim = MakeStandard("CarTrim", new Color(0.07f, 0.07f, 0.08f), 0.35f, 0.55f);
            CarChrome = MakeStandard("CarChrome", new Color(0.86f, 0.87f, 0.88f), 0.98f, 0.12f);
            Headlight = Emissive("Headlight", new Color(0.92f, 0.95f, 1f), 0.7f);
            Taillight = Emissive("Taillight", new Color(0.75f, 0.05f, 0.04f), 0.55f);
            Blinker = Emissive("Blinker", new Color(0.95f, 0.42f, 0.03f), 0.45f);
            Tire = MakeStandard("Tire", new Color(0.055f, 0.055f, 0.06f), 0.05f, 0.62f);
            Rim = MakeStandard("Rim", new Color(0.78f, 0.79f, 0.80f), 0.92f, 0.22f);
            InteriorDark = MakeStandard("InteriorDark", new Color(0.10f, 0.10f, 0.11f), 0.05f, 0.55f);
            InteriorLight = MakeStandard("InteriorLight", new Color(0.34f, 0.33f, 0.32f), 0.0f, 0.62f);
            Screen = Emissive("Screen", new Color(0.10f, 0.22f, 0.34f), 0.5f);
            Needle = Emissive("Needle", new Color(1f, 0.35f, 0.20f), 0.4f);
            SignGreen = MakeStandard("SignGreen", new Color(0.05f, 0.32f, 0.18f), 0.1f, 0.45f);
            SignWhite = MakeStandard("SignWhite", new Color(0.88f, 0.88f, 0.86f), 0.0f, 0.4f);

            BuildPaintPalette();
        }

        static Material MakeStandard(string name, Color color, float metallic, float smoothness,
            Texture2D texture = null, Vector2? tiling = null)
        {
            var m = new Material(Shader.Find("Standard")) { name = name };
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            if (texture != null)
            {
                m.mainTexture = texture;
                m.mainTextureScale = tiling ?? Vector2.one;
            }
            return m;
        }

        static Material Emissive(string name, Color color, float smoothness)
        {
            var m = MakeStandard(name, color, 0f, smoothness);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 0.55f);
            return m;
        }

        static Material Glass(string name, Color color, float alpha, float smoothness)
        {
            var m = MakeStandard(name, new Color(color.r, color.g, color.b, alpha), 0.55f, smoothness);
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        static void BuildPaintPalette()
        {
            _paint.Clear();
            _paint.Add(Paint("PaintPearlWhite", new Color(0.92f, 0.92f, 0.90f)));
            _paint.Add(Paint("PaintSilver", new Color(0.62f, 0.64f, 0.66f)));
            _paint.Add(Paint("PaintGraphite", new Color(0.16f, 0.17f, 0.18f)));
            _paint.Add(Paint("PaintBlack", new Color(0.045f, 0.045f, 0.05f)));
            _paint.Add(Paint("PaintRed", new Color(0.52f, 0.05f, 0.05f)));
            _paint.Add(Paint("PaintBlue", new Color(0.06f, 0.16f, 0.42f)));
            _paint.Add(Paint("PaintBeige", new Color(0.72f, 0.68f, 0.58f)));
        }

        static Material Paint(string name, Color color)
        {
            var m = MakeStandard(name, color, 0.35f, 0.72f);
            m.SetFloat("_Glossiness", 0.78f);
            return m;
        }

        /// <summary>Dena Plus factory colour: pearl white.</summary>
        public static Material DenaPaint => _paint.Count > 0 ? _paint[0] : null;

        public static Material TrafficPaint(int index)
        {
            if (_paint.Count == 0) Initialize();
            return _paint[Mathf.Abs(index) % _paint.Count];
        }
    }
}
