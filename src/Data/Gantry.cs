using System.Collections.Generic;
using GantryTool.Detect;
using GantryTool.Guide;
using UnityEngine;

namespace GantryTool.Data
{
    /// <summary>
    /// One placed gantry. Start/End are the clicked ground points (y = terrain height at placement).
    /// Everything else (mesh, lanes, signals) is derived and rebuilt when <see cref="MeshDirty"/> is set.
    /// </summary>
    public sealed class Gantry
    {
        public int Id;
        public Vector3 Start;
        public Vector3 End;
        public float PostHeight;
        public float BeamDepth;

        // Per-gantry overrides (saved in the extension block). NaN / 0 = follow the global option, which is how
        // every gantry from 1.0 loads, so their look doesn't change.
        public float ClearanceOverride = float.NaN;   // 1.1 dev builds only; now only used to convert old gantries

        /// <summary>
        /// Beam underside above the highest road crossed (or above the posts with no road). NaN = a gantry from 1.0
        /// that hasn't been converted yet; the renderer converts it on first build so its beam doesn't move.
        /// </summary>
        public float HeightAboveRoad = float.NaN;
        public float SignalSizeOverride = float.NaN;
        public byte Type;                        // GantryShape: where the posts stand
        public byte Look;                        // GantryShape: what the structure is built from
        public byte Paint;                       // GantryShape: what colour the steel is
        public bool Catwalk;                     // a walkway along the beam
        public bool SignLights;                  // lamps on its guide signs, which show up better at night
        public bool Flashers;                    // UK-style lamps at a signal's corners, flashing while it shows a restriction
        public bool LiveSpeed;                   // speed limits on its signals drop in heavy traffic
        public bool RealLimits;                  // and cars obey them (SpeedZones; needs TM:PE)
        public float Reach = Detect.SpeedZones.UsualReach; // for how far (m)
        public readonly List<FaceMessages> Messages = new List<FaceMessages>();
        public readonly Dictionary<int, int> LiveSteps = new Dictionary<int, int>(); // not saved: how heavy traffic is, by road and direction (TrafficMeter.Key)
        public readonly int[] LiveSlow = new int[2];  // not saved: how far under the limit (0-100) the slowest traffic facing its -side [0] and +side [1] is going
        public readonly Dictionary<int, float> LiveSlowAvg = new Dictionary<int, float>(); // not saved: smoothed, by road and direction
        public readonly Dictionary<int, SpeedControl> Controls = new Dictionary<int, SpeedControl>(); // not saved: real limits, by road and direction
        public readonly Dictionary<int, int> ZoneSteps = new Dictionary<int, int>(); // not saved: what the log last said of them
        public int LiveStamp;                    // not saved: what its live signs last showed
        public float PostAlong = float.NaN;      // a median T's post, from the start; NaN = found from the lanes
        public byte Style;

        public float Clearance => float.IsNaN(ClearanceOverride) ? Settings.Current.RoadClearance : ClearanceOverride;
        public float SignalSize => float.IsNaN(SignalSizeOverride) ? Settings.Current.SignalSize : SignalSizeOverride;

        // Derived render state; only touched on the main thread.
        public Mesh Mesh;
        public Mesh SignalMesh;
        public Mesh BlinkMesh;
        public Mesh FlashMesh;                   // lit flasher lenses: submesh 0 = top pairs, 1 = bottom pairs
        public readonly List<RampBeacon> RampBeacons = new List<RampBeacon>(); // lit lenses of linked ramp signs
        public Vector3 Origin;
        public Bounds Bounds;
        public bool MeshDirty = true;

        // Derived from the last lane scan (main thread).
        public readonly List<GantryLane> Lanes = new List<GantryLane>();
        public float RoadTopY = float.NaN;
        public float BeamBottomY;

        /// <summary>Manual per-lane symbol choices. Guarded by GantryManager.Lock (saved on the sim thread).</summary>
        public readonly List<SignalOverride> Overrides = new List<SignalOverride>();

        /// <summary>Heads the player added (<see cref="ExtraHead"/>). Guarded by GantryManager.Lock.</summary>
        public readonly List<ExtraHead> ExtraHeads = new List<ExtraHead>();

        /// <summary>Guide signs on this gantry (<see cref="GuideHead"/>). Guarded by GantryManager.Lock.</summary>
        public readonly List<GuideHead> GuideSigns = new List<GuideHead>();

        /// <summary>Automatic lane signals on. Off makes a pure sign gantry: only added signs and guide signs show.</summary>
        public bool LaneHeads = true;

        /// <summary>Signals show nothing to traffic going the other way, instead of its red X.</summary>
        public bool BlankBacks;

        // Guide sign meshes: one per face (its material shows that sign) and one for all the plain backs.
        public readonly List<GuideDraw> GuideDraws = new List<GuideDraw>();
        public readonly Dictionary<byte, GuidePlacement> GuidePlacements = new Dictionary<byte, GuidePlacement>(); // fitted signs, by id
        public Mesh GuideBackMesh;
        public Mesh GuideCasterMesh;

        /// <summary>Only the signal faces changed (override edit); the truss and lanes are still valid.</summary>
        public bool SignalsDirty;

        /// <summary>Just the truss: nothing has been put on it yet.</summary>
        public bool IsBare => !LaneHeads && GuideSigns.Count == 0 && ExtraHeads.Count == 0;

        public float Span
        {
            get
            {
                Vector3 d = End - Start;
                d.y = 0f;
                return d.magnitude;
            }
        }

        public override string ToString()
        {
            return "#" + Id + " span=" + Span.ToString("F1") + "m start=" + Start + " end=" + End;
        }
    }

    /// <summary>The two lit beacon lenses of one ramp metering face (submeshes 0 and 1) and the meter they follow.</summary>
    public sealed class GuideDraw
    {
        public Mesh Mesh;
        public Material Material;
        public int Lamps;    // lamps along its bottom edge (0 = none): lights the face in pools at night
        public bool Led;     // an LED sign, lit by its own glow map; lamps don't change it
    }

    public sealed class RampBeacon
    {
        public ushort Node;
        public Mesh Mesh;
    }
}
