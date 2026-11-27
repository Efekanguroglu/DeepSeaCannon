using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>
    /// Bir denizaltı görünümü (skin): gövde, kule, lomboz renkleri.
    /// Mağazadan alınacak görünümler de böyle birer varlık olacak; çizimler gelince renklerin yanına sprite'lar eklenecek.
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Denizaltı Görünümü", fileName = "Denizalti")]
    public sealed class SubmarineSkin : ScriptableObject
    {
        public string displayName = "Sarı";
        public Color outline = new Color(0.10f, 0.08f, 0.18f, 1f);
        public Color hull = new Color(1f, 0.82f, 0.25f, 1f);
        public Color hullLight = new Color(1f, 0.95f, 0.75f, 0.6f);
        public Color tower = new Color(0.95f, 0.70f, 0.20f, 1f);
        public Color periscope = new Color(0.30f, 0.30f, 0.36f, 1f);
        public Color portholeRim = new Color(0.10f, 0.08f, 0.18f, 1f);
        public Color porthole = new Color(0.62f, 0.92f, 1f, 1f);
        public Color propeller = new Color(0.35f, 0.38f, 0.45f, 1f);
    }
}
