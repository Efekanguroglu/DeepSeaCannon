using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Denizaltı yakınındaki kendi silah kulesinin kontrolünü alır: oyuncu o kuleyle nişan alıp ateş eder.
    /// Cannon Brawl'daki gibi: hangi kuleyle ateş edeceğini denizaltıyı oraya götürerek seçersin.
    /// Yalnızca oyuncunun sürdüğü denizaltıda çalışır; rakibin denizaltısını yapay zeka yönetir.
    /// </summary>
    public sealed class WeaponControl : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;

        [Tooltip("Bir kuleyi kullanmak için ne kadar yakında olmak gerekir. Rakip de aynı kurala uyar.")]
        [SerializeField] WeaponReach reach = new WeaponReach();

        [Tooltip("Kontrol edilen kulenin çevresindeki işaret.")]
        [SerializeField] Transform marker;

        SubmarineController _submarine;
        ProjectileLauncher _active;

        public ProjectileLauncher Active => _active;

        /// <summary>Denizaltı başka bir işle meşgulken (onarım) kule kullanılamaz; onarım bileşeni ayarlar.</summary>
        public bool Locked { get; set; }

        void Awake()
        {
            _submarine = GetComponent<SubmarineController>();
        }

        void Update()
        {
            // Denizaltıyı yapay zeka sürüyorsa kuleleri fareye bağlama
            // Onarımla meşgulken kule bırakılır: tek denizaltı, tek iş
            bool piloted = (_submarine == null || (_submarine.PlayerControlled && !_submarine.IsStunned)) && !Locked && !UiFocus.Captured;
            ProjectileLauncher best = piloted ? FindClosest() : null;
            if (best != _active)
            {
                if (_active != null) _active.PlayerControlled = false;
                _active = best;
                if (_active != null) _active.PlayerControlled = true;
            }

            if (marker != null)
            {
                marker.gameObject.SetActive(_active != null);
                if (_active != null)
                {
                    marker.position = _active.Origin;
                    marker.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 5f) * 0.06f);
                }
            }
        }

        void OnDisable()
        {
            if (_active != null) _active.PlayerControlled = false;
            _active = null;
        }

ProjectileLauncher FindClosest() => ProjectileLauncher.ClosestOperable(team, transform.position, reach);
    }
}
