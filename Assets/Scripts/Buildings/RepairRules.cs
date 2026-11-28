using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>Bir yapının neden onarılamadığı. İpucu yazısı, onarım ışını ve yapay zeka bunu okur.</summary>
    public enum RepairBlock { None, Full, Scarred, UnderFire, NoPearls }

    /// <summary>
    /// Onarım kuralları tek yerde; oyuncu da rakip de aynı kurallarla onarır.
    /// Onarım bedava değildir: denizaltıyı meşgul eder, inci harcar, ateş altında yapılamaz
    /// ve her darbenin bir kısmı kalıcıdır. Böylece savunma tek başına maçı kilitleyemez;
    /// ateşini yoğunlaştıran taraf sonunda yıkar.
    /// </summary>
    [CreateAssetMenu(fileName = "OnarimKurallari", menuName = "Cannon DeepSea/Onarım Kuralları")]
    public sealed class RepairRules : ScriptableObject
    {
        const float MinimumPearls = 0.05f;

        [Tooltip("Saniyede onarılan can.")]
        [Min(0f)] public float healPerSecond = 12f;

        [Tooltip("Kale (karargâh) bu oranla onarılır; 0.5 = yarı hız.")]
        [Range(0.05f, 1f)] public float headquartersRate = 0.5f;

        [Tooltip("Vurulan yapı bu kadar süre onarılamaz (sn).")]
        [Min(0f)] public float underFireDelay = 2f;

        [Tooltip("Her darbenin onarılamayan kısmı (0.2 = darbenin %20'si kalıcı hasar olur).")]
        [Range(0f, 1f)] public float scarRatio = 0.2f;

        [Tooltip("Bir yapıyı sıfırdan tam onarmak, fiyatının bu katı kadar inci tutar.")]
        [Min(0f)] public float fullRepairCostRatio = 0.5f;

        [Tooltip("Fiyatı olmayan yapılar (kale) için bir canın inci bedeli.")]
        [Min(0f)] public float fallbackPearlsPerHealth = 0.1f;

        public static bool IsHeadquarters(Building building) =>
            building != null && building.Definition != null && building.Definition.isHeadquarters;

        /// <summary>Bu yapının saniyede onarılan canı.</summary>
        public float RateFor(Building building) =>
            healPerSecond * (IsHeadquarters(building) ? headquartersRate : 1f);

        /// <summary>Bu yapının bir canını onarmanın inci bedeli.</summary>
        public float PearlsPerHealth(Building building)
        {
            BuildingDefinition definition = building != null ? building.Definition : null;
            if (definition == null || definition.cost <= 0 || definition.maxHealth <= 0f)
                return fallbackPearlsPerHealth;
            return definition.cost * fullRepairCostRatio / definition.maxHealth;
        }

        /// <summary>Yapı az önce vuruldu mu?</summary>
        public bool IsUnderFire(Building building) =>
            building != null && Time.time - building.Health.LastDamagedTime < underFireDelay;

        /// <summary>Ateş altındaysa onarımın yeniden açılmasına kalan süre (sn).</summary>
        public float UnderFireRemaining(Building building) =>
            building == null ? 0f : Mathf.Max(0f, underFireDelay - (Time.time - building.Health.LastDamagedTime));

        /// <summary>Yapı şu an bu takım tarafından onarılabilir mi; değilse neden?</summary>
        public RepairBlock Check(Building building, Team team, TeamWallet wallet)
        {
            if (building == null || !building.Health.IsDamaged) return RepairBlock.Full;
            if (!building.Health.CanBeRepaired) return RepairBlock.Scarred;
            if (IsUnderFire(building)) return RepairBlock.UnderFire;
            if (wallet != null && PearlsPerHealth(building) > 0f && wallet.GetExact(team) < MinimumPearls)
                return RepairBlock.NoPearls;
            return RepairBlock.None;
        }
    }
}
