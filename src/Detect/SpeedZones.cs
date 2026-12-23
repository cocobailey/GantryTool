using System;
using System.Collections.Generic;
using System.IO;
using ColossalFramework;
using GantryTool.Data;
using GantryTool.Integration;
using UnityEngine;

namespace GantryTool.Detect
{
    /// <summary>
    /// Real speed limits: the road after a gantry, in the direction its signs are read, takes the lowered limit in heavy
    /// traffic, up to the next gantry with speed signs or as far as the player sets. Needs TM:PE.
    ///
    /// Only TM:PE's working copy of the limits is changed (the one cars drive by), never the limits it saves. So the
    /// player's own limits aren't touched, and nothing can be left behind in a save. TM:PE puts its own back when a road
    /// is rebuilt, and this lowers it again at the next look.
    ///
    /// Format of which gantries do this, key "GantryTool.Limits": byte version, int count, per gantry: int id, vectors
    /// start and end, and from version 2: bool on, float reach (m). Apart from the other live settings, which older versions couldn't read with more in them.
    /// </summary>
    public static class SpeedZones
    {
        public const string Key = "GantryTool.Limits";
        private const byte Version = 2;
        public const float UsualReach = 1000f, ShortestReach = 200f, LongestReach = 3000f;
        private const string Full = "";
        private const float TooShort = 100f; // less than this would only be a slow patch, which makes a queue
        private const float Watched = 300f;  // how far ahead traffic is measured
        private const int LowestPercent = 60; // of the road's own limit: any slower costs more than it saves
        private const int MostSegments = 128;
        private const float Unlimited = 140f; // TM:PE's fastest limit; "no limit" is lowered from here

        private static readonly Dictionary<uint, float> Wanted = new Dictionary<uint, float>();
        private static readonly Dictionary<uint, float> Lowered = new Dictionary<uint, float>(); // and their own limits (km/h) then
        private static readonly Dictionary<uint, List<Gantry>> Owners = new Dictionary<uint, List<Gantry>>();
        private static readonly List<uint> Stale = new List<uint>();
        private static readonly List<uint> Zone = new List<uint>();
        private static readonly List<GantryLane> Watch = new List<GantryLane>();
        private static readonly HashSet<int> Directions = new HashSet<int>();
        private static readonly List<Gantry> Everyone = new List<Gantry>();
        private static string _ended;
        private static readonly HashSet<ushort> Seen = new HashSet<ushort>();

        public static bool On(Gantry g)
        {
            return g.LiveSpeed && g.RealLimits && Tmpe.CanLower;
        }

        /// <summary>True if this lane's limit is lowered now, so TM:PE's working copy isn't the road's own.</summary>
        public static bool IsLowered(uint laneId)
        {
            return Lowered.ContainsKey(laneId);
        }

        /// <summary>The number on the signs read by traffic in a direction, before lowering; the slowest if they differ. 0 = none.</summary>
        public static int Signed(Gantry g, int key)
        {
            int slowest = 0;
            HeadRef.All(g.Lanes, g.ExtraHeads, Heads, g.LaneHeads);
            foreach (int head in Heads)
            {
                int lane = head;
                if (HeadRef.IsExtra(head))
                {
                    int i = HeadRef.IndexOf(g.ExtraHeads, HeadRef.ExtraId(head));
                    lane = i >= 0 ? SignalRules.LinkedLane(g.Lanes, g.ExtraHeads[i]) : -1;
                }

                if (lane < 0 || lane >= g.Lanes.Count || TrafficMeter.Key(g.Lanes[lane].Segment, g.Lanes[lane].TravelSign) != key)
                {
                    continue;
                }

                FaceSign minus, plus;
                SignalRules.ResolveHead(g.Lanes, g.Overrides, g.ExtraHeads, head, out minus, out plus, (SignStyle)g.Style);
                FaceSign read = TrafficMeter.TravelSign(key) >= 0 ? minus : plus;
                if (read.Symbol == SignalSymbol.SpeedLimit && read.Value > 0 && (slowest == 0 || read.Value < slowest))
                {
                    slowest = read.Value;
                }
            }

            return slowest;
        }

        private static readonly List<int> Heads = new List<int>();

