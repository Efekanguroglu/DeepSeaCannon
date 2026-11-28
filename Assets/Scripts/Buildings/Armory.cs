using System.Collections.Generic;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Cephanelik: Bay Yengeç'in dükkânı. Kendi denizaltın üstündeyken silah açar, silahları güçlendirirsin.
    /// Her takım bir tane kurabilir. Bay Yengeç boşta kıskaçlarını sallar, satış yapınca sevinçten zıplar.
    /// </summary>
    [RequireComponent(typeof(Building))]
    public sealed class Armory : MonoBehaviour
    {
        static readonly List<Armory> s_all = new List<Armory>();

        [Tooltip("Bay Yengeç'in görseli (zıplar).")]
        [SerializeField] Transform shopkeeper;
        [SerializeField] ParticleSystem celebration;

        Building _building;
        float _hop = -1f;
        Vector3 _base;

        public Building Building => _building;

        void Awake()
        {
            _building = GetComponent<Building>();
            if (shopkeeper != null) _base = shopkeeper.localPosition;
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        /// <summary>Takımın Cephanelik'i (yoksa null).</summary>
        public static Armory Find(Team team)
        {
            foreach (Armory armory in s_all)
            {
                if (armory != null && armory.Building != null && armory.Building.Team == team) return armory;
            }
            return null;
        }

        /// <summary>Satış oldu: Bay Yengeç zıplar.</summary>
        public void Celebrate()
        {
            _hop = 0f;
            if (celebration != null) celebration.Play(true);
        }

        void Update()
        {
            if (_hop < 0f || shopkeeper == null) return;
            _hop += Time.deltaTime / 0.45f;
            float h = Mathf.Sin(Mathf.PI * Mathf.Clamp01(_hop)) * 0.22f;
            shopkeeper.localPosition = _base + new Vector3(0f, h, 0f);
            if (_hop >= 1f)
            {
                _hop = -1f;
                shopkeeper.localPosition = _base;
            }
        }
    }
}
