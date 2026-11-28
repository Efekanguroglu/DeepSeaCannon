namespace CannonDeepSea.Core
{
    /// <summary>
    /// Haritadaki takımlar. İki kişilik maçta Left oyuncu, Right rakiptir; beş kişilik herkes-tek maçta
    /// beş takım da ayrı bir kaptandır. Her takım diğer bütün takımların düşmanıdır.
    /// </summary>
    public enum Team
    {
        Left,
        Right,
        Third,
        Fourth,
        Fifth
    }

    public static class Teams
    {
        /// <summary>Takım sayısı (dizi boyları için).</summary>
        public const int Count = 5;

        public static readonly Team[] All = { Team.Left, Team.Right, Team.Third, Team.Fourth, Team.Fifth };

        public static bool AreEnemies(Team a, Team b) => a != b;
    }
}
