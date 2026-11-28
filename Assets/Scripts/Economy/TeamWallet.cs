using System;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Economy
{
    /// <summary>
    /// Takımların inci cüzdanı. İnci Çiftlikleri ve kale doldurur, inşa harcar.
    /// </summary>
    public sealed class TeamWallet : MonoBehaviour
    {
        [Tooltip("Maç başında her takımın incisi.")]
        [SerializeField, Min(0)] int startingPearls = 40;

        [Tooltip("Gelir çarpanına eklenebilecek en büyük oran (1 = gelir en fazla iki katına çıkar).")]
        [SerializeField, Min(0f)] float maxIncomeBonus = 1f;

        readonly float[] _incomeBonus = new float[Teams.Count];

        readonly float[] _pearls = new float[Teams.Count];

        /// <summary>Bir takımın inci sayısı (tam sayı olarak) değişince tetiklenir.</summary>
        public event Action<Team, int> Changed;

        void Awake()
        {
            _pearls[0] = startingPearls;
            _pearls[1] = startingPearls;
        }

        public int Get(Team team) => Mathf.FloorToInt(_pearls[(int)team]);

        public bool CanAfford(Team team, int cost) => Get(team) >= cost;

        public void Add(Team team, float amount)
        {
            if (amount <= 0f) return;
            int before = Get(team);
            _pearls[(int)team] += amount;
            if (Get(team) != before) Changed?.Invoke(team, Get(team));
        }

        /// <summary>Gelir çarpanı değişince (Hazine Sandığı kurulunca ya da yıkılınca).</summary>
        public event Action<Team, float> IncomeMultiplierChanged;

        /// <summary>Takımın üretim geliri çarpanı (1 = ek yok).</summary>
        public float IncomeMultiplier(Team team) => 1f + Mathf.Min(maxIncomeBonus, _incomeBonus[(int)team]);

        /// <summary>Takımın gelir ek oranını değiştirir (Hazine Sandığı kullanır).</summary>
        public void AddIncomeBonus(Team team, float delta)
        {
            _incomeBonus[(int)team] = Mathf.Max(0f, _incomeBonus[(int)team] + delta);
            IncomeMultiplierChanged?.Invoke(team, IncomeMultiplier(team));
        }

        /// <summary>Üretim geliri ekler; takımın gelir çarpanı uygulanır. Eklenen miktarı döner.</summary>
        public float AddIncome(Team team, float amount)
        {
            float gained = amount * IncomeMultiplier(team);
            Add(team, gained);
            return gained;
        }

        /// <summary>Kesirli inci (onarım gibi azar azar harcayanlar için).</summary>
        public float GetExact(Team team) => _pearls[(int)team];

        /// <summary>Kesirli miktar harcar (onarım). Yetmezse hiç harcamaz.</summary>
        public bool TrySpendExact(Team team, float amount)
        {
            if (amount <= 0f) return true;
            if (_pearls[(int)team] < amount) return false;
            int before = Get(team);
            _pearls[(int)team] -= amount;
            if (Get(team) != before) Changed?.Invoke(team, Get(team));
            return true;
        }

        public bool TrySpend(Team team, int cost)
        {
            if (!CanAfford(team, cost)) return false;
            _pearls[(int)team] -= cost;
            Changed?.Invoke(team, Get(team));
            return true;
        }
    }
}
