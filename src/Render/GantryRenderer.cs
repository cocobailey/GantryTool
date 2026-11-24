using System;
using System.Collections.Generic;
using GantryTool.Data;
using GantryTool.Detect;
using UnityEngine;
using UnityEngine.Rendering;

namespace GantryTool.Render
{
    /// <summary>
    /// Draws all gantries. A plain object (not a MonoBehaviour): RenderManager's renderables list is
    /// static and never cleared (RenderManager.cs:273,475), so this is registered exactly once per game
    /// session and simply does nothing while no level is loaded.
    /// </summary>
    public sealed class GantryRenderer : IRenderableManager
    {
        private const float MaxRenderDistance = 3000f;
        private const float NearDistance = 1200f;    // past this, sign shadows and blinking lights don't show anyway
        private const int MaxRebuildsPerFrame = 8;
        private const float BlinkPeriod = 1.0f;

        private static GantryRenderer _instance;

        public static bool Active;

        /// <summary>Gantry under the cursor while the tool is in delete mode (0 = none); drawn red.</summary>
        public static volatile int HoveredId;

        private static readonly Color HoverTint = new Color(0.75f, 0.92f, 1f, 1f);
        private static readonly Color SelectedTint = new Color(0.45f, 0.8f, 1f, 1f);
        private static readonly Color TubeTint = new Color(0.6f, 0.62f, 0.64f, 1f); // round pipes catch more light than a truss

        /// <summary>Until this time (realtime seconds) the selected gantry shows its own colours, so a new paint can be seen.</summary>
        public static float PreviewUntil;

        /// <summary>Gantry selected in the tool (0 = none); drawn tinted blue.</summary>
        public static volatile int SelectedId;

        /// <summary>Gantry being dragged (0 = none): its rebuilds log at debug level only.</summary>
        public static volatile int QuietId;

        private readonly List<Gantry> _scratch = new List<Gantry>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly int _idColor = Shader.PropertyToID("_Color");
        private readonly int _idObjectIndex = Shader.PropertyToID("_ObjectIndex");
        private readonly int _idAciMap = Shader.PropertyToID("_ACIMap");
        private readonly int _idMainTex = Shader.PropertyToID("_MainTex");
        private DrawCallData _drawCallData;
        private bool _errorLogged;

        public static void EnsureRegistered()
        {
            if (_instance != null)
            {
                return;
            }

            _instance = new GantryRenderer();
            RenderManager.RegisterRenderableManager(_instance);
            Log.Info("Renderer registered");
        }

        public string GetName() => "GantryTool";

        public DrawCallData GetDrawCallData() => _drawCallData;

        public void BeginRendering(RenderManager.CameraInfo cameraInfo)
        {
            _drawCallData.m_defaultCalls = 0;
        }

