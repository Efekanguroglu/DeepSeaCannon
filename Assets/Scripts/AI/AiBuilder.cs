using System;
using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using CannonDeepSea.TerrainSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CannonDeepSea.AI
{
    /// <summary>Rakibin kurabileceği bir yapı ve onu ne kadar sevdiği.</summary>
    [Serializable]
    public sealed class AiBuildOption
    {
        public BuildingDefinition definition;

        [Tooltip("Seçilme ağırlığı: büyük olan daha sık kurulur.")]
        [Min(0f)] public float weight = 1f;

        [Tooltip("Aynı anda en fazla kaç tane.")]
        [Min(0)] public int maxCount = 3;

        [Tooltip("Maçın başında, başka bir şeyden önce bu kadar kurulur (liste sırasıyla).")]
        [Min(0)] public int openingCount;

        [Tooltip("-1: kalenin arkasına, +1: cepheye (rakibe doğru) kurmayı sever.")]
        [Range(-1f, 1f)] public float frontBias;
    }

    /// <summary>
    /// Rakibin inşaatçısı. Ara ara düşünür: sıradaki yapıyı seçer, incisi yetene kadar biriktirir,
    /// sonra etki alanında oyuncuyla aynı kurallara uyan bir yer bulup kurar.
    /// </summary>
    public sealed class AiBuilder : MonoBehaviour
    {
        [SerializeField] Team team = Team.Right;
        [SerializeField] DestructibleTerrain terrain;
        [SerializeField] InfluenceMap influence;
        [SerializeField] TeamWallet wallet;
        [SerializeField] List<AiBuildOption> options = new List<AiBuildOption>();

        [Header("Tempo")]
        [Tooltip("İki karar arası bekleme (sn): en az / en çok.")]
        [SerializeField] Vector2 thinkInterval = new Vector2(2.5f, 5f);

        [Header("Yer seçimi")]
        [Tooltip("Her kararda denenecek rastgele nokta sayısı.")]
        [SerializeField, Range(4, 64)] int placementSamples = 24;
        [SerializeField, Min(0.05f)] float maxSlopeDrop = BuildPlacement.DefaultMaxSlopeDrop;
        [Tooltip("Yer seçimindeki rastgelelik. Büyürse yapıların cephe/arka tercihi zayıflar.")]
        [SerializeField, Range(0f, 1f)] float placementNoise = 0.3f;

        AiBuildOption _plan;
        float _timer;
        int _failedPlacements;

        public event Action<Building> Built;

        public Team Team => team;
        public BuildingDefinition Planned => _plan?.definition;

        void Start()
        {
            _timer = Random.Range(thinkInterval.x, thinkInterval.y);
        }

        void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = Random.Range(thinkInterval.x, thinkInterval.y);
            Think();
        }

        /// <summary>Bir karar adımı: plan yoksa seç, para yetiyorsa yer bul ve kur.</summary>
        public void Think()
        {
            if (!TryGetHeadquarters(team, out Building home)) return; // kale yoksa maç bitmiştir

            if (_plan == null) _plan = ChooseNext();
            if (_plan == null || _plan.definition == null) return;

            // Para yetmiyorsa biriktir; ucuz şeylere kaçıp asıl planı unutmasın
            if (wallet != null && !wallet.CanAfford(team, _plan.definition.cost)) return;

            if (TryFindSpot(_plan, home, out Vector2 position))
            {
                if (wallet != null && !wallet.TrySpend(team, _plan.definition.cost)) return;
                Building building = BuildPlacement.Spawn(_plan.definition, team, position, terrain);
                _plan = null;
                _failedPlacements = 0;
                Built?.Invoke(building);
            }
            else if (++_failedPlacements >= 3)
            {
                // Bu yapıya uygun yer yok; başka bir şey seç
                _plan = null;
                _failedPlacements = 0;
            }
        }

        AiBuildOption ChooseNext()
        {
            // Açılış: listedeki sırayla, her biri openingCount'a ulaşana kadar
            foreach (AiBuildOption option in options)
            {
                if (option.definition != null && Count(option.definition) < option.openingCount) return option;
            }

            // Sonra ağırlıklı rastgele; çok olandan daha az seçilir
            float total = 0f;
            foreach (AiBuildOption option in options) total += Weight(option);
            if (total <= 0f) return null;

            float pick = Random.value * total;
            foreach (AiBuildOption option in options)
            {
                pick -= Weight(option);
                if (pick <= 0f) return option;
            }
            return null;
        }

        float Weight(AiBuildOption option)
        {
            if (option.definition == null || option.maxCount <= 0) return 0f;
            int count = Count(option.definition);
            if (count >= option.maxCount) return 0f;
            return option.weight * (1f - (float)count / option.maxCount);
        }

        int Count(BuildingDefinition definition)
        {
            int count = 0;
            foreach (Building building in Building.All)
            {
                if (building.Team == team && building.Definition == definition) count++;
            }
            return count;
        }

        bool TryFindSpot(AiBuildOption option, Building home, out Vector2 best)
        {
            best = default;
            if (terrain == null || terrain.Grid == null) return false;

            // Etki alanının yatay sınırları: kendi yapılarının çemberleri
            float minX = float.MaxValue, maxX = float.MinValue;
            foreach (Building building in Building.All)
            {
                if (building.Team != team) continue;
                minX = Mathf.Min(minX, building.Center.x - building.InfluenceRadius);
                maxX = Mathf.Max(maxX, building.Center.x + building.InfluenceRadius);
            }
            Rect bounds = terrain.WorldBounds;
            minX = Mathf.Max(minX, bounds.xMin + 0.5f);
            maxX = Mathf.Min(maxX, bounds.xMax - 0.5f);
            if (minX >= maxX) return false;

            // Cephe yönü: rakibin kalesine doğru
            float front = TryGetHeadquarters(Opponent(team), out Building enemy)
                ? Mathf.Sign(enemy.Center.x - home.Center.x)
                : Mathf.Sign(bounds.center.x - home.Center.x);
            float reach = Mathf.Max(1f, Mathf.Max(Mathf.Abs(maxX - home.Center.x), Mathf.Abs(minX - home.Center.x)));

            float bestScore = float.MinValue;
            bool found = false;
            for (int i = 0; i < placementSamples; i++)
            {
                float x = Random.Range(minX, maxX);
                if (!terrain.TryGetSurfaceY(x, out float surfaceY)) continue;

                Vector2 probe = new Vector2(x, surfaceY + 0.5f);
                if (!BuildPlacement.TryFind(option.definition, team, probe, terrain, influence,
                        3f, maxSlopeDrop, out Vector2 position, out _)) continue;

                float frontness = Mathf.Clamp((x - home.Center.x) * front / reach, -1f, 1f);
                float score = option.frontBias * frontness + Random.value * placementNoise;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = position;
                    found = true;
                }
            }
            return found;
        }

        static Team Opponent(Team t) => t == Team.Left ? Team.Right : Team.Left;

        static bool TryGetHeadquarters(Team t, out Building headquarters)
        {
            foreach (Building building in Building.All)
            {
                if (building.Team == t && building.Definition != null && building.Definition.isHeadquarters)
                {
                    headquarters = building;
                    return true;
                }
            }
            headquarters = null;
            return false;
        }
    }
}
