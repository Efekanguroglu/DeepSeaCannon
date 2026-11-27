using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Denizaltı yakınındaki kendi silah kulesinin kontrolünü alır: oyuncu o kuleyle nişan alıp ateş eder.
    /// Cannon Brawl'daki gibi: hangi kuleyle ateş edeceğini denizaltıyı oraya götürerek seçersin.
    /// </summary>
    public sealed class WeaponControl : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;

        [Tooltip("Kulenin yatayda en fazla bu kadar uzağındayken kontrol edilir (birim).")]
        [SerializeField, Min(0f)] float horizontalRange = 2.2f;

        [Tooltip("Kulenin en fazla bu kadar üstündeyken kontrol edilir (birim).")]
        [SerializeField, Min(0f)] float verticalRange = 9f;

        [Tooltip("Kontrol edilen kulenin çevresindeki işaret.")]
        [SerializeField] Transform marker;

        ProjectileLauncher _active;

        public ProjectileLauncher Active => _active;

        void Update()
        {
            ProjectileLauncher best = FindClosest();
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

        ProjectileLauncher FindClosest()
        {
            Vector2 p = transform.position;
            ProjectileLauncher best = null;
            float bestDistance = float.MaxValue;

            foreach (ProjectileLauncher launcher in ProjectileLauncher.All)
            {
                if (launcher.Team != team) continue;
                Vector2 origin = launcher.Origin;
                float dx = Mathf.Abs(origin.x - p.x);
                float dy = p.y - origin.y;
                if (dx > horizontalRange || dy < -1f || dy > verticalRange) continue;

                float distance = (origin - p).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = launcher;
                    bestDistance = distance;
                }
            }
            return best;
        }
    }
}