        public void EndRendering(RenderManager.CameraInfo cameraInfo)
        {
            if (!Active || !GantryMaterials.Ready)
            {
                return;
            }

            GuideCache.Tick(Time.realtimeSinceStartup);

            try
            {
                GantryManager.GetAll(_scratch);
                // Merge arrows: 0.5 s on / 0.5 s off on real time, so they keep blinking while paused.
                bool blinkOn = (Time.realtimeSinceStartup % BlinkPeriod) < BlinkPeriod * 0.5f;
                int rebuilds = 0;
                for (int i = 0; i < _scratch.Count; i++)
                {
                    Gantry g = _scratch[i];
                    if (g.MeshDirty && rebuilds < MaxRebuildsPerFrame)
                    {
                        Rebuild(g);
                        rebuilds++;
                    }
                    else if (g.SignalsDirty && !g.MeshDirty && g.Mesh != null)
                    {
                        RebuildSignals(g);
                    }

                    if (g.Mesh == null)
                    {
                        continue;
                    }

                    if (!cameraInfo.Intersect(g.Bounds) ||
                        !cameraInfo.CheckRenderDistance(g.Bounds.center, MaxRenderDistance))
                    {
                        continue;
                    }

                    DrawStructure(g.Mesh, g.Origin, g.Id == SelectedId && Time.realtimeSinceStartup >= PreviewUntil ? SelectedTint : g.Id == HoveredId ? HoverTint : SteelTint(g), SteelTexture(g));
                    SignStyle style = SignStyles.Resolve(g.Style);
                    DrawSignals(g.SignalMesh, g.Origin, style);
                    DrawGuideSteel(g.GuideBackMesh, g.Origin, ShadowCastingMode.Off, SteelTint(g), SteelTexture(g));
                    bool near = cameraInfo.CheckRenderDistance(g.Bounds.center, NearDistance);
                    if (near)
                    {
                        DrawGuideSteel(g.GuideCasterMesh, g.Origin, ShadowCastingMode.ShadowsOnly, Color.white);
                    }

                    foreach (GuideDraw d in g.GuideDraws)
                    {
                        DrawGuide(d, g.Origin);
                    }

                    if (blinkOn && near)
                    {
                        DrawSignals(g.BlinkMesh, g.Origin, style);
                    }

                    // UK-style flashers: top and bottom pairs take turns.
                    if (g.FlashMesh != null && near)
                    {
                        DrawSignals(g.FlashMesh, g.Origin, style, blinkOn ? 0 : 1);
                    }

                    // Ramp metering signs: the two beacons take turns while their meter is metering.
                    for (int k = 0; k < g.RampBeacons.Count; k++)
                    {
                        if (Integration.RampMeters.IsMetering(g.RampBeacons[k].Node))
                        {
                            DrawSignals(g.RampBeacons[k].Mesh, g.Origin, style, blinkOn ? 0 : 1);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                // Never throw from the render loop; log the first failure only to avoid spamming every frame.
                if (!_errorLogged)
                {
                    _errorLogged = true;
                    Log.Error("EndRendering failed", e);
                }
            }
        }

        /// <summary>Draws one structure mesh. Also used by the tool for its preview.</summary>
        public static void DrawStructure(Mesh mesh, Vector3 origin, Color tint, Texture2D texture = null)
        {
            if (_instance == null || !GantryMaterials.Ready || mesh == null)
            {
                return;
            }

            MaterialPropertyBlock block = _instance._block;
            block.Clear();
            block.SetColor(_instance._idColor, tint);
            block.SetVector(_instance._idObjectIndex, RenderManager.DefaultColorLocation);
            if (texture != null)
            {
                block.SetTexture(_instance._idMainTex, texture);
            }

            Graphics.DrawMesh(mesh, Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one),
                GantryMaterials.Structure, GantryMaterials.Layer, null, 0, block);
            _instance._drawCallData.m_defaultCalls++;
        }

        /// <summary>Draws a signal mesh with illumination forced on (objectIndex.z = 1, PropInstance.cs:337-360).</summary>
        public static void DrawSignals(Mesh mesh, Vector3 origin, SignStyle style, int submesh = 0)
        {
            Material material = GantryMaterials.Ready ? GantryMaterials.SignalFor(style) : null;
            if (_instance == null || material == null || mesh == null ||
                mesh.vertexCount == 0)
            {
                return;
            }

            MaterialPropertyBlock block = _instance._block;
            block.Clear();
            block.SetColor(_instance._idColor, Color.white);
            Vector4 index = RenderManager.DefaultColorLocation;
            index.z = 1f;
            block.SetVector(_instance._idObjectIndex, index);
            Graphics.DrawMesh(mesh, Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one),
                material, GantryMaterials.Layer, null, submesh, block);
            _instance._drawCallData.m_defaultCalls++;
        }

        /// <summary>A catwalk runs along the side with more signs to look after; 0 for none.</summary>
        private static sbyte CatwalkSide(Gantry g)
        {
            if (!g.Catwalk)
            {
                return 0;
            }

            int balance = 0;
            lock (GantryManager.Lock)
            {
                foreach (GuideHead h in g.GuideSigns)
                {
                    balance += h.Side;
                }
            }

            return balance < 0 ? (sbyte)-1 : (sbyte)1;
        }

        private static Mesh DestroyMesh(Mesh mesh)
        {
            if (mesh != null)
            {
                UnityEngine.Object.Destroy(mesh);
            }

            return null;
        }

        private static Color SteelTint(Gantry g)
        {
            Color steel = g.Look == GantryShape.BoxTruss || g.Look == GantryShape.FlatTruss || g.Look == GantryShape.TriChord ? Color.white : TubeTint;
            // Weathered steel's colour is in its rust texture.
            return steel * (g.Paint == GantryShape.Weathered ? Color.white : GantryShape.PaintTint(g.Paint));
        }

        private static Texture2D SteelTexture(Gantry g)
        {
            return g.Paint == GantryShape.Weathered ? GantryMaterials.Rust : null;
        }

        /// <summary>Draws a guide sign's back, or the sheet that casts its shadow (see <see cref="GuideMeshBuilder"/>).</summary>
        private static void DrawGuideSteel(Mesh mesh, Vector3 origin, ShadowCastingMode shadows, Color tint, Texture2D texture = null)
        {
            if (_instance == null || !GantryMaterials.Ready || mesh == null)
            {
                return;
            }

            MaterialPropertyBlock block = _instance._block;
            block.Clear();
            block.SetColor(_instance._idColor, tint);
            block.SetVector(_instance._idObjectIndex, RenderManager.DefaultColorLocation);
            if (texture != null)
            {
                block.SetTexture(_instance._idMainTex, texture);
            }
            Graphics.DrawMesh(mesh, Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one),
                GantryMaterials.Structure, GantryMaterials.Layer, null, 0, block, shadows);
            _instance._drawCallData.m_defaultCalls++;
        }

