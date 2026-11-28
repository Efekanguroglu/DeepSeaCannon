using CannonDeepSea.Art;
using CannonDeepSea.Buildings;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Takım rengi: bayrak, fener, mücevher gibi parçaları yapının sahibinin rengine boyar.
    /// Rakibin kurduğu yapılar da böylece bir bakışta ayırt edilir.
    /// </summary>
    public sealed class TeamTint : MonoBehaviour
    {
        [SerializeField] ArtPalette palette;
        [SerializeField] SpriteRenderer[] targets;

        Building _building;

        void Start() => Apply();

        /// <summary>Renkleri yapının şu anki takımına göre yeniden uygular.</summary>
        public void Apply()
        {
            if (_building == null) _building = GetComponentInParent<Building>();
            if (_building == null || palette == null || targets == null) return;

            Color team = palette.TeamColor(_building.Team);
            foreach (SpriteRenderer target in targets)
            {
                if (target == null) continue;
                Color c = team;
                c.a = target.color.a;
                target.color = c;
            }
        }
    }
}
