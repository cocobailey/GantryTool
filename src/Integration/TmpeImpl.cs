using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using GantryTool.Detect;
using TrafficManager.API;
using TrafficManager.API.Manager;
using TrafficManager.API.Notifier;
using TrafficManager.API.Traffic.Enums;

namespace GantryTool.Integration
{
    /// <summary>
    /// The only code touching TMPE.API. Every method is NoInlining so the JIT never pulls TMPE types into a
    /// caller before <see cref="Tmpe"/> has checked TM:PE is enabled.
    ///
    /// API facts (reference/TMPE, TM:PE build installed 2026-03): Implementations.ManagerFactory
    /// .VehicleRestrictionsManager.GetAllowedVehicleTypes(segment, info, laneIndex, laneInfo, mode) returns
    /// the allowed ExtVehicleType flags; restriction edits call NotifyStartEndNode, which raises
    /// Notifier.EventModified with InstanceID = the segment (via SimulationManager.AddAction).
    /// </summary>
    internal static class TmpeImpl
    {
        // Anything that drives on the road surface. Trams count: a car-banned lane with trams still has traffic.
        // Not const: a constant of a TM:PE type makes tools that rewrite this DLL (FPS Booster does, with Mono.Cecil)
        // open TMPE.API to save it, and fail when they can't find it. Then the mod is loaded unpatched.
        private static readonly ExtVehicleType RoadTraffic = ExtVehicleType.RoadVehicle | ExtVehicleType.Trolleybus | ExtVehicleType.Tram;
        private static readonly ExtVehicleType GeneralTraffic = ExtVehicleType.PassengerCar | ExtVehicleType.CargoTruck;
        private static readonly ExtVehicleType Buses = ExtVehicleType.Bus | ExtVehicleType.Trolleybus;

        private static Action<ushort> _callback;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static LaneRestriction GetRestriction(ushort segmentId, NetInfo info, int laneIndex, NetInfo.Lane laneInfo)
        {
            IVehicleRestrictionsManager vrm = Implementations.ManagerFactory.VehicleRestrictionsManager;
            ExtVehicleType allowed = vrm.GetAllowedVehicleTypes(segmentId, info, (uint)laneIndex, laneInfo,
                VehicleRestrictionsMode.Configured);

            if ((allowed & RoadTraffic) == ExtVehicleType.None)
            {
                return LaneRestriction.Banned;
            }

            // Bus-only: buses allowed, no private cars or trucks (taxis / emergency / service may still be).
            if ((allowed & GeneralTraffic) == ExtVehicleType.None && (allowed & Buses) != ExtVehicleType.None)
            {
                return LaneRestriction.Reserved;
            }

            return LaneRestriction.None;
        }

        /// <summary>Game speed units (1.0 = 50 km/h): the custom limit if one is set, else the lane's default.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static float GetSpeedLimit(uint laneId, NetInfo.Lane laneInfo)
        {
            return Implementations.ManagerFactory.SpeedLimitManager.GetGameSpeedLimit(laneId, laneInfo);
        }

        // TM:PE's API can read limits but not set them. The manager behind it keeps the limits cars drive by in an array,
        // worked out from the ones it saves; only that array is written here.
        private static float[] _inForce;
        private static Func<uint, float> _own;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool FindLimits()
        {
            _inForce = null;
            _own = null;
            object manager = Implementations.ManagerFactory.SpeedLimitManager;
            FieldInfo field = manager.GetType().GetField("cachedLaneSpeedLimits_", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo own = manager.GetType().GetMethod("CalculateGameSpeedLimit", new[] { typeof(uint) });
            _inForce = field != null ? field.GetValue(manager) as float[] : null;
            if (_inForce == null || own == null || own.ReturnType != typeof(float))
            {
                return false;
            }

            _own = (Func<uint, float>)Delegate.CreateDelegate(typeof(Func<uint, float>), manager, own);
            return true;
        }

        public static float OwnLimit(uint laneId)
        {
            return _own(laneId);
        }

        public static float InForce(uint laneId)
        {
            return _inForce[laneId];
        }

        public static void SetInForce(uint laneId, float limit)
        {
            _inForce[laneId] = limit;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Subscribe(Action<ushort> onSegmentModified)
        {
            _callback = onSegmentModified;
            Implementations.Notifier.EventModified += OnModified;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Unsubscribe(Action<ushort> onSegmentModified)
        {
            Implementations.Notifier.EventModified -= OnModified;
            _callback = null;
        }

        private static void OnModified(OnModifiedEventArgs args)
        {
            try
            {
                if (args != null && args.InstanceID.Type == InstanceType.NetSegment && _callback != null)
                {
                    _callback(args.InstanceID.NetSegment);
                }
            }
            catch (Exception e)
            {
                Log.Error("TM:PE EventModified handler failed", e);
            }
        }
    }
}