        /// <summary>Draws a guide sign face, lit like the signal faces so it reads at night.</summary>
        private static void DrawGuide(GuideDraw d, Vector3 origin)
        {
            if (_instance == null || d.Material == null || d.Mesh == null)
            {
                return;
            }

            MaterialPropertyBlock block = _instance._block;
            block.Clear();
            block.SetColor(_instance._idColor, Color.white);
            Vector4 index = RenderManager.DefaultColorLocation;
            index.z = 1f;
            block.SetVector(_instance._idObjectIndex, index);
            if (d.Lamps > 0 && !d.Led)
            {
                block.SetTexture(_instance._idAciMap, GantryMaterials.LampMap(d.Lamps));
            }

            Graphics.DrawMesh(d.Mesh, Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one), d.Material, GantryMaterials.Layer, null, 0, block, ShadowCastingMode.Off);
            _instance._drawCallData.m_defaultCalls++;
        }

        private static void Rebuild(Gantry g)
        {
            try
            {
                LaneScanner.Result scan = LaneScanner.Scan(g.Start, g.End, verbose: Settings.Current.DebugLogging);
                if (g.Mesh != null)
                {
                    // Option sliders rebuild everything on each tick, so only real lane changes go to the normal log.
                    string msg = "Gantry #" + g.Id + " recomputed: " + g.Lanes.Count + " -> " + scan.Lanes.Count + " lanes";
                    if (g.Lanes.Count != scan.Lanes.Count && g.Id != QuietId)
                    {
                        Log.Info(msg);
                    }
                    else
                    {
                        Log.Debug(msg);
                    }
                }

                g.Lanes.Clear();
                g.Lanes.AddRange(scan.Lanes);
                g.RoadTopY = scan.RoadTopY;
                float groundMax = Mathf.Max(g.Start.y, g.End.y);
                lock (GantryManager.Lock)
                {
                    if (float.IsNaN(g.HeightAboveRoad))
                    {
                        // A gantry from 1.0: keep its beam exactly where 1.0 put it.
                        g.HeightAboveRoad = GantryHeight.Convert(groundMax, g.PostHeight, scan.RoadTopY, g.Clearance);
                        Log.Debug("Gantry #" + g.Id + " converted to height above road " + g.HeightAboveRoad.ToString("F2") + " m");
                    }

                    g.BeamBottomY = GantryHeight.BeamBottom(groundMax, scan.RoadTopY, g.HeightAboveRoad);
                    if (g.Type == GantryShape.OnBridge)
                    {
                        // Hung from a bridge: the bar goes just under the deck it runs along, when there is one.
                        float deck = DeckFinder.DeckY(g.Start, g.End, Mathf.Min(g.Start.y, g.End.y));
                        if (!float.IsNaN(deck))
                        {
                            g.BeamBottomY = deck - DeckFinder.BarBelowDeck - g.BeamDepth * 0.5f;
                        }
                    }

                    // Kept in step so the 1.0-format save block draws the same beam if opened in 1.0.
                    g.PostHeight = GantryHeight.EquivalentPostHeight(groundMax, g.BeamBottomY);
                }
                if (Settings.Current.DebugLogging)
                {
                    Log.Debug(LaneScanner.Describe(g.Id, scan, g.BeamBottomY, SideOf(g)));
                }

                g.Mesh = GantryMeshBuilder.Build(g.Start, g.End, g.BeamBottomY, g.BeamDepth, g.Mesh, out g.Origin, g.Type,
                    GantryShape.PostPosition(g.PostAlong, g.Lanes, g.Span), g.Look, CatwalkSide(g));
                Bounds b = g.Mesh.bounds;
                b.center += g.Origin;
                g.Bounds = b;
                RebuildSignals(g); // may grow the bounds for boxes that rise above the truss
                g.MeshDirty = false;
                if (Settings.Current.DebugLogging)
                {
                    Log.Debug("Mesh built for gantry #" + g.Id + ": " + g.Mesh.vertexCount + " verts, " +
                             (g.Mesh.triangles.Length / 3) + " tris");
                }
            }
            catch (Exception e)
            {
                g.MeshDirty = false; // don't retry a broken build every frame
                Log.Error("Mesh build failed for gantry #" + g.Id, e);
            }
        }

