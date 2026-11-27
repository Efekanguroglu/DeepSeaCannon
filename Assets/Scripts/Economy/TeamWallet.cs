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

        readonly float[] _pearls = new float[2];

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

        public bool TrySpend(Team team, int cost)
        {
            if (!CanAfford(team, cost)) return false;
            _pearls[(int)team] -= cost;
            Changed?.Invoke(team, Get(team));
            return true;
        }
    }
}
