namespace JetpackShooter
{
    /// <summary>
    /// Physics layers. Bodies and dropped guns only touch the arena, so what they do on one
    /// phone never changes a shot, a jump or a grenade.
    /// </summary>
    public static class Layers
    {
        public const int Debris = 6;
        /// <summary>Players, grenades, and the areas around pickups.</summary>
        public const int Actors = 7;
        /// <summary>Mines only touch the arena, so nobody trips over one. Bullets hit them.</summary>
        public const int Mines = 8;
        /// <summary>Everything that stops a foot or a line of sight.</summary>
        public const int Solid = ~((1 << Debris) | (1 << Mines));
        /// <summary>The arena only, without anyone in it.</summary>
        public const int Walls = Solid & ~(1 << Actors);
        /// <summary>What bullets hit, besides the <see cref="BodyShape"/> of each fighter.</summary>
        public const int Shootable = Walls | (1 << Mines);
    }
}
