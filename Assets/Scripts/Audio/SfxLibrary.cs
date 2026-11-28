using UnityEngine;

namespace CannonDeepSea.Audio
{
    /// <summary>Oyunun ses kütüphanesi: her olayın sesi. Sesler Editör/Ses Üret menüsüyle koddan üretilir.</summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Ses Kütüphanesi", fileName = "SesKutuphanesi")]
    public sealed class SfxLibrary : ScriptableObject
    {
        [Header("Savaş")]
        public AudioClip explosionSmall;
        public AudioClip explosionBig;
        public AudioClip fire;
        public AudioClip parry;
        public AudioClip stun;
        public AudioClip buildingDestroyed;

        [Header("İnşa ve ekonomi")]
        public AudioClip build;
        public AudioClip upgrade;
        public AudioClip purchase;
        public AudioClip pearl;
        public AudioClip ability;

        [Header("Arayüz")]
        public AudioClip click;
        public AudioClip win;
        public AudioClip lose;

        [Header("Müzik")]
        public AudioClip menuMusic;
        public AudioClip battleMusic;
    }
}
