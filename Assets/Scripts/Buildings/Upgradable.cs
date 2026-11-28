using System;
using System.Collections.Generic;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Yapı yükseltmesi. Denizaltı yapının üstündeyken bir tuşla, inci karşılığında seviye atlatır.
    /// Her seviye canı artırır; yapının kendi bileşenleri (IUpgradeHandler) kendi güçlerini artırır:
    /// çiftlik daha çok üretir, kule daha sık ateş eder, kubbe daha dayanıklı olur…
    /// Seviye yıldızları yapının üstünde yanar; yükseltme anında kabarcık ve ışık çıkar.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public sealed class Upgradable : MonoBehaviour
    {
        static readonly List<Upgradable> s_all = new List<Upgradable>();
        static readonly List<IUpgradeHandler> s_handlers = new List<IUpgradeHandler>();

        public static IReadOnlyList<Upgradable> All => s_all;

        [SerializeField, Range(1, 5)] int maxLevel = 3;
        [Tooltip("Sonraki seviyenin fiyatı: yapının fiyatı × bu oran × şu anki seviye.")]
        [SerializeField, Min(0f)] float costRatio = 0.8f;
        [SerializeField, Min(0)] int minimumCost = 10;
        [Tooltip("Her seviyenin en yüksek cana eklediği oran.")]
        [SerializeField, Min(0f)] float healthPerLevel = 0.3f;

        [Header("Görsel")]
        [Tooltip("Seviye yıldızları: 2. seviyede ilki, 3. seviyede ikincisi yanar.")]
        [SerializeField] SpriteRenderer[] stars;
        [SerializeField] ParticleSystem burst;
        [Tooltip("Yükseltmede kısa bir büyüyüp küçülme yapan görsel kök.")]
        [SerializeField] Transform visual;

        Building _building;
        int _level = 1;
        float _punch = -1f;
        Vector3 _visualScale = Vector3.one;

        public Building Building => _building;
        public int Level => _level;
        public int MaxLevel => maxLevel;
        public bool IsMaxed => _level >= maxLevel;

        public int NextCost
        {
            get
            {
                int baseCost = _building != null && _building.Definition != null ? _building.Definition.cost : 0;
                return Mathf.Max(minimumCost, Mathf.RoundToInt(baseCost * costRatio * _level));
            }
        }

        public event Action<Upgradable> Upgraded;
        public static event Action<Upgradable> AnyUpgraded;

        void Awake()
        {
            _building = GetComponent<Building>();
            if (visual != null) _visualScale = visual.localScale;
            UpdateStars();
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        public bool CanAfford(TeamWallet wallet) => wallet == null || wallet.CanAfford(_building.Team, NextCost);

        /// <summary>Takımın incisiyle bir seviye yükseltir. Denizaltının yapının üstünde olma kuralını çağıran denetler.</summary>
        public bool TryUpgrade(TeamWallet wallet)
        {
            if (IsMaxed || _building.Health.IsDead) return false;
            if (wallet != null && !wallet.TrySpend(_building.Team, NextCost)) return false;

            _level++;
            Health health = _building.Health;
            float before = health.Max;
            float baseHealth = _building.Definition != null ? _building.Definition.maxHealth : before;
            float target = baseHealth * (1f + healthPerLevel * (_level - 1));
            health.SetMax(target, false);
            health.Heal(target - before);

            GetComponents(s_handlers);
            foreach (IUpgradeHandler handler in s_handlers) handler.ApplyLevel(_level);

            UpdateStars();
            if (burst != null) burst.Play(true);
            _punch = 0f;
            Upgraded?.Invoke(this);
            AnyUpgraded?.Invoke(this);
            return true;
        }

        void Update()
        {
            if (_punch < 0f || visual == null) return;
            _punch += Time.deltaTime / 0.35f;
            float s = 1f + 0.16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(_punch)) * (1f - Mathf.Clamp01(_punch) * 0.5f);
            visual.localScale = _visualScale * s;
            if (_punch >= 1f)
            {
                _punch = -1f;
                visual.localScale = _visualScale;
            }
        }

        void UpdateStars()
        {
            if (stars == null) return;
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] != null) stars[i].enabled = _level >= i + 2;
            }
        }
    }
}
