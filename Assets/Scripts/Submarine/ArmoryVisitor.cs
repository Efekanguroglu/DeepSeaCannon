using CannonDeepSea.Buildings;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Denizaltının Cephanelik ziyareti: kendi Cephanelik'inin üstündeyken Bay Yengeç'ten silah alabilir.
    /// Oyuncu C ile dükkânı açar (ShopPanel); rakip yapay zeka TryBuy'ı doğrudan çağırır. Kural aynıdır.
    /// </summary>
    public sealed class ArmoryVisitor : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;
        [SerializeField, Min(0f)] float horizontalRange = 0.6f;
        [SerializeField, Min(0f)] float verticalRange = 8f;

        SubmarineController _submarine;
        Repairer _repairer;

        public Team Team => team;

        /// <summary>Altındaki kendi Cephanelik'i (yoksa null).</summary>
        public Armory Current { get; private set; }

        public string HintLine { get; private set; }

        void Awake()
        {
            _submarine = GetComponent<SubmarineController>();
            _repairer = GetComponent<Repairer>();
        }

        void Update()
        {
            Armory armory = Armory.Find(team);
            Current = armory != null && InRange(armory.Building) ? armory : null;
            bool player = _submarine == null || _submarine.PlayerControlled;
            HintLine = player && Current != null && !UiFocus.Captured ? "C: Cephanelik" : null;
        }

        void OnDisable() => HintLine = null;

        /// <summary>Bay Yengeç'ten silah açar ya da güçlendirir. Denizaltı Cephanelik'in üstünde olmalı.</summary>
        public bool TryBuy(WeaponDefinition weapon)
        {
            Armory armory = Armory.Find(team);
            if (armory == null || !InRange(armory.Building) || Arsenal.Instance == null) return false;
            if (_repairer != null && _repairer.IsRepairing) return false;
            if (!Arsenal.Instance.TryBuy(team, weapon)) return false;
            armory.Celebrate();
            return true;
        }

        public bool InRange(Building building)
        {
            if (building == null) return false;
            Vector2 p = transform.position;
            Vector2 top = building.Top;
            float dx = Mathf.Abs(top.x - p.x) - building.Size.x * 0.5f;
            float dy = p.y - top.y;
            return dx <= horizontalRange && dy >= -0.3f && dy <= verticalRange;
        }
    }
}
