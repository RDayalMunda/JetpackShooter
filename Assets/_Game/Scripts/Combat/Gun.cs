namespace JetpackShooter
{
    /// <summary>One particular gun with its own bullets, which stay with it when it changes hands.</summary>
    public struct Gun
    {
        public WeaponDefinition Definition;
        public int Loaded;
        public int Spare;

        public int Total => Loaded + Spare;
        public bool IsEmpty => Total <= 0;

        public static Gun Full(WeaponDefinition definition)
        {
            return new Gun { Definition = definition, Loaded = definition.magazineSize, Spare = definition.reserveSize };
        }
    }
}