        private static void RebuildSignals(Gantry g)
        {
            try
            {
                SignAtlas atlas = GantryMaterials.AtlasFor(SignStyles.Resolve(g.Style));
                lock (GantryManager.Lock)
                {
                    // The lanes may have changed. New pictures are drawn in the background: the old stay up until then.
                    g.GuidePlacements.Clear();
                    if (!GuideMeshBuilder.Ready(g))
                    {
                        g.SignalsDirty = true;
                        return;
                    }

                    g.SignalsDirty = false;
                    GantryManager.RefreshExtraLinks(g);
                    g.SignalMesh = SignalMeshBuilder.Build(g.Start, g.End, g.Origin, g.BeamBottomY, g.BeamDepth,
                        g.Lanes, g.Overrides, g.ExtraHeads, g.SignalSize, g.SignalMesh, atlas, false, g.LaneHeads, g.BlankBacks, g.Look, LiveSigns.FilterFor(g), g.Flashers);
                    GuideMeshBuilder.Build(g);
                    if (g.Mesh != null)
                    {
                        Bounds b = g.Mesh.bounds;
                        if (g.SignalMesh != null && g.SignalMesh.vertexCount > 0)
                        {
                            b.Encapsulate(g.SignalMesh.bounds);
                        }

                        foreach (GuideDraw d in g.GuideDraws)
                        {
                            b.Encapsulate(d.Mesh.bounds);
                        }

                        b.center += g.Origin;
                        g.Bounds = b;
                    }

                    g.BlinkMesh = SignalMeshBuilder.Build(g.Start, g.End, g.Origin, g.BeamBottomY, g.BeamDepth,
                        g.Lanes, g.Overrides, g.ExtraHeads, g.SignalSize, g.BlinkMesh, atlas, true, g.LaneHeads, g.BlankBacks, g.Look, LiveSigns.FilterFor(g));
                    SignalMeshBuilder.BuildRampBeacons(g.Start, g.End, g.Origin, g.BeamBottomY, g.BeamDepth,
                        g.Lanes, g.Overrides, g.ExtraHeads, g.SignalSize, atlas, g.RampBeacons, g.LaneHeads);
                    g.FlashMesh = g.Flashers
                        ? SignalMeshBuilder.BuildFlashers(g.Start, g.End, g.Origin, g.BeamBottomY, g.BeamDepth, g.Lanes, g.Overrides, g.ExtraHeads,
                            g.SignalSize, atlas, g.FlashMesh, g.LaneHeads, g.BlankBacks, g.Look, LiveSigns.FilterFor(g))
                        : DestroyMesh(g.FlashMesh);
                }

                if (Settings.Current.DebugLogging)
                {
                    Log.Debug("Gantry #" + g.Id + " signals: " + SignalSummary(g));
                }
            }
            catch (Exception e)
            {
                g.SignalsDirty = false;
                Log.Error("Signal build failed for gantry #" + g.Id, e);
            }
        }

        /// <summary>e.g. "-side face [G,G,R,R], +side face [R,R,G,G]" in lane order from the start post.</summary>
        private static string SignalSummary(Gantry g)
        {
            if (g.Lanes.Count == 0)
            {
                return "none (bare gantry)";
            }

            var minus = new System.Text.StringBuilder();
            var plus = new System.Text.StringBuilder();
            for (int i = 0; i < g.Lanes.Count; i++)
            {
                SignalSymbol m, p;
                SignalRules.Resolve(g.Lanes, i, g.Overrides, out m, out p);
                if (i > 0)
                {
                    minus.Append(',');
                    plus.Append(',');
                }

                minus.Append(SignalRules.ShortName(m));
                plus.Append(SignalRules.ShortName(p));
            }

            return "-side face [" + minus + "], +side face [" + plus + "]";
        }

        private static Vector2 SideOf(Gantry g)
        {
            Vector2 d = new Vector2(g.End.x - g.Start.x, g.End.z - g.Start.z);
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
            return new Vector2(-d.y, d.x);
        }

        public void BeginOverlay(RenderManager.CameraInfo cameraInfo)
        {
        }

        public void EndOverlay(RenderManager.CameraInfo cameraInfo)
        {
        }

        public void UndergroundOverlay(RenderManager.CameraInfo cameraInfo)
        {
        }

        public void CheckReferences()
        {
        }

        public void InitRenderData()
        {
        }

        public bool CalculateGroupData(int groupX, int groupZ, int layer, ref int vertexCount, ref int triangleCount,
            ref int objectCount, ref RenderGroup.VertexArrays vertexArrays)
        {
            return false;
        }

        public void PopulateGroupData(int groupX, int groupZ, int layer, ref int vertexIndex, ref int triangleIndex,
            Vector3 groupPosition, RenderGroup.MeshData data, ref Vector3 min, ref Vector3 max,
            ref float maxRenderDistance, ref float maxInstanceDistance, ref bool requireSurfaceMaps)
        {
        }
    }
}
