using System;
using UnityEngine;

namespace CannonDeepSea.Core
{
    /// <summary>
    /// Can: hasar alır, onarılır, sıfıra inince ölür. Yapılar ve kale bunu kullanır.
    /// Her darbenin bir kısmı kalıcı hasar olur; onarım canı en fazla RepairCap'e kadar çıkarabilir.
    /// </summary>
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] float maxHealth = 100f;

        [Tooltip("Her darbenin onarılamayan kısmı. Yapılarda onarım kuralları bunu ayarlar.")]
        [SerializeField, Range(0f, 1f)] float scarRatio;

        float _current;
        float _scar;
        bool _initialized;

        public event Action<Health> Changed;
        public event Action<Health> Died;

        /// <summary>Hasar alınınca, gerçekten düşen can miktarıyla (efektler ve geri bildirim bunu dinler).</summary>
        public event Action<Health, float> Damaged;

        public float Max => maxHealth;
        public float Current { get { EnsureInitialized(); return _current; } }
        public float Normalized => Current / maxHealth;

        /// <summary>Onarılamayan kalıcı hasar.</summary>
        public float Scar => _scar;
        public float ScarNormalized => _scar / maxHealth;

        /// <summary>Onarımın çıkabileceği en yüksek can.</summary>
        public float RepairCap => maxHealth - _scar;

        public float ScarRatio
        {
            get => scarRatio;
            set => scarRatio = Mathf.Clamp01(value);
        }

        public bool IsDamaged => Current < maxHealth - 0.01f;

        /// <summary>Kalıcı hasarın üstünde onarılacak can var mı?</summary>
        public bool CanBeRepaired => !IsDead && Current < RepairCap - 0.01f;

        public bool IsDead { get; private set; }

        /// <summary>Son hasarın zamanı (Time.time). Hiç vurulmadıysa eksi sonsuz.</summary>
        public float LastDamagedTime { get; private set; } = float.NegativeInfinity;

        void Awake() => EnsureInitialized();

        public void SetMax(float value, bool refill = true)
        {
            EnsureInitialized();
            maxHealth = Mathf.Max(1f, value);
            if (refill)
            {
                _current = maxHealth;
                _scar = 0f;
            }
            else
            {
                _scar = Mathf.Min(_scar, maxHealth);
                _current = Mathf.Min(_current, RepairCap);
            }
            Changed?.Invoke(this);
        }

        public void Damage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            EnsureInitialized();
            float before = _current;
            _current = Mathf.Max(0f, _current - amount);
            float dealt = before - _current;
            _scar = Mathf.Min(maxHealth, _scar + dealt * scarRatio);
            LastDamagedTime = Time.time;
            Changed?.Invoke(this);
            Damaged?.Invoke(this, dealt);
            if (_current <= 0f)
            {
                IsDead = true;
                Died?.Invoke(this);
            }
        }

        /// <summary>Canı kalıcı hasar sınırına kadar artırır; gerçekten eklenen canı döner.</summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f) return 0f;
            EnsureInitialized();
            float before = _current;
            _current = Mathf.Max(before, Mathf.Min(RepairCap, _current + amount));
            float healed = _current - before;
            if (healed > 0f) Changed?.Invoke(this);
            return healed;
        }

        void EnsureInitialized()
        {
            if (_initialized) return;
            _current = maxHealth;
            _initialized = true;
        }
    }
}
