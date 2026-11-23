using System;
using System.Collections.Generic;
using GantryTool.Data;
using UnityEngine;

namespace GantryTool.Render
{
    /// <summary>
    /// Runtime materials. The shader and render layer are borrowed from a loaded vanilla prop that uses
    /// "Custom/Props/Prop/Default", so we never depend on Shader.Find succeeding for a stripped shader.
    ///
    /// Prop shader map packing (AssetImporterTextureLoader.cs:387-417, defaults at :48):
    ///   _XYSMap: R,G = normal X/Y (0.5 = flat), B = 1 - specular.
    ///   _ACIMap: R = 1 - alpha, G = 1 - colour-variation mask, B = illumination.
    /// </summary>
    public static class GantryMaterials
    {
        private const string PropShaderName = "Custom/Props/Prop/Default";

        public static Material Structure;
        public static Material Signal;
        public static int Layer;
        public static bool Ready;

        private static Texture2D _mainTex;
        private static Texture2D _xysTex;
        private static Texture2D _aciTex;
        private static Texture2D _guideAci;
        private static Shader _shader;

        /// <summary>Sign textures, material and picker previews of one style; built when first used.</summary>
        private sealed class StyleAssets
        {
            public SignAtlas Atlas;
            public Material Signal;
            public Texture2D Main;
            public Texture2D Aci;
            public readonly Dictionary<int, Texture2D> Previews = new Dictionary<int, Texture2D>();
        }

        private static readonly Dictionary<SignStyle, StyleAssets> Styles = new Dictionary<SignStyle, StyleAssets>();

        public static void Init()
        {
            if (Ready)
            {
                return;
            }

            try
            {
                Shader shader = null;
                Layer = 0;
                string source = "none";

                int count = PrefabCollection<PropInfo>.LoadedCount();
                for (uint i = 0; i < count; i++)
                {
                    PropInfo info = PrefabCollection<PropInfo>.GetLoaded(i);
                    if (info != null && info.m_material != null && info.m_material.shader != null &&
                        info.m_material.shader.name == PropShaderName)
                    {
                        shader = info.m_material.shader;
                        Layer = info.m_prefabDataLayer;
                        source = "prop '" + info.name + "'";
                        break;
                    }
                }

                if (shader == null)
                {
                    shader = Shader.Find(PropShaderName);
                    source = "Shader.Find";
                }

                if (shader == null)
                {
                    shader = Shader.Find("Diffuse");
                    source = "fallback Diffuse";
                }

                if (shader == null)
                {
                    Log.Error("No usable shader found; gantries will not render");
                    return;
                }

                _mainTex = SolidTexture("GantryMetal", TrussColor(Settings.Current.TrussBrightness));
                _xysTex = SolidTexture("GantryXYS", new Color(0.5f, 0.5f, 0.6f, 1f)); // flat normal, a little specular
                _aciTex = SolidTexture("GantryACI", new Color(0f, 0f, 0f, 1f));      // opaque, tintable, no glow

                Structure = new Material(shader) { name = "GantryStructure" };
                Structure.SetTexture("_MainTex", _mainTex);
                Structure.SetTexture("_XYSMap", _xysTex);
                Structure.SetTexture("_ACIMap", _aciTex);
                Structure.SetColor("_Color", Color.white);

                _shader = shader;
                Signal = BuildStyle(SignStyle.Europe).Signal;

                Ready = true;
                Log.Info("Materials ready: shader='" + shader.name + "' from " + source + ", layer=" + Layer);
            }
            catch (Exception e)
            {
                Log.Error("Material init failed", e);
            }
        }

        /// <summary>The sign material of a style (built on first use; Europe if that fails).</summary>
        public static Material SignalFor(SignStyle style)
        {
            StyleAssets a = Assets(style);
            return a != null ? a.Signal : Signal;
        }

        /// <summary>The atlas layout of a style (always available, even before materials are ready).</summary>
        public static SignAtlas AtlasFor(SignStyle style)
        {
            StyleAssets a = Assets(style);
            return a != null ? a.Atlas : SignAtlas.For(style);
        }

        /// <summary>Picker preview of a resolved sign in a style, or null.</summary>
        public static Texture2D Preview(SignStyle style, FaceSign sign)
        {
            StyleAssets a = Assets(style);
            Texture2D tex;
            return a != null && a.Previews.TryGetValue(a.Atlas.TileOf(sign), out tex) ? tex : null;
        }

