using System.Collections.Generic;
using ColossalFramework;
using GantryTool.Data;
using UnityEngine;

namespace GantryTool.Detect
{
    /// <summary>
    /// How slow the traffic under a gantry is: how far below the speed limit its cars are driving, 0 (at the limit, or no
    /// cars) to 100 (stopped). The game's own traffic density only counts how much road the cars cover, so a busy road
    /// that's still moving reads as full; this looks at the cars' speeds, as real variable speed limits do.
    ///
    /// Measured for each road and each direction on it (see <see cref="Key"/>), so a queue one way on a two-way road
    /// doesn't lower the signs for the other way.
    ///
    /// Only traffic the signs are for counts: cars that have reached the gantry, and the road ahead of it. Cars speeding up
    /// away from a queue count as moving, so a gantry just past one doesn't report it.
    ///
    /// Measured twice: against the limit in force now, which decides the limits, and against the road's own. They differ only
    /// where the mod has lowered the real limit (<see cref="SpeedZones"/>): cars obeying that aren't in a queue.
    /// </summary>
    public static class TrafficMeter
    {
        private const int MinCars = 3;          // fewer cars than this: too few to tell, treated as moving
        private const float CellSize = 32f;     // the vehicle grid's
        private const int GridSize = 540;

        private static readonly Dictionary<int, float> Sums = new Dictionary<int, float>();
        private static readonly Dictionary<int, float> OwnSums = new Dictionary<int, float>();
        private static readonly Dictionary<uint, float> OwnLimits = new Dictionary<uint, float>();
        private static readonly Dictionary<int, int> Counts = new Dictionary<int, int>();
        private static readonly Dictionary<uint, float> Limits = new Dictionary<uint, float>();
        private static readonly Dictionary<uint, int> Keys = new Dictionary<uint, int>();
        private static readonly HashSet<ushort> Segments = new HashSet<ushort>();

        /// <summary>One direction of one road under a gantry.</summary>
        public static int Key(ushort segment, int travelSign)
        {
            return segment * 4 + Mathf.Clamp(travelSign, -1, 1) + 1;
        }

        /// <summary>The travel direction of a <see cref="Key"/>: +1, -1, or 0 for a lane used both ways.</summary>
        public static int TravelSign(int key)
        {
            return key % 4 - 1;
        }

        /// <summary>
        /// Fills <paramref name="slow"/> with the slowdown, 0-100, of each direction of each road under the gantry, against the
        /// limit in force now, and <paramref name="slowOwn"/> with the same against the road's own limit. Main thread.
        /// </summary>
        public static void Measure(Gantry g, Dictionary<int, int> slow, Dictionary<int, int> slowOwn)
        {
            List<GantryLane> lanes = g.Lanes;
            Under.Clear();
            slow.Clear();
            slowOwn.Clear();
            OwnSums.Clear();
            OwnLimits.Clear();
            Sums.Clear();
            Counts.Clear();
            Limits.Clear();
            Keys.Clear();
            Segments.Clear();
            if (lanes.Count == 0)
            {
                return;
            }

            NetManager net = Singleton<NetManager>.instance;
            VehicleManager vm = Singleton<VehicleManager>.instance;
            PathManager pm = Singleton<PathManager>.instance;
            Vehicle[] vehicles = vm.m_vehicles.m_buffer;
            ushort[] grid = vm.m_vehicleGrid;

            foreach (GantryLane lane in lanes)
            {
                // The lane's speed limit in the game's speed units (1 = 50 km/h, times 8).
                int key = Key(lane.Segment, lane.TravelSign);
                bool first = !slow.ContainsKey(key);
                slow[key] = slowOwn[key] = 0;
                Include(lane, key);
                List<GantryLane> more = first ? SpeedZones.Ahead(g, key) : null;
                Under.Add(lane.Segment);
                for (int i = 0; more != null && i < more.Count; i++)
                {
                    if (!Keys.ContainsKey(more[i].LaneId))
                    {
                        Include(more[i], key);
                    }
                }
            }

            foreach (ushort segId in Segments)
            {
                Bounds b = net.m_segments.m_buffer[segId].m_bounds;
                int x0 = Mathf.Clamp((int)(b.min.x / CellSize + GridSize / 2), 0, GridSize - 1);
                int z0 = Mathf.Clamp((int)(b.min.z / CellSize + GridSize / 2), 0, GridSize - 1);
                int x1 = Mathf.Clamp((int)(b.max.x / CellSize + GridSize / 2), 0, GridSize - 1);
                int z1 = Mathf.Clamp((int)(b.max.z / CellSize + GridSize / 2), 0, GridSize - 1);
                for (int z = z0; z <= z1; z++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        ushort id = grid[z * GridSize + x];
                        int guard = 0;
                        while (id != 0 && ++guard < 65536)
                        {
                            Count(g, ref vehicles[id], segId, pm);
                            id = vehicles[id].m_nextGridVehicle;
                        }
                    }
                }
            }

