namespace SeapowerMultiplayer.Net2
{
    /// <summary>
    /// v2 protocol identity. The version participates in the LiteNetLib connect key,
    /// so mismatched plugin builds are refused at the transport level before any
    /// message flows; the Hello/Welcome handshake re-checks it for transports without
    /// key-based accept (Steam) and validates session mode (PvP vs co-op).
    /// Bump ProtocolVersion on every wire-format change (one bump per overhaul phase).
    /// </summary>
    public static class ProtocolInfo
    {
        
        // 240: the streamed lat/lon is real geography under the game's LCC projection.
        // 239 sent the old linear mapping's coordinates, which under LCC sit near the pole
        // and only round-trip back to the right place through the same wrong mapping.
        public const ushort ProtocolVersion = 240;

        /// <summary>
        /// The Sea Power build both players are running. Save files embed indices
        /// into per-vessel data (flight deck elevators, recovery points) that differ
        /// between game builds, so a save synced across mismatched builds throws
        /// deep inside the game's own loader and leaves the client on a dead loading
        /// screen. Compared during the handshake so the pairing is refused instead.
        /// </summary>
        public static string GameVersion => UnityEngine.Application.version ?? "";

        /// <summary>LiteNetLib connection key - versioned so old/new builds cannot pair.</summary>
        public static string ConnectKey => $"{PluginInfo.PLUGIN_GUID}/p{ProtocolVersion}";

        /// <summary>Start of the client-local UID band (sent in Welcome). Host-assigned
        /// ids stay far below this, so client-side spawns can never collide.</summary>
        public const int ClientUidBase = 100_000_000;

        /// <summary>Width of each guest's private UID band.</summary>
        public const int ClientUidBandSize = 100_000_000;

        /// <summary>
        /// Per-slot UID band. Guests used to share one band, which was fine while there
        /// was only ever one of them and a guaranteed collision the moment there were
        /// two: both would floor their allocator to the same number and hand out the same
        /// ids for unrelated local objects.
        ///
        /// Slots 1..7 → 100M..700M, comfortably inside int.MaxValue. The wire format
        /// already carried this per-client in Welcome, so nothing else has to change.
        /// </summary>
        public static int UidBaseForSlot(byte slot)
            => slot < 1 ? 0 : ClientUidBase + (slot - 1) * ClientUidBandSize;

        /// <summary>Self-imposed cap for unreliable state packets. LiteNetLib 1.3.5
        /// THROWS TooBigPacketException for Unreliable payloads above
        /// GetMaxSinglePacketSize(), which at the initial MTU of 1024 is 1023 bytes
        /// and only grows if MTU discovery succeeds - so packets must be sized to
        /// the floor. (Verified live: 1100 B batches crashed the host streamer on
        /// every tick, killing all state streaming + census.)</summary>
        public const int MaxStatePacketBytes = 1000;
    }

    public enum HandshakeState : byte
    {
        Disconnected,
        AwaitingHello,    // host: peer connected, waiting for client Hello
        AwaitingWelcome,  // client: Hello sent, waiting for host verdict
        Established,      // handshake complete - gameplay messages flow
        Refused,          // terminal: version/mode mismatch or handshake timeout
    }
}