        public static Texture2D Preview(SignStyle style, SignalSymbol symbol)
        {
            return Preview(style, new FaceSign(symbol, 0));
        }

        private static StyleAssets Assets(SignStyle style)
        {
            if (!Ready)
            {
                return null;
            }

            StyleAssets a;
            if (Styles.TryGetValue(style, out a))
            {
                if (a.Atlas.CustomRevision == CustomSigns.Revision)
                {
                    return a;
                }

                // The custom sign library changed: rebuild this style's textures and every gantry's signal mesh
                // (the atlas may have grown, which moves every tile's UVs).
                Release(a);
                Styles.Remove(style);
                GantryManager.MarkAllSignalsDirty();
            }

            try
            {
                return BuildStyle(style);
            }
            catch (Exception e)
            {
                Log.Error("Building sign style " + style + " failed; using Europe", e);
                Styles[style] = Styles[SignStyle.Europe];
                return Styles[SignStyle.Europe];
            }
        }

        private static StyleAssets BuildStyle(SignStyle style)
        {
            var a = new StyleAssets { Atlas = SignAtlas.For(style) };
            SignalTextures.Build(a.Atlas, out a.Main, out a.Aci, a.Previews);
            a.Signal = new Material(_shader) { name = "GantrySignal" + style };
            a.Signal.SetTexture("_MainTex", a.Main);
            a.Signal.SetTexture("_XYSMap", _xysTex);
            a.Signal.SetTexture("_ACIMap", a.Aci);
            a.Signal.SetColor("_Color", Color.white);
            Styles[style] = a;
            if (style == SignStyle.Europe)
            {
                Signal = a.Signal;
            }
            Log.Debug("Built sign style " + style);
            return a;
        }

        /// <summary>
        /// The illumination map of a sign with <paramref name="lamps"/> lamps along its bottom edge, in place of the map its
        /// material has: by night a pool of light above each lamp, brightest at the bottom and fading up the sign, as
        /// lamps on real gantries throw it; by day the same as an unlit sign. One map per number of lamps, shared.
        /// </summary>
        public static Texture2D LampMap(int lamps)
        {
            lamps = Mathf.Clamp(lamps, 1, MaxLamps);
            Texture2D map;
            if (!LampMaps.TryGetValue(lamps, out map) || map == null)
            {
                map = new Texture2D(LampMapWidth, LampMapHeight, TextureFormat.ARGB32, false, true) { name = "GantryGuideLamps" + lamps };
                map.wrapMode = TextureWrapMode.Clamp;
                map.filterMode = FilterMode.Bilinear;
                LampMaps[lamps] = map;
                PaintLamps(map, lamps, LampLevelNow);
            }

            return map;
        }

        private const int MaxLamps = 16, LampMapWidth = 128, LampMapHeight = 32;
        private static readonly Dictionary<int, Texture2D> LampMaps = new Dictionary<int, Texture2D>();
        private static float _lampLevel = -1f;   // 0 = lamps off (day), 1 = on (night); -1 until first set
        private static float LampLevelNow => _lampLevel < 0f ? 0f : _lampLevel;

        private const float LampPeak = 0.62f;    // brightest, just above a lamp
        private const float LampFloor = 0.22f;   // the top of the sign, between lamps

        /// <summary>How brightly the lamps light a point on the face, 0-1: u across the sign, v up it (0 = bottom edge).</summary>
        public static float LampLight(float u, float v, int lamps)
        {
            float pool = 0f;
            float spread = 0.55f / lamps;   // each lamp's pool reaches about halfway to the next
            for (int i = 0; i < lamps; i++)
            {
                float dx = (u - (i + 0.5f) / lamps) / spread;
                pool = Mathf.Max(pool, Mathf.Exp(-dx * dx));
            }

            float rise = Mathf.Pow(1f - Mathf.Clamp01(v), 1.4f);   // light falls off up the face
            return Mathf.Lerp(LampFloor, LampPeak, pool * (0.35f + 0.65f * rise)) ;
        }

