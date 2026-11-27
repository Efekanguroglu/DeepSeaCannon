using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CannonDeepSea.EnvironmentSystem
{
    /// <summary>
    /// Deniz akıntısı: mermileri yatayda iten kuvvet. Belirli aralıklarla yön ve şiddet değiştirir.
    /// Pozitif değer sağa, negatif değer sola iter.
    /// </summary>
    public sealed class WaterCurrent : MonoBehaviour
    {
        [Tooltip("Akıntının ulaşabileceği en yüksek şiddet (birim/sn²).")]
        [SerializeField, Min(0f)] float maxStrength = 3f;

        [Tooltip("Akıntı kaç saniyede bir değişsin? 0 = hiç değişmesin.")]
        [SerializeField, Min(0f)] float changeInterval = 8f;

        [Tooltip("Şu anki şiddet. changeInterval 0'dan büyükse oyun başında rastgele seçilir.")]
        [SerializeField] float strength;

        float _timer;

        /// <summary>Akıntı değişince yeni şiddetle tetiklenir.</summary>
        public event Action<float> Changed;

        public float Strength => strength;
        public float MaxStrength => maxStrength;
        public Vector2 Force => new Vector2(strength, 0f);

        void Start()
        {
            if (changeInterval > 0f) Roll();
        }

        void Update()
        {
            if (changeInterval <= 0f) return;
            _timer += Time.deltaTime;
            if (_timer >= changeInterval) Roll();
        }

        /// <summary>Yeni rastgele bir akıntı seçer (yarım birimlik adımlarla).</summary>
        public void Roll()
        {
            SetStrength(Mathf.Round(Random.Range(-maxStrength, maxStrength) * 2f) / 2f);
        }

        /// <summary>Akıntıyı belirli bir değere ayarlar ve değişim sayacını sıfırlar.</summary>
        public void SetStrength(float value)
        {
            strength = Mathf.Clamp(value, -maxStrength, maxStrength);
            _timer = 0f;
            Changed?.Invoke(strength);
        }
    

        /// <summary>Biyomun akıntı karakterini uygular (en yüksek şiddet ve değişim sıklığı).</summary>
        public void Configure(float newMaxStrength, float newChangeInterval)
        {
            maxStrength = Mathf.Max(0f, newMaxStrength);
            changeInterval = Mathf.Max(0f, newChangeInterval);
            strength = Mathf.Clamp(strength, -maxStrength, maxStrength);
            _timer = 0f;
        }
}
}
