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
    /// Rakibin inşaat planlayıcısı: sıradaki yapıyı seçer, incisi yetene kadar biriktirir ve
    /// etki alanında oyuncuyla aynı kurallara uyan bir yer bulur. Kurmayı kaptan yapar:
    /// denizaltıyı o yerin üstüne götürüp oyuncunun da kullandığı TryBuild() ile.
    /// </summary>
    public sealed class AiBuilder : MonoBehaviour
    {
        [SerializeField] Team team = Team.Right;
        [SerializeField] DestructibleTerrain terrain;
        [SerializeField] InfluenceMap influence;
        [SerializeField] TeamWallet wallet;
        [Tooltip("Kaptan çalışınca kendi seçtiği zorluğu buraya verir.")]
        [SerializeField] AiDifficulty difficulty;
        [SerializeField] List<AiBuildOption> options = new List<AiBuildOption>();

        [Header("Yer seçimi")]
        [Tooltip("Her yer aramasında denenecek rastgele nokta sayısı.")]
        [SerializeField, Range(4, 64)] int placementSamples = 24;
        [SerializeField, Min(0.05f)] float maxSlopeDrop = BuildPlacement.DefaultMaxSlopeDrop;
        [Tooltip("Yer seçimindeki rastgelelik. Büyürse yapıların cephe/arka tercihi zayıflar.")]
        [SerializeField, Range(0f, 1f)] float placementNoise = 0.3f;
        [Tooltip("Harita kenarına bu kadar yakın yer seçmez; denizaltı oraya ulaşamaz (birim).")]
        [SerializeField, Min(0f)] float edgeMargin = 1.2f;

        AiBuildOption _plan;
        Vector2 _spot;
        bool _hasSpot;
        int _failures;
        float _pause;

        /// <summary>Kaptan bir siparişi kurduğunda.</summary>
        public event Action<Building> Built;

        public Team Team => team;
        public BuildingDefinition Planned => _plan?.definition;

        public void SetDifficulty(AiDifficulty value) => difficulty = value;

        /// <summary>Yalnız destedeki yapıları kurar (rakibin stratejisi).</summary>
        public void Restrict(ICollection<BuildingDefinition> deck)
        {
            if (deck == null || deck.Count == 0) return;
            var kept = options.FindAll(o => o.definition != null && deck.Contains(o.definition));
            if (kept.Count > 0) options = kept;
        }

        public IEnumerable<BuildingDefinition> Options
        {
            get { foreach (AiBuildOption o in options) if (o.definition != null) yield return o.definition; }
        }

        void Start()
        {
            _pause = Random.Range(0.5f, 1.5f);
        }

        void Update()
        {
            if (_pause > 0f) _pause -= Time.deltaTime;
        }

        /// <summary>
        /// Kaptan sorar: şimdi kurulacak bir şey var mı, nereye? Mola sürüyorsa, inci yetmiyorsa
        /// ya da uygun yer yoksa false. Yer, yapının taban ortasıdır.
        /// </summary>
        public bool TryGetOrder(out BuildingDefinition definition, out Vector2 spot)
        {
            definition = null;
            spot = default;
            if (_pause > 0f) return false;
            if (!AiQueries.TryGetHeadquarters(team, out Building home)) return false;

            if (_plan == null) _plan = ChooseNext();
            if (_plan == null || _plan.definition == null) return false;

            // İnci yetmiyorsa biriktir; ucuz şeylere kaçıp asıl planı unutmasın
            if (wallet != null && !wallet.CanAfford(team, _plan.definition.cost)) return false;

            if (_hasSpot && !Fits(_plan.definition, _spot)) _hasSpot = false;
            if (!_hasSpot)
            {
                _hasSpot = TryFindSpot(_plan, home, out _spot);
                if (!_hasSpot)
                {
                    CountFailure();
                    return false;
                }
            }

            definition = _plan.definition;
            spot = _spot;
            return true;
        }

        /// <summary>Kaptan bildirir: sipariş kuruldu. Kısa bir moladan sonra sıradakine geçer.</summary>
        public void OrderCompleted(Building building)
        {
            _plan = null;
            _hasSpot = false;
            _failures = 0;
            _pause = difficulty != null ? Random.Range(difficulty.buildPause.x, difficulty.buildPause.y) : 3f;
            Built?.Invoke(building);
        }

        /// <summary>Kaptan bildirir: bu yere kurulamadı. Başka yer arar; üç kez olmazsa başka yapı seçer.</summary>
        public void RejectSpot()
        {
            _hasSpot = false;
            CountFailure();
        }

        void CountFailure()
        {
            if (++_failures < 3) return;
            _plan = null;
            _failures = 0;
        }

        bool Fits(BuildingDefinition definition, Vector2 spot) =>
            BuildPlacement.TryFind(definition, team, spot + new Vector2(0f, 0.5f), terrain, influence,
                3f, maxSlopeDrop, out _, out _);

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
            if (CannonDeepSea.Combat.Arsenal.Instance != null && !CannonDeepSea.Combat.Arsenal.Instance.CanBuild(team, option.definition)) return 0f;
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
            minX = Mathf.Max(minX, bounds.xMin + edgeMargin);
            maxX = Mathf.Min(maxX, bounds.xMax - edgeMargin);
            if (minX >= maxX) return false;

            float front = AiQueries.FrontDirection(team, home);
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

                // Taş isteyen yapı (Şamandıra): taşa yakın yer daha iyi
                if (option.definition.stoneReach > 0f)
                {
                    OreStone stone = OreStone.FindFree(position, option.definition.stoneReach, null);
                    if (stone == null) continue;
                    score += 1f - Vector2.Distance(position, stone.transform.position) / option.definition.stoneReach;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = position;
                    found = true;
                }
            }
            return found;
        }
    }
}
