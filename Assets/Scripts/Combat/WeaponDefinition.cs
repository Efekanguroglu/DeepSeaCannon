using CannonDeepSea.Buildings;
using UnityEngine;

namespace CannonDeepSea.Combat
{
    /// <summary>Kulenin nasıl nişan aldığı.</summary>
    public enum AimMode
    {
        /// <summary>Açı ve güç: mermi kavis çizer (torpido, füze, yengeç).</summary>
        Ballistic,
        /// <summary>Düz çizgi: güç yok, imlecin olduğu yere (lazer).</summary>
        Direct,
        /// <summary>Nişan yok: kendi başına bir yere düşer (atom).</summary>
        Automatic
    }

    /// <summary>
    /// Bay Yengeç'in sattığı bir silah: hangi kuleyi açtığı, açma fiyatı ve güçlendirme fiyatları.
    /// Açma fiyatı 0 olan silah baştan açıktır (torpido); yine de güçlendirilebilir.
    /// </summary>
    [CreateAssetMenu(fileName = "Silah", menuName = "Cannon DeepSea/Silah")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        public string displayName = "Silah";
        [TextArea] public string description;
        public Sprite icon;

        [Tooltip("Bu silahı kullanan kule. Silah açılmadan kurulamaz.")]
        public BuildingDefinition building;

        [Tooltip("Cephanelik'te açma fiyatı (inci). 0 = baştan açık.")]
        [Min(0)] public int unlockCost = 60;

        [Tooltip("Sırasıyla 2. ve 3. seviyenin güçlendirme fiyatı.")]
        public int[] upgradeCosts = { 40, 70 };

        [Tooltip("Her güçlendirme seviyesinin hasara eklediği oran.")]
        [Min(0f)] public float damagePerLevel = 0.25f;

        public int MaxLevel => 1 + (upgradeCosts != null ? upgradeCosts.Length : 0);
    }
}
