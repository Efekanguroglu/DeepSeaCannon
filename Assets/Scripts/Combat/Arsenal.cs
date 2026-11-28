using System;
using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>
    /// Takımların silah dolabı: hangi silah açık, kaçıncı seviyede. Satın alma Cephanelik'te Bay Yengeç'ten yapılır
    /// (bkz. ArmoryVisitor); burası kuralı ve kaydı tutar. Silahlar maç içinde inciyle alınır, maç bitince sıfırlanır.
    /// </summary>
    public sealed class Arsenal : MonoBehaviour
    {
        [SerializeField] TeamWallet wallet;
        [SerializeField] List<WeaponDefinition> weapons = new List<WeaponDefinition>();

        readonly Dictionary<WeaponDefinition, int>[] _levels = NewLevels();

        static Dictionary<WeaponDefinition, int>[] NewLevels()
        {
            var levels = new Dictionary<WeaponDefinition, int>[Teams.Count];
            for (int i = 0; i < levels.Length; i++) levels[i] = new Dictionary<WeaponDefinition, int>();
            return levels;
        }

        /// <summary>Sahnedeki tek silah dolabı.</summary>
        public static Arsenal Instance { get; private set; }

        public IReadOnlyList<WeaponDefinition> Weapons => weapons;
        public TeamWallet Wallet => wallet;

        /// <summary>Bir takım silah açınca ya da güçlendirince.</summary>
        public event Action<Team, WeaponDefinition> Changed;

        void Awake()
        {
            Instance = this;
            if (wallet == null) wallet = FindAnyObjectByType<TeamWallet>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>0 = kilitli, 1 = açık, 2+ = güçlendirilmiş.</summary>
        public int Level(Team team, WeaponDefinition weapon)
        {
            if (weapon == null) return 1;
            if (_levels[(int)team].TryGetValue(weapon, out int level)) return level;
            return weapon.unlockCost <= 0 ? 1 : 0;
        }

        public bool IsUnlocked(Team team, WeaponDefinition weapon) => Level(team, weapon) >= 1;

        /// <summary>Sıradaki adımın fiyatı (açma ya da güçlendirme). En üst seviyedeyse -1.</summary>
        public int NextCost(Team team, WeaponDefinition weapon)
        {
            int level = Level(team, weapon);
            if (level == 0) return weapon.unlockCost;
            int index = level - 1;
            return weapon.upgradeCosts != null && index < weapon.upgradeCosts.Length ? weapon.upgradeCosts[index] : -1;
        }

        /// <summary>Kuralı denetleyip satın alır. Denizaltının Cephanelik'te olması çağıranın işidir.</summary>
        public bool TryBuy(Team team, WeaponDefinition weapon)
        {
            if (weapon == null) return false;
            int cost = NextCost(team, weapon);
            if (cost < 0) return false;
            if (wallet != null && !wallet.TrySpend(team, cost)) return false;
            _levels[(int)team][weapon] = Level(team, weapon) + 1;
            Changed?.Invoke(team, weapon);
            return true;
        }

        /// <summary>Silahı bedelsiz açar (Hazırlık destesindeki silahlar maça açık başlar).</summary>
        public void Grant(Team team, WeaponDefinition weapon)
        {
            if (weapon == null || IsUnlocked(team, weapon)) return;
            _levels[(int)team][weapon] = 1;
            Changed?.Invoke(team, weapon);
        }

        public WeaponDefinition WeaponFor(BuildingDefinition building)
        {
            if (building == null) return null;
            foreach (WeaponDefinition weapon in weapons)
            {
                if (weapon != null && weapon.building == building) return weapon;
            }
            return null;
        }

        /// <summary>Bu yapı kurulabilir mi: silah kulesiyse silahı açılmış olmalı.</summary>
        public bool CanBuild(Team team, BuildingDefinition building)
        {
            WeaponDefinition weapon = WeaponFor(building);
            return weapon == null || IsUnlocked(team, weapon);
        }

        public int LevelFor(Team team, BuildingDefinition building)
        {
            WeaponDefinition weapon = WeaponFor(building);
            return weapon == null ? 1 : Mathf.Max(1, Level(team, weapon));
        }

        public float DamageMultiplier(Team team, BuildingDefinition building)
        {
            WeaponDefinition weapon = WeaponFor(building);
            float level = weapon == null ? 1f : 1f + weapon.damagePerLevel * (Mathf.Max(1, Level(team, weapon)) - 1);
            return level * (1f + s_teamDamageBonus[(int)team]);
        }

        static readonly float[] s_teamDamageBonus = new float[Teams.Count];

        /// <summary>Takımın tüm silahlarına eklenen hasar oranı (kaptan pasifi). 0.15 = %15.</summary>
        public static void SetTeamDamageBonus(Team team, float bonus) => s_teamDamageBonus[(int)team] = Mathf.Max(0f, bonus);
    }
}
