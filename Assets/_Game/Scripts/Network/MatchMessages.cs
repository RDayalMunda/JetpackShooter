using System;
using Unity.Netcode;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>A gun and its bullets.</summary>
    public struct PackedGun : INetworkSerializeByMemcpy
    {
        public byte Weapon, Loaded, Spare;
    }

    /// <summary>What someone carries, and how many gifts from the host are already counted in.</summary>
    public struct PackedLoadout : INetworkSerializeByMemcpy
    {
        public PackedGun First, Second;
        public GrenadeSet Grenades;
        public byte Slot, GiftCount;
    }

    /// <summary>Where a fighter is and how they move, at one moment on the clock of whoever moves them.</summary>
    public struct Motion : INetworkSerializable
    {
        [Flags]
        enum Flags : byte { Grounded = 1, Crouching = 2, Jetpack = 4, Dash = 8, JetBlocked = 16, JetSputters = 32 }

        public float Time;
        public Vector3 Position;
        /// <summary>Counts lives, so that a late message cannot move the next life.</summary>
        public byte Life;
        ushort velocityX, velocityY, velocityZ, yaw, pitch;
        byte height;
        Flags flags;

        public Motion(float time, byte life, in PlayerState state)
        {
            Time = time;
            Life = life;
            Position = state.Position;
            velocityX = Mathf.FloatToHalf(state.Velocity.x);
            velocityY = Mathf.FloatToHalf(state.Velocity.y);
            velocityZ = Mathf.FloatToHalf(state.Velocity.z);
            yaw = PackAngle(state.Yaw);
            pitch = PackAngle(state.Pitch);
            height = (byte)Mathf.RoundToInt(state.Height * 100f);
            flags = (state.Grounded ? Flags.Grounded : 0) | (state.Crouching ? Flags.Crouching : 0)
                | (state.JetpackActive ? Flags.Jetpack : 0) | (state.DashLeft > 0f ? Flags.Dash : 0)
                | (state.JetBlockLeft > 0f ? Flags.JetBlocked : 0) | (state.JetSputters ? Flags.JetSputters : 0);
        }

        public PlayerState ToState() => new PlayerState
        {
            Position = Position,
            Velocity = new Vector3(Mathf.HalfToFloat(velocityX), Mathf.HalfToFloat(velocityY), Mathf.HalfToFloat(velocityZ)),
            Yaw = UnpackAngle(yaw),
            Pitch = Mathf.DeltaAngle(0f, UnpackAngle(pitch)),
            Height = height / 100f,
            Grounded = (flags & Flags.Grounded) != 0,
            Crouching = (flags & Flags.Crouching) != 0,
            JetpackActive = (flags & Flags.Jetpack) != 0,
            JetSputters = (flags & Flags.JetSputters) != 0,
            // Others only need to know that these are going on, not how much is left.
            DashLeft = (flags & Flags.Dash) != 0 ? PlayerController.TickInterval : 0f,
            JetBlockLeft = (flags & Flags.JetBlocked) != 0 ? PlayerController.TickInterval : 0f
        };

        static ushort PackAngle(float angle) => (ushort)(Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 360f * 65536f) & 0xFFFF);
        static float UnpackAngle(ushort packed) => packed / 65536f * 360f;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Time);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Life);
            serializer.SerializeValue(ref velocityX);
            serializer.SerializeValue(ref velocityY);
            serializer.SerializeValue(ref velocityZ);
            serializer.SerializeValue(ref yaw);
            serializer.SerializeValue(ref pitch);
            serializer.SerializeValue(ref height);
            serializer.SerializeValue(ref flags);
        }
    }

    /// <summary>Where everyone is now. Sent many times a second, so losing one does not matter.</summary>
    public struct Snapshot : INetworkSerializable
    {
        public struct Entry : INetworkSerializable
        {
            public byte Id, Weapon;
            public Motion Motion;

            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
            {
                serializer.SerializeValue(ref Id);
                serializer.SerializeValue(ref Weapon);
                serializer.SerializeValue(ref Motion);
            }
        }

        // Reused for every snapshot, because creating an array each time would cause stutter on phones.
        public static readonly Entry[] Entries = new Entry[Room.MaxPlayers];

        public float TimeLeft;
        public int Count;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref TimeLeft);
            serializer.SerializeValue(ref Count);
            Count = Mathf.Clamp(Count, 0, Entries.Length);
            for (int i = 0; i < Count; i++) serializer.SerializeValue(ref Entries[i]);
        }
    }

    /// <summary>One fighter, for someone who just came into the match.</summary>
    public struct FighterInfo : INetworkSerializable
    {
        public byte Id, Life, Weapon;
        public string Name;
        public int Kills, Deaths;
        public bool InPlay;
        public float Health, RespawnLeft;
        public Vector3 Position;
        public float Yaw;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Life);
            serializer.SerializeValue(ref Weapon);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref Kills);
            serializer.SerializeValue(ref Deaths);
            serializer.SerializeValue(ref InPlay);
            serializer.SerializeValue(ref Health);
            serializer.SerializeValue(ref RespawnLeft);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Yaw);
        }
    }

    /// <summary>One shot. The seed makes every device scatter the pellets the same way.</summary>
    public struct PackedShot : INetworkSerializeByMemcpy
    {
        public Vector3 Muzzle;
        public float Pitch, Yaw, Spread;
        public ushort Seed;
        public byte Weapon;
        public byte Scoped;
    }

    /// <summary>A hit that a guest saw on their own screen.</summary>
    public struct StrikeClaim : INetworkSerializeByMemcpy
    {
        public Vector3 Point, Push;
        public float Damage;
        public byte Victim;
        public PackedCause Cause;
    }

    /// <summary>What someone was hit with.</summary>
    public struct PackedCause : INetworkSerializeByMemcpy
    {
        public AttackKind Kind;
        public GrenadeKind Grenade;
        public byte Weapon, Headshot;
    }

    /// <summary>Something the host gives a guest to carry.</summary>
    public struct PackedGift : INetworkSerializeByMemcpy
    {
        public PackedGun Gun;
        public GrenadeSet Grenades;
        public int Amount;
        public GiftKind Kind;
        public byte Slot;
    }

    /// <summary>One thing that lies around or floats on a circle.</summary>
    public struct ItemInfo : INetworkSerializeByMemcpy
    {
        public const byte NoCircle = 255;

        public Vector3 Position, Velocity;
        public Quaternion Rotation;
        public PackedGun Gun;
        public GrenadeSet Grenades;
        public ushort Id;
        public byte Circle, Falling;
    }

    /// <summary>One mine that sticks somewhere in the arena.</summary>
    public struct MineInfo : INetworkSerializeByMemcpy
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public byte Owner, Number;
    }

    /// <summary>The whole match as it is now, for someone who just came in.</summary>
    public struct MatchInfo : INetworkSerializable
    {
        public float TimeLeft;
        /// <summary>Above zero when the match is over and the results are showing.</summary>
        public float ResultsLeft;
        public byte YourId;
        public FighterInfo[] Fighters;
        public ItemInfo[] Items;
        public MineInfo[] Mines;
        /// <summary>Seconds until each circle has a new item, and until each health pack is back.</summary>
        public float[] Circles, Packs;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref TimeLeft);
            serializer.SerializeValue(ref ResultsLeft);
            serializer.SerializeValue(ref YourId);
            serializer.SerializeValue(ref Fighters);
            serializer.SerializeValue(ref Items);
            serializer.SerializeValue(ref Mines);
            serializer.SerializeValue(ref Circles);
            serializer.SerializeValue(ref Packs);
        }
    }
}
