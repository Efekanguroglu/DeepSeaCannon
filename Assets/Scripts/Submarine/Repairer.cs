using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Denizaltı, hasarlı bir yapının üstünde durunca onu onarır; arada bir onarım ışını görünür.
    /// </summary>
    public sealed class Repairer : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;

        [Tooltip("Yapının kenarından yatayda bu kadar uzaktayken de onarır (birim).")]
        [SerializeField, Min(0f)] float horizontalRange = 0.6f;

        [Tooltip("Yapının en fazla bu kadar üstündeyken onarır (birim).")]
        [SerializeField, Min(0f)] float verticalRange = 8f;

        [SerializeField, Min(0f)] float healPerSecond = 25f;
        [SerializeField] LineRenderer beam;

        public Building Target { get; private set; }

        void Update()
        {
            Target = FindTarget();
            if (Target != null) Target.Health.Heal(healPerSecond * Time.deltaTime);
            UpdateBeam();
        }

        Building FindTarget()
        {
            Vector2 p = transform.position;
            Building best = null;
            float bestHeight = float.MaxValue;

            foreach (Building building in Building.All)
            {
                if (building.Team != team || !building.Health.IsDamaged) continue;

                Vector2 top = building.Top;
                float dx = Mathf.Abs(top.x - p.x) - building.Size.x * 0.5f;
                float dy = p.y - top.y;
                if (dx > horizontalRange || dy < -0.3f || dy > verticalRange) continue;

                if (dy < bestHeight)
                {
                    best = building;
                    bestHeight = dy;
                }
            }
            return best;
        }

        void UpdateBeam()
        {
            if (beam == null) return;
            beam.enabled = Target != null;
            if (Target == null) return;

            beam.positionCount = 2;
            beam.SetPosition(0, transform.position);
            beam.SetPosition(1, Target.Top);
            beam.widthMultiplier = 0.08f + Mathf.Sin(Time.time * 18f) * 0.025f;
        }
    }
}