            foreach (KeyValuePair<int, int> kv in Counts)
            {
                if (kv.Value >= MinCars)
                {
                    slow[kv.Key] = Mathf.RoundToInt(100f * (1f - Sums[kv.Key] / kv.Value));
                    slowOwn[kv.Key] = Mathf.RoundToInt(100f * (1f - OwnSums[kv.Key] / kv.Value));
                }
            }
        }

        private static void Include(GantryLane lane, int key)
        {
            float inForce = SpeedZones.IsLowered(lane.LaneId) ? Integration.Tmpe.InForceKmh(lane.LaneId, lane.SpeedKmh) : lane.SpeedKmh;
            OwnLimits[lane.LaneId] = Mathf.Max(lane.SpeedKmh, 10f) / 50f * 8f;
            Limits[lane.LaneId] = Mathf.Max(inForce, 10f) / 50f * 8f;
            Keys[lane.LaneId] = key;
            Segments.Add(lane.Segment);
        }

        private static readonly HashSet<ushort> Under = new HashSet<ushort>();

        /// <summary>True for a car at or past the gantry, going the way of <paramref name="travel"/>.</summary>
        public static bool Reached(Gantry g, int travel, Vector3 car)
        {
            Vector2 way = RoadFinder.Heading(g, (sbyte)-travel);
            Vector3 from = car - (g.Start + g.End) * 0.5f;
            return from.x * way.x + from.z * way.y > -5f; // its middle: the front is there already
        }

        /// <summary>
        /// True for a car pulling away: well under way, and gaining speed steadily. In a queue that stops and starts, cars do
        /// that for a moment too, but too few at once to hide it.
        /// </summary>
        public static bool SpeedingUp(float now, float before, float earlier, float acceleration, float target)
        {
            return now >= target * 0.25f && now > before && before > earlier && now - earlier > acceleration * 0.8f;
        }

        /// <summary>A car's speed some steps ago (the game keeps the last four, 16 frames apart).</summary>
        private static float SpeedBefore(ref Vehicle v, int steps)
        {
            switch ((v.m_lastFrame - steps) & 3)
            {
                case 0: return v.m_frame0.m_velocity.magnitude;
                case 1: return v.m_frame1.m_velocity.magnitude;
                case 2: return v.m_frame2.m_velocity.magnitude;
                default: return v.m_frame3.m_velocity.magnitude;
            }
        }

        private static float Share(float speed, float target)
        {
            return target > 0.1f ? Mathf.Clamp01(speed / target) : 1f;
        }

        private static void Count(Gantry g, ref Vehicle v, ushort segId, PathManager pm)
        {
            const Vehicle.Flags Driving = Vehicle.Flags.Created | Vehicle.Flags.Spawned;
            if ((v.m_flags & (Driving | Vehicle.Flags.Deleted)) != Driving || v.m_leadingVehicle != 0 || v.m_path == 0)
            {
                return;
            }

            VehicleInfo info = v.Info;
            if (info == null || info.m_vehicleType != VehicleInfo.VehicleType.Car)
            {
                return;
            }

            PathUnit.Position pos;
            if (!pm.m_pathUnits.m_buffer[v.m_path].GetPosition(v.m_pathPositionIndex >> 1, out pos) || pos.m_segment != segId)
            {
                return;
            }

            uint laneId = PathManager.GetLaneID(pos);
            float limit;
            if (!Limits.TryGetValue(laneId, out limit))
            {
                return; // on the same road, but not in a lane under the gantry
            }

            int key = Keys[laneId];
            int travel = TravelSign(key);
            if (travel != 0 && Under.Contains(segId) && !Reached(g, travel, v.GetLastFramePosition()))
            {
                return;
            }

            float speed = v.GetLastFrameVelocity().magnitude;
            float target = Mathf.Min(limit, info.m_maxSpeed);
            if (SpeedingUp(speed, SpeedBefore(ref v, 1), SpeedBefore(ref v, 2), info.m_acceleration, target))
            {
                speed = float.MaxValue;
            }

            float rel = Share(speed, target);
            float sum;
            OwnSums[key] = (OwnSums.TryGetValue(key, out sum) ? sum : 0f) + Share(speed, Mathf.Min(OwnLimits[laneId], info.m_maxSpeed));
            int n;
            Sums[key] = (Sums.TryGetValue(key, out sum) ? sum : 0f) + rel;
            Counts[key] = (Counts.TryGetValue(key, out n) ? n : 0) + 1;
        }
    }
}
