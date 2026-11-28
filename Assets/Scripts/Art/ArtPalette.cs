using UnityEngine;

namespace CannonDeepSea.Art
{
    /// <summary>
    /// Oyunun sabit renk paleti (sanat rehberi). Yapı çizimleri, efektler ve arayüz renklerini buradan alır.
    /// Zemin renkleri her biyomun kendi malzemesindedir; burası yapıların ve takımların renkleridir.
    /// Kurallar: Docs/SanatRehberi.md
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Sanat/Renk Paleti", fileName = "Palet")]
    public sealed class ArtPalette : ScriptableObject
    {
        [Header("Çizgi ve ışık")]
        [Tooltip("Tüm çizimlerin dış çizgisi (koyu lacivert).")]
        public Color outline = new Color(0.10f, 0.08f, 0.18f, 1f);
        [Tooltip("Gölge bandı bu renkle çarpılır: gölgeler soğuk ve morumsu olur.")]
        public Color shadowTint = new Color(0.70f, 0.66f, 0.86f, 1f);
        [Tooltip("Sol üstten gelen ışığın kenar parlaması.")]
        public Color rim = new Color(1f, 0.98f, 0.86f, 1f);

        [Header("Takımlar")]
        public Color teamLeft = new Color(0.35f, 0.78f, 1f, 1f);
        public Color teamRight = new Color(1f, 0.45f, 0.42f, 1f);

        [Header("Ahşap (batık gemi)")]
        public Color woodDark = new Color(0.42f, 0.27f, 0.24f, 1f);
        public Color wood = new Color(0.64f, 0.42f, 0.30f, 1f);
        public Color woodLight = new Color(0.82f, 0.62f, 0.44f, 1f);

        [Header("Pirinç")]
        public Color brassDark = new Color(0.76f, 0.50f, 0.20f, 1f);
        public Color brass = new Color(0.98f, 0.78f, 0.32f, 1f);

        [Header("Metal (kule)")]
        public Color metalDark = new Color(0.22f, 0.33f, 0.44f, 1f);
        public Color metal = new Color(0.36f, 0.56f, 0.64f, 1f);
        public Color metalLight = new Color(0.54f, 0.76f, 0.80f, 1f);

        [Header("Deniz canlıları")]
        public Color coral = new Color(0.94f, 0.44f, 0.50f, 1f);
        public Color coralLight = new Color(1f, 0.68f, 0.64f, 1f);
        public Color shell = new Color(0.58f, 0.46f, 0.70f, 1f);
        public Color shellLight = new Color(0.72f, 0.60f, 0.84f, 1f);
        public Color nacre = new Color(0.94f, 0.86f, 0.96f, 1f);
        public Color pearl = new Color(1f, 0.97f, 0.92f, 1f);
        public Color seaweed = new Color(0.28f, 0.60f, 0.46f, 1f);
        public Color seaweedLight = new Color(0.46f, 0.80f, 0.56f, 1f);

        [Header("Taş ve cam")]
        public Color stone = new Color(0.50f, 0.50f, 0.62f, 1f);
        public Color stoneLight = new Color(0.68f, 0.68f, 0.80f, 1f);
        public Color glassDark = new Color(0.12f, 0.20f, 0.34f, 1f);

        [Header("Işıltılar")]
        public Color glowCyan = new Color(0.62f, 0.95f, 1f, 1f);
        public Color glowWarm = new Color(1f, 0.86f, 0.50f, 1f);

        public Color teamThird = new Color(0.45f, 0.92f, 0.55f, 1f);
        public Color teamFourth = new Color(1f, 0.80f, 0.32f, 1f);
        public Color teamFifth = new Color(0.78f, 0.58f, 1f, 1f);

        public Color TeamColor(CannonDeepSea.Core.Team team)
        {
            switch (team)
            {
                case CannonDeepSea.Core.Team.Left: return teamLeft;
                case CannonDeepSea.Core.Team.Right: return teamRight;
                case CannonDeepSea.Core.Team.Third: return teamThird;
                case CannonDeepSea.Core.Team.Fourth: return teamFourth;
                default: return teamFifth;
            }
        }
    }
}
