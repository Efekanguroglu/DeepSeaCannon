using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.Effects;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Kalkan güçlendirme (G): denizaltı kendi baloncuk kubbesinin yanındayken kubbeyi bir süre büyütür ve enerjisini doldurur.
    /// Sönmüş kubbeyi de hemen geri getirir. Uzun bir bekleme süresi vardır. Rakip yapay zeka kubbesi zor durumdayken kullanır.
    /// </summary>
    [RequireComponent(typeof(SubmarineController))]
    public sealed class ShieldBooster : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;
        [Tooltip("Kubbenin merkezine bu kadar yakınken güçlendirebilir.")]
        [SerializeField, Min(0.5f)] float range = 3.2f;
        [SerializeField, Min(0.5f)] float duration = 6f;
        [SerializeField, Range(1f, 2f)] float radiusScale = 1.35f;
        [SerializeField, Min(0f)] float cooldown = 15f;
        [Tooltip("Yapay zeka kubbenin enerjisi bu oranın altına inince güçlendirir.")]
        [SerializeField, Range(0f, 1f)] float autoBelow = 0.35f;

        SubmarineController _controller;
        Repairer _repairer;
        float _cooldown;

        public Team Team => team;
        public float CooldownLeft => _cooldown;
        public ShieldDome Nearest { get; private set; }
        public string HintLine { get; private set; }
        public bool HintReady { get; private set; }

        void Awake()
        {
            _controller = GetComponent<SubmarineController>();
            _repairer = GetComponent<Repairer>();
        }

        void Update()
        {
            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            Nearest = FindDome();

            if (_controller.PlayerControlled)
            {
                if (KeyboardInput.ShieldPressedThisFrame && !UiFocus.Captured) TryBoost();
                if (Nearest == null) HintLine = null;
                else if (_cooldown > 0f) { HintLine = "G: Kalkan (" + Mathf.CeilToInt(_cooldown) + " sn)"; HintReady = false; }
                else if (Nearest.IsBoosted) { HintLine = null; }
                else { HintLine = "G: Kalkanı güçlendir"; HintReady = true; }
            }
            else
            {
                HintLine = null;
                if (Nearest != null && _cooldown <= 0f && !Nearest.IsBoosted && (!Nearest.IsUp || Nearest.Energy01 < autoBelow))
                    TryBoost();
            }
        }

        public bool TryBoost()
        {
            if (_cooldown > 0f || Nearest == null || Nearest.IsBoosted) return false;
            if (_repairer != null && _repairer.IsRepairing) return false;
            Nearest.Boost(duration, radiusScale);
            _cooldown = cooldown;
            CameraShake.Shake(0.12f);
            return true;
        }

        ShieldDome FindDome()
        {
            ShieldDome best = null;
            float bestDistance = range;
            Vector2 p = transform.position;
            foreach (Building building in Building.All)
            {
                if (building == null || building.Team != team) continue;
                ShieldDome dome = building.GetComponentInChildren<ShieldDome>(true);
                if (dome == null) continue;
                float d = Vector2.Distance(p, dome.transform.position);
                if (d < bestDistance) { bestDistance = d; best = dome; }
            }
            return best;
        }
    }
}
