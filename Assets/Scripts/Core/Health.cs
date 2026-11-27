using System;
using UnityEngine;

namespace CannonDeepSea.Core
{
    /// <summary>
    /// Can: hasar alır, onarılır, sıfıra inince ölür. Yapılar ve ileride kale bunu kullanır.
    /// </summary>
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] float maxHealth = 100f;

        float _current;
        bool _initialized;

        public event Action<Health> Changed;
        public event Action<Health> Died;

        public float Max => maxHealth;
        public float Current { get { EnsureInitialized(); return _current; } }
        public float Normalized => Current / maxHealth;
        public bool IsDamaged => Current < maxHealth - 0.01f;
        public bool IsDead { get; private set; }

        void Awake() => EnsureInitialized();

        public void SetMax(float value, bool refill = true)
        {
            EnsureInitialized();
            maxHealth = Mathf.Max(1f, value);
            _current = refill ? maxHealth : Mathf.Min(_current, maxHealth);
            Changed?.Invoke(this);
        }

        public void Damage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            EnsureInitialized();
            _current = Mathf.Max(0f, _current - amount);
            Changed?.Invoke(this);
            if (_current <= 0f)
            {
                IsDead = true;
                Died?.Invoke(this);
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            EnsureInitialized();
            float before = _current;
            _current = Mathf.Min(maxHealth, _current + amount);
            if (!Mathf.Approximately(before, _current)) Changed?.Invoke(this);
        }

        void EnsureInitialized()
        {
            if (_initialized) return;
            _current = maxHealth;
            _initialized = true;
        }
    }
}
