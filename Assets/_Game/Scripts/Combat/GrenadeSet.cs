using System;
using Unity.Netcode;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>A frag grenade hurts. A flash grenade blinds whoever looks at it.</summary>
    public enum GrenadeKind : byte { Frag, Flash }

    /// <summary>How many grenades of each kind there are.</summary>
    [Serializable]
    public struct GrenadeSet : INetworkSerializeByMemcpy
    {
        public byte Frags, Flashes;

        public GrenadeSet(int frags, int flashes)
        {
            Frags = (byte)frags;
            Flashes = (byte)flashes;
        }

        public int Total => Frags + Flashes;

        public int this[GrenadeKind kind] => kind == GrenadeKind.Frag ? Frags : Flashes;

        /// <summary>As many of these as fit, frag grenades first.</summary>
        public GrenadeSet Limit(int room)
        {
            int frags = Mathf.Clamp(room, 0, Frags);
            return new GrenadeSet(frags, Mathf.Clamp(room - frags, 0, Flashes));
        }

        public static GrenadeSet One(GrenadeKind kind) => kind == GrenadeKind.Frag ? new GrenadeSet(1, 0) : new GrenadeSet(0, 1);

        public static GrenadeSet operator +(GrenadeSet a, GrenadeSet b) => new GrenadeSet(a.Frags + b.Frags, a.Flashes + b.Flashes);
        public static GrenadeSet operator -(GrenadeSet a, GrenadeSet b) => new GrenadeSet(a.Frags - b.Frags, a.Flashes - b.Flashes);
    }
}