        private static void PaintLamps(Texture2D map, int lamps, float level)
        {
            float day = Settings.Current.GuideGlow;
            var px = new Color[map.width * map.height];
            for (int y = 0; y < map.height; y++)
            {
                for (int x = 0; x < map.width; x++)
                {
                    float lit = LampLight((x + 0.5f) / map.width, (y + 0.5f) / map.height, lamps);
                    px[y * map.width + x] = GlowColour(Mathf.Lerp(day, Mathf.Max(day, lit), level));
                }
            }

            map.SetPixels(px);
            map.Apply(false, false);
        }

        private static void RepaintLamps()
        {
            foreach (KeyValuePair<int, Texture2D> kv in LampMaps)
            {
                if (kv.Value != null)
                {
                    PaintLamps(kv.Value, kv.Key, LampLevelNow);
                }
            }
        }

        /// <summary>
        /// Sign lamps switch on at dusk and off at dawn, like real ones on a light sensor: fully on from sunset to sunrise,
        /// fading over half an hour either side. With day and night turned off it's always day, so they stay off.
        /// </summary>
        public static float LampLevel(bool dayNight, float hour, float sunrise, float sunset)
        {
            if (!dayNight)
            {
                return 0f;
            }

            const float Fade = 0.5f;
            float afterDusk = Mathf.Clamp01((hour - (sunset - Fade)) / Fade);
            float beforeDawn = Mathf.Clamp01(((sunrise + Fade) - hour) / Fade);
            return Mathf.Max(afterDusk, beforeDawn);
        }

        /// <summary>Follows the game's clock; cheap to call often, only touches the texture when the level moves.</summary>
        public static void UpdateLamps()
        {
            SimulationManager sim = ColossalFramework.Singleton<SimulationManager>.instance;
            float level = LampLevel(sim.m_enableDayNight, sim.m_currentDayTimeHour, SimulationManager.SUNRISE_HOUR, SimulationManager.SUNSET_HOUR);
            if (_lampLevel >= 0f && Mathf.Abs(level - _lampLevel) < 0.02f && level != 0f && level != 1f)
            {
                return;
            }

            if (level == _lampLevel)
            {
                return;
            }

            _lampLevel = level;
            RepaintLamps();
        }

        /// <summary>
        /// A material showing a printed guide sign. A little self-light stands in for headlights on a reflective sign at
        /// night; too much and signs look as bright at night as by day (2.0 used 0.32). Set in the options.
        /// </summary>
        /// <param name="glow">An LED sign's own illumination map (its lit dots glow like a lane signal's), or null.</param>
        public static Material CreateGuideMaterial(Texture2D face, Texture2D glow = null)
        {
            if (_guideAci == null)
            {
                _guideAci = SolidTexture("GantryGuideACI", GlowColour(Settings.Current.GuideGlow));
            }

            var m = new Material(_shader) { name = "GantryGuideSign" };
            m.SetTexture("_MainTex", face);
            m.SetTexture("_XYSMap", _xysTex);
            m.SetTexture("_ACIMap", glow ?? _guideAci);
            m.SetColor("_Color", Color.white);
            return m;
        }

        private static void Release(StyleAssets a)
        {
            foreach (var kv in Styles)
            {
                if (kv.Value == a && kv.Key != a.Atlas.Style)
                {
                    return; // shared fallback entry; released with its owner
                }
            }

            UnityEngine.Object.Destroy(a.Main);
            UnityEngine.Object.Destroy(a.Aci);
            UnityEngine.Object.Destroy(a.Signal);
            foreach (Texture2D t in a.Previews.Values)
            {
                UnityEngine.Object.Destroy(t);
            }
        }

        /// <summary>Slightly cool grey, like galvanised steel.</summary>
        private static Color TrussColor(float brightness)
        {
            return new Color(brightness, brightness * 1.03f, brightness * 1.06f, 1f);
        }

        /// <summary>Recolours the truss texture in place (options panel). Main thread.</summary>
        public static void SetTrussBrightness(float brightness)
        {
            try
            {
                if (_mainTex == null)
                {
                    return;
                }

                Color c = TrussColor(brightness);
                var pixels = new Color[_mainTex.width * _mainTex.height];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = c;
                }

                _mainTex.SetPixels(pixels);
                _mainTex.Apply();
            }
            catch (Exception e)
            {
                Log.Error("SetTrussBrightness failed", e);
            }
        }

