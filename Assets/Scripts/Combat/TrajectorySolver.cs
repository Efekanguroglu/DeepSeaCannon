using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Merminin yolunu fizik motoruyla aynı adımlarla (yerçekimi + akıntı, sabit zaman adımı) önceden hesaplar
    /// ve bir hedefe ulaşan atışı bulur. Rakip yapay zeka nişan almak için kullanır.
    /// </summary>
    public static class TrajectorySolver
    {
        /// <summary>Bulunan atış: yön, çıkış hızı ve yükseliş açısı.</summary>
        public readonly struct Shot
        {
            public readonly Vector2 Direction;
            public readonly float Speed;
            public readonly float Elevation;

            public Shot(Vector2 direction, float speed, float elevation)
            {
                Direction = direction;
                Speed = speed;
                Elevation = elevation;
            }
        }

        const int SpeedIterations = 22;
        const float MaxFlightTime = 10f;

        /// <summary>Merminin ivmesi: yerçekimi × gravityScale + akıntı kuvveti × etki ÷ kütle.</summary>
        public static Vector2 AccelerationFor(ProjectileData data, Vector2 currentForce, float mass)
        {
            return Physics2D.gravity * data.EffectiveGravity
                 + currentForce * data.currentInfluence / Mathf.Max(0.0001f, mass);
        }

        /// <summary>
        /// Mermi hedefin x'ine vardığında hangi yükseklikte olur?
        /// Yolda zemine çarparsa blocked = true ve çarptığı yükseklik döner.
        /// Hedefe clearance kadar yakın çarpmalar engel sayılmaz (yapı zaten zeminde durur).
        /// Hiç varamıyorsa false döner.
        /// </summary>
        public static bool HeightAtX(
            Vector2 start, Vector2 velocity, Vector2 acceleration, float targetX,
            DestructibleTerrain terrain, float clearance,
            out float height, out bool blocked, float drag = 0f)
        {
            height = float.NegativeInfinity;
            blocked = false;

            float dt = Time.fixedDeltaTime;
            float side = Mathf.Sign(targetX - start.x);
            float floor = terrain != null && terrain.Grid != null ? terrain.WorldBounds.yMin - 4f : -60f;

            Vector2 p = start;
            Vector2 v = velocity;
            for (float t = 0f; t < MaxFlightTime; t += dt)
            {
                // Box2D ile aynı sıra: önce hız, sonra konum
                v += acceleration * dt;
                if (drag > 0f) v *= 1f / (1f + dt * drag); // suyun direnci (Box2D ile aynı biçim)
                Vector2 next = p + v * dt;

                if ((next.x - targetX) * side >= 0f)
                {
                    float span = next.x - p.x;
                    float k = Mathf.Abs(span) > 1e-5f ? (targetX - p.x) / span : 1f;
                    height = Mathf.Lerp(p.y, next.y, k);
                    return true;
                }

                if (terrain != null && Mathf.Abs(targetX - next.x) > clearance && terrain.IsSolidAt(next))
                {
                    blocked = true;
                    height = next.y;
                    return true;
                }

                if (next.y < floor) return false;
                p = next;
            }
            return false;
        }

        /// <summary>
        /// Hedefe ulaşan, yolu zemine takılmayan en alçak açılı atışı arar.
        /// Açılar minElevation'dan maxElevation'a doğru denenir; her açı için doğru hız ikiye bölmeyle bulunur.
        /// </summary>
        public static bool TrySolve(
            Vector2 origin, float muzzleDistance, float minSpeed, float maxSpeed,
            Vector2 acceleration, Vector2 target, DestructibleTerrain terrain, float clearance,
            float minElevation, float maxElevation, float elevationStep,
            out Shot shot, float drag = 0f)
        {
            shot = default;
            float side = target.x >= origin.x ? 1f : -1f;
            float step = Mathf.Max(1f, elevationStep);

            for (float elevation = minElevation; elevation <= maxElevation + 0.01f; elevation += step)
            {
                float rad = elevation * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(rad) * side, Mathf.Sin(rad));
                Vector2 start = origin + direction * muzzleDistance;

                if (!TrySolveSpeed(start, direction, minSpeed, maxSpeed, acceleration, target, drag, out float speed)) continue;

                HeightAtX(start, direction * speed, acceleration, target.x, terrain, clearance, out _, out bool blocked, drag);
                if (blocked) continue;

                shot = new Shot(direction, speed, elevation);
                return true;
            }
            return false;
        }

        // Iska = hedefin x'indeki yükseklik − hedefin yüksekliği. Hız arttıkça büyür, sıfır noktasını ikiye bölerek bulur.
        static bool TrySolveSpeed(
            Vector2 start, Vector2 direction, float minSpeed, float maxSpeed,
            Vector2 acceleration, Vector2 target, float drag, out float speed)
        {
            speed = 0f;
            float lo = minSpeed, hi = maxSpeed;

            if (Miss(start, direction, hi, acceleration, target, drag) < 0f) return false; // en güçlü atış bile yetişmiyor
            if (Miss(start, direction, lo, acceleration, target, drag) > 0f) return false; // en zayıf atış bile aşıyor

            for (int i = 0; i < SpeedIterations; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (Miss(start, direction, mid, acceleration, target, drag) < 0f) lo = mid;
                else hi = mid;
            }
            speed = (lo + hi) * 0.5f;
            return true;
        }

        static float Miss(Vector2 start, Vector2 direction, float speed, Vector2 acceleration, Vector2 target, float drag)
        {
            if (!HeightAtX(start, direction * speed, acceleration, target.x, null, 0f, out float height, out _, drag))
                return float.NegativeInfinity;
            return height - target.y;
        }
    }
}
