using System;
using Unity.Netcode;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// A frag grenade hurts. A flash grenade blinds whoever looks at it. A mine sticks to a surface
    /// and waits for an enemy. Those three are carried and thrown by hand. The small ones come out
    /// of the grenade launcher.
    /// </summary>
    public enum GrenadeKind : byte { Frag, Flash, Mine, Launched }

    /// <summary>How many grenades of each kind there are.</summary>
    [Serializable]
    public struct GrenadeSet : INetworkSerializeByMemcpy
    {
        /// <summary>How many kinds can be carried. They come first in <see cref="GrenadeKind"/>.</summary>
        public const int Kinds = 3;

        public byte Frags, Flashes, Mines;

        public GrenadeSet(int frags, int flashes, int mines)
        {
            Frags = (byte)frags;
            Flashes = (byte)flashes;
            Mines = (byte)mines;
        }

        public int Total => Frags + Flashes + Mines;

        public int this[GrenadeKind kind] => kind switch
        {
            GrenadeKind.Frag => Frags,
            GrenadeKind.Flash => Flashes,
            GrenadeKind.Mine => Mines,
            _ => 0
        };

        /// <summary>As many of these as fit, frag grenades first and mines last.</summary>
        public GrenadeSet Limit(int room)
        {
            int frags = Mathf.Clamp(room, 0, Frags);
            int flashes = Mathf.Clamp(room - frags, 0, Flashes);
            return new GrenadeSet(frags, flashes, Mathf.Clamp(room - frags - flashes, 0, Mines));
        }

        public static GrenadeSet Of(GrenadeKind kind, int count) =>
            new GrenadeSet(kind == GrenadeKind.Frag ? count : 0, kind == GrenadeKind.Flash ? count : 0, kind == GrenadeKind.Mine ? count : 0);

        public static GrenadeSet operator +(GrenadeSet a, GrenadeSet b) => new GrenadeSet(a.Frags + b.Frags, a.Flashes + b.Flashes, a.Mines + b.Mines);
        public static GrenadeSet operator -(GrenadeSet a, GrenadeSet b) =>
            new GrenadeSet(Mathf.Max(0, a.Frags - b.Frags), Mathf.Max(0, a.Flashes - b.Flashes), Mathf.Max(0, a.Mines - b.Mines));
    }
}
