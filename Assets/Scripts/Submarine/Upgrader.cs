using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Denizaltının yükseltme yeteneği: kendi yapısının üstündeyken F tuşuyla yapıyı inci karşılığında yükseltir.
    /// Rakipte yapay zeka TryUpgrade(...)'i çağırır; kural aynıdır: denizaltı yapının üstünde olmalı
    /// ve onarımla meşgul olmamalı.
    /// </summary>
    public sealed class Upgrader : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;
        [Tooltip("Boşsa denizaltının inşa bileşenindeki cüzdan kullanılır.")]
        [SerializeField] TeamWallet wallet;
        [Tooltip("Yapının kenarından yatayda bu kadar uzaktayken de yükseltebilir (birim).")]
        [SerializeField, Min(0f)] float horizontalRange = 0.6f;
        [Tooltip("Yapının en fazla bu kadar üstündeyken yükseltebilir (birim).")]
        [SerializeField, Min(0f)] float verticalRange = 8f;

        SubmarineController _submarine;
        Repairer _repairer;

        /// <summary>Altındaki, yükseltilebilir kendi yapısı (yoksa null).</summary>
        public Upgradable Target { get; private set; }

        /// <summary>Denizaltı üstündeki ipucu satırı (yalnız oyuncuda).</summary>
        public string HintLine { get; private set; }
        public bool HintReady { get; private set; }

        public TeamWallet Wallet => wallet;

        void Awake()
        {
            _submarine = GetComponent<SubmarineController>();
            _repairer = GetComponent<Repairer>();
            if (wallet == null)
            {
                var builder = GetComponent<BuildController>();
                if (builder != null) wallet = builder.Wallet;
            }
        }

        void Update()
        {
            bool player = _submarine == null || _submarine.PlayerControlled;
            bool busy = _repairer != null && _repairer.IsRepairing;
            Target = FindTarget();

            if (player && !busy && !UiFocus.Captured && Target != null && KeyboardInput.UpgradePressedThisFrame)
                TryUpgrade(Target);

            HintLine = null;
            if (player && !busy && Target != null)
            {
                HintReady = Target.CanAfford(wallet);
                HintLine = "F: Yükselt (" + Target.NextCost + ")";
            }
        }

        void OnDisable() => HintLine = null;

        /// <summary>Verilen yapıyı yükseltmeyi dener; denizaltı onun üstünde değilse olmaz.</summary>
        public bool TryUpgrade(Upgradable target)
        {
            if (target == null || target.IsMaxed || !InRange(target.Building)) return false;
            if (_repairer != null && _repairer.IsRepairing) return false;
            return target.TryUpgrade(wallet);
        }

        public bool InRange(Building building)
        {
            if (building == null || building.Team != team) return false;
            Vector2 p = transform.position;
            Vector2 top = building.Top;
            float dx = Mathf.Abs(top.x - p.x) - building.Size.x * 0.5f;
            float dy = p.y - top.y;
            return dx <= horizontalRange && dy >= -0.3f && dy <= verticalRange;
        }

        Upgradable FindTarget()
        {
            Upgradable best = null;
            float bestHeight = float.MaxValue;
            foreach (Upgradable upgradable in Upgradable.All)
            {
                if (upgradable == null || upgradable.IsMaxed || !InRange(upgradable.Building)) continue;
                float dy = transform.position.y - upgradable.Building.Top.y;
                if (dy < bestHeight)
                {
                    bestHeight = dy;
                    best = upgradable;
                }
            }
            return best;
        }
    }
}
