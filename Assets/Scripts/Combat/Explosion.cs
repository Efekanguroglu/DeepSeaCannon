using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>Bir patlamanın bilgisi: nerede, ne büyüklükte, ne kadar hasarla.</summary>
    public readonly struct Explosion
    {
        public readonly Vector2 Point;
        public readonly float Radius;
        public readonly float Damage;

        public Explosion(Vector2 point, float radius, float damage)
        {
            Point = point;
            Radius = radius;
            Damage = damage;
        }
    }
}
