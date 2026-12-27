namespace JetpackShooter
{
    /// <summary>The maps a host can choose from. Each one is a scene with the same name.</summary>
    public enum GameMap : byte { Arena, Jungle }

    public static class GameMaps
    {
        /// <summary>What players read, in the order of <see cref="GameMap"/>.</summary>
        public static readonly string[] Names = { "Floating Warehouse", "Jungle" };

        public static string SceneName(this GameMap map) => map.ToString();
    }
}
