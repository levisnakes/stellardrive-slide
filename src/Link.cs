using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using FishNet;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Serializing;
using FishNet.Transporting;
using HarmonyLib;
using Players;
using Players.Network;

namespace Slide
{
    /// <summary>
    /// The host works out every player's movement again, so a slide only works when both sides do the same sums.
    /// The host says hello with its settings, each player with the mod answers, and only those players slide.
    /// </summary>
    internal static class Link
    {
        internal struct HostHello : IBroadcast { public ushort Protocol; public SlideSettings Settings; }
        internal struct PlayerHello : IBroadcast { public ushort Protocol; }

        private const ushort Protocol = 2;
        /// <summary>Hellos come every 2 seconds. A player who has gone quiet for this long no longer has the mod.</summary>
        private const double Quiet = 15;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static readonly ConcurrentDictionary<int, double> HasMod = new ConcurrentDictionary<int, double>();
        private static NetworkManager _network;
        private static bool _serialised;
        private static volatile bool _hostHasMod;
        private static double _nextHello, _started;
        private static bool _warned;

        /// <summary>The player whose movement the host is working out right now, or -1. Per thread, in case a mod moves the host's work to its own thread.</summary>
        [ThreadStatic] private static int _hostPlayer;
        [ThreadStatic] private static bool _hostStep;

        public static SlideSettings Settings = SlideSettings.Default;

        public static bool Allowed => _hostStep ? HasMod.TryGetValue(_hostPlayer, out double at) && Clock.Elapsed.TotalSeconds - at < Quiet : _hostHasMod;

        public static void EnterHostStep(int player) { _hostPlayer = player; _hostStep = true; }
        public static void LeaveHostStep() => _hostStep = false;

        public static void Update()
        {
            NetworkManager network = InstanceFinder.NetworkManager;
            if (network == null || !(network.IsServerStarted || network.IsClientStarted))
            {
                if (_hostHasMod || _warned) { _hostHasMod = _warned = false; HasMod.Clear(); }
                _started = Clock.Elapsed.TotalSeconds;
                return;
            }
            if (!_serialised) AddSerialisers();
            if (network != _network)
            {
                _network = network;
                network.ClientManager.RegisterBroadcast<HostHello>(OnHostHello);
                network.ServerManager.RegisterBroadcast<PlayerHello>(OnPlayerHello);
            }
            double now = Clock.Elapsed.TotalSeconds;
            if (network.IsServerStarted)
            {
                if (now < _nextHello) return;
                _nextHello = now + 2;
                network.ServerManager.Broadcast(new HostHello { Protocol = Protocol, Settings = Plugin.OwnSettings() });
            }
            else if (!_hostHasMod && !_warned && now - _started > 20)
            {
                _warned = true;
                Plugin.Log.Warning("The host does not have this version of Slide, so sliding is off in this game.");
            }
        }

        private static void OnHostHello(HostHello hello, Channel channel)
        {
            if (hello.Protocol != Protocol) return;
            Settings = hello.Settings;
            if (!_hostHasMod) Plugin.Log.Msg("Sliding is on. Sprint, then crouch.");
            _hostHasMod = true;
            _network.ClientManager.Broadcast(new PlayerHello { Protocol = Protocol });
        }

        private static void OnPlayerHello(NetworkConnection player, PlayerHello hello, Channel channel)
        {
            if (hello.Protocol == Protocol) HasMod[player.ClientId] = Clock.Elapsed.TotalSeconds;
        }

        private static void AddSerialisers()
        {
            _serialised = true;
            GenericWriter<PlayerHello>.SetWrite((Writer w, PlayerHello h) => w.WriteUInt16(h.Protocol));
            GenericReader<PlayerHello>.SetRead((Reader r) => new PlayerHello { Protocol = r.ReadUInt16() });
            GenericWriter<HostHello>.SetWrite((Writer w, HostHello h) =>
            {
                w.WriteUInt16(h.Protocol);
                SlideSettings s = h.Settings;
                foreach (float value in new[] { s.StartSpeed, s.Push, s.PushTopSpeed, s.TopSpeed, s.Friction, s.SlopePull, s.SteerDegrees, s.PushCooldown }) w.WriteSingle(value);
            });
            // Values are read in the order they are written here.
            GenericReader<HostHello>.SetRead((Reader r) => new HostHello
            {
                Protocol = r.ReadUInt16(),
                Settings = new SlideSettings
                {
                    StartSpeed = r.ReadSingle(), Push = r.ReadSingle(), PushTopSpeed = r.ReadSingle(), TopSpeed = r.ReadSingle(),
                    Friction = r.ReadSingle(), SlopePull = r.ReadSingle(), SteerDegrees = r.ReadSingle(), PushCooldown = r.ReadSingle()
                }
            });
        }
    }

    /// <summary>Marks the steps the host works out for a player, so it can look up whether that player has the mod.</summary>
    [HarmonyPatch(typeof(TrackedPlayerServer), nameof(TrackedPlayerServer.UpdatePhysics))]
    internal static class HostStep
    {
        private static readonly Func<TrackedPlayer, PlayerNetworkState> State = AccessTools.MethodDelegate<Func<TrackedPlayer, PlayerNetworkState>>(AccessTools.PropertyGetter(typeof(TrackedPlayer), "NetworkState"));

        private static void Prefix(TrackedPlayerServer __instance) => Link.EnterHostStep(State(__instance).OwnerId);
        private static void Finalizer() => Link.LeaveHostStep();
    }
}
