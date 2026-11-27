using UnityEngine;

namespace CannonDeepSea.Core
{
    /// <summary>
    /// Fizik katmanlarının adları ve aralarındaki kurallar. Oyun açılırken kendiliğinden uygulanır.
    /// </summary>
    public static class PhysicsLayers
    {
        public const string Submarine = "Submarine";
        public const string Projectile = "Projectile";
        public const string Building = "Building";

        public static int BuildingMask => LayerMask.GetMask(Building);
        public static int ProjectileLayer => LayerMask.NameToLayer(Projectile);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Configure()
        {
            int submarine = LayerMask.NameToLayer(Submarine);
            int projectile = LayerMask.NameToLayer(Projectile);
            int building = LayerMask.NameToLayer(Building);
            if (submarine < 0) return;

            // Denizaltı mermilerden etkilenmez; mermi onun içinden geçer
            if (projectile >= 0) Physics2D.IgnoreLayerCollision(submarine, projectile, true);

            // Denizaltılar birbirine takılmaz, yapıları itip devirmez; yalnızca zemine çarpar
            Physics2D.IgnoreLayerCollision(submarine, submarine, true);
            if (building >= 0) Physics2D.IgnoreLayerCollision(submarine, building, true);
        }
    }
}