        /// <summary>The most steps to lower a limit: to no less than most of it, nor under what the cars are doing already.</summary>
        public static int StepsFor(int kmh, float carsKmh = 0f)
        {
            int n = 0;
            while (n < SpeedControl.MaxStep)
            {
                int next = LiveSigns.Lowered(kmh, n + 1);
                if (next >= LiveSigns.Lowered(kmh, n) || next * 100 < kmh * LowestPercent || next < carsKmh)
                {
                    break;
                }

                n++;
            }

            return n;
        }

        /// <summary>The same for one direction, from its signs, else the road's own limit.</summary>
        public static int StepsFor(Gantry g, int key, int slowOwn)
        {
            float own = 0f;
            foreach (GantryLane lane in g.Lanes)
            {
                if (TrafficMeter.Key(lane.Segment, lane.TravelSign) == key)
                {
                    own = Mathf.Max(own, Mathf.Min(lane.SpeedKmh, Unlimited));
                }
            }

            int signed = Signed(g, key);
            return StepsFor(signed > 0 ? signed : Mathf.RoundToInt(own), own * (1f - slowOwn / 100f));
        }

        /// <summary>Finds where the stretches end, before traffic is measured along them. Main thread, under GantryManager.Lock.</summary>
        public static void Prepare(List<Gantry> gantries)
        {
            Owners.Clear();
            bool any = false;
            foreach (Gantry g in gantries)
            {
                any |= LiveSigns.WatchesTraffic(g);
            }

            if (!any)
            {
                return;
            }

            foreach (Gantry g in gantries)
            {
                Directions.Clear();
                foreach (GantryLane lane in g.Lanes)
                {
                    int key = TrafficMeter.Key(lane.Segment, lane.TravelSign);
                    if (Directions.Contains(key) || Signed(g, key) > 0)
                    {
                        Directions.Add(key);
                        List<Gantry> over;
                        if (!Owners.TryGetValue(lane.LaneId, out over))
                        {
                            Owners[lane.LaneId] = over = new List<Gantry>(1);
                        }

                        if (!over.Contains(g))
                        {
                            over.Add(g);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// The lanes ahead to measure traffic in, for one direction. The piece of road under a gantry can be
        /// very short, and then only a queue ever has enough cars on it to measure.
        /// </summary>
        public static List<GantryLane> Ahead(Gantry g, int key)
        {
            Watch.Clear();
            Walk(g, key, Watched);
            NetManager net = Singleton<NetManager>.instance;
            foreach (uint lane in Zone)
            {
                ushort seg = net.m_lanes.m_buffer[lane].m_segment;
                NetInfo info = net.m_segments.m_buffer[seg].Info;
                uint id = net.m_segments.m_buffer[seg].m_lanes;
                for (int i = 0; i < info.m_lanes.Length && id != 0; i++)
                {
                    if (id == lane)
                    {
                        Watch.Add(new GantryLane { LaneId = lane, Segment = seg, SpeedKmh = LaneScanner.LaneSpeedKmh(lane, info.m_lanes[i]) });
                        break;
                    }

                    id = net.m_lanes.m_buffer[id].m_nextLane;
                }
            }

            return Watch;
        }

        /// <summary>The limit for a lane: what the lowered signs say, or its own lowered as much; never above its own.</summary>
        public static float LimitFor(float ownKmh, int signedKmh, int step, bool mph)
        {
            if (step <= 0)
            {
                return ownKmh;
            }

            int from = signedKmh > 0 ? signedKmh : Mathf.RoundToInt(Mathf.Min(ownKmh, Unlimited));
            int lowered = LiveSigns.Lowered(from, step);
            if (signedKmh > 0)
            {
                lowered = SpeedUnits.ToKmh(SpeedUnits.Display(lowered, mph), mph); // exactly the number shown
            }

            return Mathf.Min(ownKmh, lowered);
        }

        /// <summary>Lowers and puts back limits to match the gantries as they are now. Main thread, under GantryManager.Lock.</summary>
        public static void Apply(List<Gantry> gantries)
        {
            Wanted.Clear();
            bool any = false;
            foreach (Gantry g in gantries)
            {
                any |= On(g) && g.Controls.Count > 0;
                if (g.Controls.Count > 0 && !On(g))
                {
                    g.Controls.Clear(); // turned off: starts afresh if it's turned on again
                    g.ZoneSteps.Clear();
                }
            }

            if (!any && Lowered.Count == 0)
            {
                return;
            }

            if (any)
            {
                foreach (Gantry g in gantries)
                {
                    if (On(g))
                    {
                        AddZones(g);
                    }
                }
            }

            Stale.Clear();
            foreach (uint lane in Lowered.Keys)
            {
                if (!Wanted.ContainsKey(lane))
                {
                    Stale.Add(lane);
                }
            }

            foreach (uint lane in Stale)
            {
                Tmpe.PutBack(lane, Lowered[lane]);
                Lowered.Remove(lane);
            }

            foreach (KeyValuePair<uint, float> kv in Wanted)
            {
                float own = Tmpe.OwnKmh(kv.Key);
                if (own > 0f && Tmpe.Lower(kv.Key, kv.Value))
                {
                    Lowered[kv.Key] = own;
                }
            }
        }

        /// <summary>
        /// The road a gantry's limits cover, for the panel and the highlight: adds its lanes to <paramref name="lanes"/> and
        /// returns it in words, a line for each direction. Main thread.
        /// </summary>
        public static string Describe(Gantry g, List<uint> lanes)
        {
            lanes.Clear();
            string text = "";
            Everyone.Clear();
            GantryManager.GetAll(Everyone);
            lock (GantryManager.Lock)
            {
                Prepare(Everyone); // as they are now, with any gantry just added, changed or deleted
                Directions.Clear();
                foreach (GantryLane lane in g.Lanes)
                {
                    int key = TrafficMeter.Key(lane.Segment, lane.TravelSign);
                    if (lane.TravelSign == 0 || !Directions.Add(key))
                    {
                        continue;
                    }

                    float length = Walk(g, key, g.Reach);
                    bool enough = length >= TooShort;
                    if (enough)
                    {
                        lanes.AddRange(Zone);
                    }

                    string way = LaneScanner.Compass(RoadFinder.Heading(g, (sbyte)-lane.TravelSign));
                    text += (text.Length > 0 ? "\n" : "") + way + "-bound: " + (enough ? "" : "too short, ") + (Mathf.Round(length / 10f) * 10f).ToString("F0") + " m" +
                            (_ended == Full ? "" : ", to " + _ended);
                }
            }

            return text;
        }

        /// <summary>Puts every limit back, on leaving the city or if something goes wrong.</summary>
        public static void Reset()
        {
            foreach (KeyValuePair<uint, float> kv in Lowered)
            {
                Tmpe.PutBack(kv.Key, kv.Value);
            }

            Lowered.Clear();
            Wanted.Clear();
            Owners.Clear();
        }

        private static void AddZones(Gantry g)
        {
            foreach (KeyValuePair<int, SpeedControl> kv in g.Controls)
            {
                int said, step = kv.Value.Step;
                g.ZoneSteps.TryGetValue(kv.Key, out said);
                if (step <= 0)
                {
                    if (said > 0)
                    {
                        Log.Info("Gantry #" + g.Id + ": speed limit back to normal, " + (kv.Value.Sign > 0 ? "still a queue so the signs stay lowered; next try in " + kv.Value.Rest + " s" : "traffic is moving"));
                        g.ZoneSteps.Remove(kv.Key);
                    }

                    continue;
                }

                int signed = Signed(g, kv.Key);
                bool mph = SignStyles.UsesMph((SignStyle)g.Style);
                float length = Walk(g, kv.Key, g.Reach);
                if (length < TooShort)
                {
                    Zone.Clear();
                }

                float slowest = float.MaxValue;
                foreach (uint lane in Zone)
                {
                    float own = Tmpe.OwnKmh(lane);
                    float limit = LimitFor(own, signed, step, mph);
                    float other;
                    if (own <= 0f || limit >= own || (Wanted.TryGetValue(lane, out other) && other <= limit))
                    {
                        continue;
                    }

                    Wanted[lane] = limit;
                    slowest = Mathf.Min(slowest, limit);
                }

                if (said != step)
                {
                    g.ZoneSteps[kv.Key] = step;
                    Log.Info("Gantry #" + g.Id + ": heavy traffic, step " + step + ", speed limit " +
                             (slowest < float.MaxValue ? slowest.ToString("F0") + " km/h" : "unchanged") + " on " + Zone.Count +
                             " lanes for " + length.ToString("F0") + " m" + (_ended == Full ? "" : ", to " + _ended));
                }
            }
        }

        /// <summary>Fills <see cref="Zone"/> with the lanes from a gantry onwards in one direction; returns how far it got (m).</summary>
        private static float Walk(Gantry g, int key, float reach)
        {
            Zone.Clear();
            Seen.Clear();
            NetManager net = Singleton<NetManager>.instance;
            NetSegment[] segments = net.m_segments.m_buffer;
            ushort seg = 0;
            bool toEnd = false;
            float before = float.MaxValue; // how far to another gantry on the same piece of road
            Gantry next = null;
            foreach (GantryLane lane in g.Lanes)
            {
                if (TrafficMeter.Key(lane.Segment, lane.TravelSign) != key || lane.TravelSign == 0)
                {
                    continue;
                }

                NetInfo info = segments[lane.Segment].Info;
                if ((segments[lane.Segment].m_flags & NetSegment.Flags.Created) == 0 || info == null || lane.LaneIndex >= info.m_lanes.Length)
                {
                    continue; // rebuilt since the last scan
                }

                seg = lane.Segment;
                toEnd = Flows(ref segments[seg], info.m_lanes[lane.LaneIndex], true);
                List<Gantry> over;
                if (Owners.TryGetValue(lane.LaneId, out over))
                {
                    Vector2 way = RoadFinder.Heading(g, (sbyte)-lane.TravelSign);
                    foreach (Gantry other in over)
                    {
                        Vector3 to = (other.Start + other.End - g.Start - g.End) * 0.5f;
                        float past = to.x * way.x + to.z * way.y;
                        if (other.Id != g.Id && past < before && (past > 0f || (past == 0f && other.Id > g.Id)))
                        {
                            before = past;
                            next = other;
                        }
                    }
                }

                break;
            }

            if (next != null)
            {
                AddLanes(ref segments[seg], toEnd, Zone);
                _ended = "gantry #" + next.Id;
                return before;
            }

            _ended = "the end of the road";

            // The gantry stands somewhere along its own piece of road: count half of it.
            float length = seg != 0 ? -0.5f * segments[seg].m_averageLength : 0f;
            while (seg != 0 && Seen.Count < MostSegments && Seen.Add(seg))
            {
                int lanes = AddLanes(ref segments[seg], toEnd, Zone);
                length += segments[seg].m_averageLength;
                if (length >= reach || lanes == 0)
                {
                    _ended = lanes == 0 ? "the end of the road" : Full;
                    break;
                }

                seg = Next(g, net, seg, ref toEnd, lanes);
            }

            return Mathf.Max(0f, length);
        }

        private static bool Flows(ref NetSegment s, NetInfo.Lane lane, bool toEnd)
        {
            NetInfo.Direction dir = (s.m_flags & NetSegment.Flags.Invert) != 0 ? NetInfo.InvertDirection(lane.m_finalDirection) : lane.m_finalDirection;
            return (dir & NetInfo.Direction.Both) == (toEnd ? NetInfo.Direction.Forward : NetInfo.Direction.Backward);
        }

        private static int AddLanes(ref NetSegment s, bool toEnd, List<uint> output)
        {
            NetInfo info = s.Info;
            int n = 0;
            uint id = s.m_lanes;
            for (int i = 0; info != null && i < info.m_lanes.Length && id != 0; i++)
            {
                if (LaneScanner.IsCarLane(info.m_lanes[i]) && Flows(ref s, info.m_lanes[i], toEnd))
                {
                    output.Add(id);
                    n++;
                }

                id = Singleton<NetManager>.instance.m_lanes.m_buffer[id].m_nextLane;
            }

            return n;
        }

        private static readonly List<uint> Onward = new List<uint>(), Side = new List<uint>();

        /// <summary>The same road after the node this one runs into; 0 where it ends, turns off, joins a bigger one or meets a gantry.</summary>
        private static ushort Next(Gantry g, NetManager net, ushort from, ref bool toEnd, int lanes)
        {
            NetSegment[] segments = net.m_segments.m_buffer;
            ushort node = toEnd ? segments[from].m_endNode : segments[from].m_startNode;
            Vector3 back = toEnd ? segments[from].m_endDirection : segments[from].m_startDirection;
            ushort best = 0;
            bool bestToEnd = false;
            float bestScore = 0f;
            int joined = 0, widest = 0;
            for (int i = 0; i < 8; i++)
            {
                ushort id = net.m_nodes.m_buffer[node].GetSegment(i);
                if (id == 0)
                {
                    continue;
                }

                joined++;
                if (id != from)
                {
                    // Coming in alongside this one, not from across it: which is the ramp?
                    bool into = segments[id].m_endNode == node;
                    Vector3 other = into ? segments[id].m_endDirection : segments[id].m_startDirection;
                    if (Straightness(back, other) < -0.5f)
                    {
                        Side.Clear();
                        widest = Mathf.Max(widest, AddLanes(ref segments[id], into, Side));
                    }
                }
            }

            if (widest > lanes)
            {
                _ended = "where it joins a wider road";
                return 0;
            }

            for (int i = 0; i < 8; i++)
            {
                ushort id = net.m_nodes.m_buffer[node].GetSegment(i);
                if (id == 0 || id == from)
                {
                    continue;
                }

                bool away = segments[id].m_startNode == node;
                Onward.Clear();
                int count = AddLanes(ref segments[id], away, Onward);
                Vector3 dir = away ? segments[id].m_startDirection : segments[id].m_endDirection;
                float score = Score(Straightness(back, dir), lanes, count, joined);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = id;
                    bestToEnd = away;
                }
            }

            if (best == 0)
            {
                _ended = "a junction";
                return 0;
            }

            Onward.Clear();
            AddLanes(ref segments[best], bestToEnd, Onward);
            foreach (uint lane in Onward)
            {
                List<Gantry> over;
                Gantry other = Owners.TryGetValue(lane, out over) ? over.Find(o => o.Id != g.Id) : null;
                if (other != null)
                {
                    _ended = "gantry #" + other.Id; // from there on, its signs say how fast to go
                    return 0;
                }
            }

            toEnd = bestToEnd;
            return best;
        }

        /// <summary>1 for straight on, 0 for a right angle. Both directions point away from the node.</summary>
        private static float Straightness(Vector3 back, Vector3 ahead)
        {
            return -Vector2.Dot(new Vector2(back.x, back.z).normalized, new Vector2(ahead.x, ahead.z).normalized);
        }

        /// <summary>
        /// How likely a road is to be the same one carrying on; 0 if it isn't. At a fork the straighter one with more of the
        /// lanes wins, so an exit isn't taken for the motorway.
        /// </summary>
        public static float Score(float straight, int lanesBefore, int lanesAfter, int roadsAtNode)
        {
            if (lanesAfter == 0)
            {
                return 0f;
            }

            if (roadsAtNode <= 2)
            {
                return 1f;
            }

            if (straight < 0.5f)
            {
                return 0f;
            }

            return straight + 0.5f * Mathf.Min(1f, lanesAfter / (float)lanesBefore);
        }

        public static byte[] Write(List<Gantry> gantries, object sync)
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write(Version);
                lock (sync)
                {
                    List<Gantry> keep = gantries.FindAll(g => g.RealLimits || g.Reach != UsualReach);
                    w.Write(keep.Count);
                    foreach (Gantry g in keep)
                    {
                        w.Write(g.Id);
                        GantryData.WriteVector(w, g.Start);
                        GantryData.WriteVector(w, g.End);
                        w.Write(g.RealLimits);
                        w.Write(g.Reach);
                    }
                }

                w.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>Applies saved data to the matching gantries; never throws, and keeps what was read before an error.</summary>
        public static int Read(byte[] data, List<Gantry> gantries, out string error)
        {
            error = null;
            int applied = 0;
            if (data == null || data.Length == 0)
            {
                return 0;
            }

            try
            {
                using (var r = new BinaryReader(new MemoryStream(data)))
                {
                    byte version = r.ReadByte();
                    if (version < 1 || version > Version)
                    {
                        error = "unknown version " + version;
                        return 0;
                    }

                    int count = r.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        int id = r.ReadInt32();
                        Vector3 start = GantryData.ReadVector(r);
                        Vector3 end = GantryData.ReadVector(r);
                        bool on = version < 2 || r.ReadBoolean();
                        float reach = version < 2 ? UsualReach : r.ReadSingle();
                        Gantry g = gantries.Find(x => x.Id == id);
                        if (g != null && GantryData.Same(g.Start, start) && GantryData.Same(g.End, end))
                        {
                            g.RealLimits = on;
                            g.Reach = reach >= ShortestReach && reach <= LongestReach ? reach : UsualReach;
                            applied++;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                error = "cut short: " + e.Message;
            }

            return applied;
        }
    }
}
