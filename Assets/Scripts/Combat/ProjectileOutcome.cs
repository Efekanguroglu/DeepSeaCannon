namespace CannonDeepSea.Combat
{
    /// <summary>Bir merminin uçuşunun nasıl bittiği.</summary>
    public enum ProjectileOutcome
    {
        /// <summary>Zemine ya da bir yapıya çarpıp patladı.</summary>
        Exploded,

        /// <summary>Rakip baloncuk kubbesi yuttu.</summary>
        Absorbed,

        /// <summary>Ömrü doldu ya da harita dışına çıktı.</summary>
        Expired,

        /// <summary>Rakip denizaltı savuşturdu; mermi artık onun.</summary>
        Parried
    }
}