        public static void Release()
        {
            Ready = false;
            GuideCache.Release();
            DestroySafe(_guideAci);
            _guideAci = null;
            DestroySafe(_rust);
            _rust = null;
            foreach (Texture2D map in LampMaps.Values)
            {
                DestroySafe(map);
            }

            LampMaps.Clear();
            _lampLevel = -1f;
            DestroySafe(Structure);
            DestroySafe(_mainTex);
            DestroySafe(_xysTex);
            DestroySafe(_aciTex);
            var destroyed = new HashSet<StyleAssets>();
            foreach (StyleAssets a in Styles.Values)
            {
                if (!destroyed.Add(a))
                {
                    continue; // a failed style shares Europe's assets
                }

                DestroySafe(a.Signal);
                DestroySafe(a.Main);
                DestroySafe(a.Aci);
                foreach (Texture2D t in a.Previews.Values)
                {
                    DestroySafe(t);
                }
            }

            Styles.Clear();
            Signal = null;
            _shader = null;
            Structure = null;
            _mainTex = _xysTex = _aciTex = null;
        }

        private static Texture2D _rust;

        /// <summary>
        /// Weathered steel: a tiling rust texture, drawn in code. Deep brown-orange rust, darker scale and patches where
        /// it's worn through to grey steel, with streaks running down. Used in place of the plain steel texture for the
        /// "Weathered" paint.
        /// </summary>
        public static Texture2D Rust
        {
            get
            {
                if (_rust == null)
                {
                    _rust = MakeRust(256);
                }

                return _rust;
            }
        }

        private static Texture2D MakeRust(int size)
        {
            var px = new Color[size * size];
            var rust = new Color(0.43f, 0.22f, 0.11f);
            var deep = new Color(0.24f, 0.12f, 0.07f);
            var orange = new Color(0.62f, 0.33f, 0.14f);
            var steel = new Color(0.36f, 0.35f, 0.34f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float blotch = Fbm(u, v, 6, 6, 1);       // big patches of darker and lighter rust
                    float grain = Fbm(u, v, 48, 48, 7);      // fine pitting
                    float streak = Fbm(u, v, 28, 3, 13);     // runs, stretched one way
                    float worn = Fbm(u, v, 9, 9, 21);        // where steel shows through

                    Color c = Color.Lerp(deep, rust, Mathf.SmoothStep(0.25f, 0.7f, blotch));
                    c = Color.Lerp(c, orange, Mathf.Clamp01((streak - 0.58f) * 2.5f) * 0.6f);
                    c = Color.Lerp(c, steel, Mathf.Clamp01((worn - 0.68f) * 4f) * 0.75f);
                    float shade = 0.82f + 0.3f * grain;
                    px[y * size + x] = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.ARGB32, true, false) { name = "GantryRust" };
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Value noise, 0-1, over the unit square in cellsX x cellsY cells, wrapping at its edges so it tiles.</summary>
        private static float Fbm(float u, float v, int cellsX, int cellsY, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < 4; o++)
            {
                int px = cellsX << o, py = cellsY << o;
                sum += amp * ValueNoise(u * px, v * py, px, py, seed + o * 31);
                norm += amp;
                amp *= 0.5f;
            }

            return sum / norm;
        }

        private static float ValueNoise(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = Wrap(x0, px), xb = Wrap(x0 + 1, px), ya = Wrap(y0, py), yb = Wrap(y0 + 1, py);
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static int Wrap(int i, int period)
        {
            int m = i % period;
            return m < 0 ? m + period : m;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / (float)0xffffff;
            }
        }

        /// <summary>Changes the night glow of every unlit guide sign at once: they all share one illumination map.</summary>
        public static void SetGuideGlow(float glow)
        {

            Fill(_guideAci, glow);
            RepaintLamps(); // lamps off by day match the unlit signs
        }

        private static void Fill(Texture2D tex, float glow)
        {
            if (tex == null)
            {
                return;
            }

            var pixels = new Color[tex.width * tex.height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = GlowColour(glow);
            }

            tex.SetPixels(pixels);
            tex.Apply();
        }

        private static Color GlowColour(float glow)
        {
            return new Color(0f, 0f, Mathf.Clamp01(glow), 1f);
        }

        private static Texture2D SolidTexture(string name, Color color)
        {
            var tex = new Texture2D(4, 4, TextureFormat.ARGB32, false, true) { name = name };
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static void DestroySafe(UnityEngine.Object o)
        {
            try
            {
                if (o != null)
                {
                    UnityEngine.Object.Destroy(o);
                }
            }
            catch
            {
            }
        }
    }
}
