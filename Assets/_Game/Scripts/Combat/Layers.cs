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
        /// <summary>Everything that stops a foot or a line of sight.</summary>
        public const int Solid = ~(1 << Debris);
        /// <summary>The arena only, without anyone in it. Bullets hit this and each <see cref="BodyShape"/>.</summary>
        public const int Walls = Solid & ~(1 << Actors);
    }
}
