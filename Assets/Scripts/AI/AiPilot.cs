using CannonDeepSea.Submarine;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.AI
{
    /// <summary>
    /// Rakibin denizaltısını sürer: oyuncunun klavyesi yerine MoveInput'u o verir.
    /// Önündeki tepelere çarpmamak için önce güvenli yüksekliğe çıkar, sonra ilerler, en son hedefe iner.
    /// </summary>
    public sealed class AiPilot : MonoBehaviour
    {
        [SerializeField] SubmarineController submarine;
        [SerializeField] DestructibleTerrain terrain;

        [Tooltip("Tepelerin üstünden geçerken zeminden en az bu kadar yukarıda kalır (birim).")]
        [SerializeField, Min(0f)] float clearance = 1.8f;

        [Tooltip("Engel ararken denizaltının boyu kadar sağına soluna da bakar (birim).")]
        [SerializeField, Min(0f)] float sideMargin = 1.8f;

        [Tooltip("Hedefe bu mesafeden itibaren yavaşlamaya başlar (birim).")]
        [SerializeField, Min(0.1f)] float slowRadius = 1.8f;

        [Tooltip("Hedefe bu kadar yaklaşınca varmış sayılır (birim).")]
        [SerializeField, Min(0.01f)] float arriveTolerance = 0.12f;

        Vector2 _destination;
        bool _hasDestination;

        public SubmarineController Submarine => submarine;
        public Vector2 Position => submarine != null ? (Vector2)submarine.transform.position : (Vector2)transform.position;
        public bool HasDestination => _hasDestination;
        public Vector2 Destination => _destination;

        public void GoTo(Vector2 destination)
        {
            _destination = destination;
            _hasDestination = true;
        }

        public void Stop()
        {
            _hasDestination = false;
            if (submarine != null) submarine.MoveInput = Vector2.zero;
        }

        public bool IsNear(Vector2 point, float tolerance) => (Position - point).sqrMagnitude <= tolerance * tolerance;

        void OnEnable()
        {
            // Bu denizaltıyı artık klavye değil yapay zeka sürer
            if (submarine != null) submarine.PlayerControlled = false;
        }

        void Update()
        {
            if (submarine == null) return;
            if (!_hasDestination)
            {
                submarine.MoveInput = Vector2.zero;
                return;
            }

            Vector2 position = Position;
            Vector2 waypoint = NextWaypoint(position, _destination);
            Vector2 delta = waypoint - position;

            if (waypoint == _destination && delta.magnitude <= arriveTolerance)
            {
                submarine.MoveInput = Vector2.zero;
                return;
            }

            // Hedefe yaklaştıkça yavaşla
            submarine.MoveInput = Vector2.ClampMagnitude(delta / slowRadius, 1f);
        }

        Vector2 NextWaypoint(Vector2 from, Vector2 to)
        {
            if (Mathf.Abs(to.x - from.x) < 0.5f) return to;          // hedefin üstünde: doğrudan in ya da çık

            float safeY = SafeHeight(from.x, to.x);
            if (from.y < safeY - 0.3f)
            {
                // Önce yüksel; tepede asılı bir kaya (adacık) varsa önce yandaki açık sütuna kay
                if (ColumnClear(from.x, from.y, safeY)) return new Vector2(from.x, safeY);
                for (float step = 0.8f; step <= 12f; step += 0.8f)
                {
                    float toward = Mathf.Sign(to.x - from.x);
                    if (ColumnClear(from.x + toward * step, from.y, safeY)) return new Vector2(from.x + toward * step, from.y);
                    if (ColumnClear(from.x - toward * step, from.y, safeY)) return new Vector2(from.x - toward * step, from.y);
                }
                return new Vector2(from.x, safeY);
            }
            return new Vector2(to.x, Mathf.Max(to.y, safeY));               // sonra güvenli yükseklikte ilerle
        }

        // Denizaltının genişliğinde, iki yükseklik arasında katı zemin yok mu?
        bool ColumnClear(float x, float fromY, float toY)
        {
            if (terrain == null || terrain.Grid == null) return true;
            for (float y = fromY + 0.6f; y <= toY + 0.6f; y += 0.3f)
            {
                if (terrain.IsSolidAt(new Vector2(x, y)) || terrain.IsSolidAt(new Vector2(x - 0.9f, y)) || terrain.IsSolidAt(new Vector2(x + 0.9f, y)))
                    return false;
            }
            return true;
        }

        // Yol boyunca en yüksek zemin + pay
        float SafeHeight(float fromX, float toX)
        {
            if (terrain == null || terrain.Grid == null) return float.NegativeInfinity;

            float min = Mathf.Min(fromX, toX) - sideMargin;
            float max = Mathf.Max(fromX, toX) + sideMargin;
            float top = float.NegativeInfinity;
            for (float x = min; x <= max; x += 0.4f)
            {
                if (terrain.TryGetSurfaceY(x, out float y) && y > top) top = y;
            }
            return top + clearance;
        }
    }
}
