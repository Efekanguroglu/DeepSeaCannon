using System.Collections.Generic;
using CannonDeepSea.Levels;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Economy
{
    /// <summary>
    /// Haritaya inci taşlarını yerleştirir: toprağın içine, iki tarafa ayna simetrik (adil başlangıç).
    /// Ortaya yakın taşlar daha zengindir; cepheye uzanan taraf ödüllendirilir.
    /// Yerleşim harita adından türeyen tohumla yapılır: aynı harita her seferinde aynı taşları verir.
    /// </summary>
    public sealed class StoneField : MonoBehaviour
    {
        [SerializeField] DestructibleTerrain terrain;
        [SerializeField] MapLoader loader;
        [SerializeField] OreStone stonePrefab;

        [Header("Yerleşim")]
        [Tooltip("Her tarafa konacak taş sayısı.")]
        [SerializeField, Range(0, 8)] int stonesPerSide = 3;
        [Tooltip("Taşların zemin yüzeyinin ne kadar altında olacağı (birim).")]
        [SerializeField] Vector2 depth = new Vector2(1.0f, 2.4f);
        [Tooltip("Harita kenarından bırakılacak boşluk (birim).")]
        [SerializeField, Min(0f)] float edgeMargin = 2.2f;
        [Tooltip("Haritanın ortasından bırakılacak boşluk (birim).")]
        [SerializeField, Min(0f)] float centerMargin = 1.0f;
        [Tooltip("Aynı taraftaki iki taş arasındaki en az uzaklık (birim).")]
        [SerializeField, Min(0.5f)] float spacing = 2.4f;

        [Header("İnci")]
        [Tooltip("Kenardaki ve ortadaki taşın incisi.")]
        [SerializeField] Vector2 pearls = new Vector2(40f, 80f);

        readonly List<OreStone> _spawned = new List<OreStone>();

        public IReadOnlyList<OreStone> Stones => _spawned;

        void Start()
        {
            if (loader != null) loader.Loaded += OnMapLoaded;
            if (terrain != null) terrain.Changed += HandleTerrainChanged;
            Generate();
        }

        void OnDestroy()
        {
            if (loader != null) loader.Loaded -= OnMapLoaded;
            if (terrain != null) terrain.Changed -= HandleTerrainChanged;
        }

        // Patlama taşın toprağını oyduysa taş suda asılı kalmaz, dağılır
        void HandleTerrainChanged(RectInt cells)
        {
            for (int i = _spawned.Count - 1; i >= 0; i--)
            {
                OreStone stone = _spawned[i];
                if (stone == null) { _spawned.RemoveAt(i); continue; }
                if (!terrain.IsSolidAt(stone.transform.position)) stone.Shatter();
            }
        }

        void OnMapLoaded(MapData map) => Generate();

        public void Generate()
        {
            Clear();
            if (terrain == null || terrain.Grid == null || stonePrefab == null) return;

            Rect bounds = terrain.WorldBounds;
            float center = bounds.center.x;
            float minOffset = centerMargin;
            float maxOffset = bounds.width * 0.5f - edgeMargin;
            if (maxOffset <= minOffset) return;

            var random = new System.Random(Seed());
            var offsets = new List<float>();
            for (int attempt = 0; attempt < 300 && offsets.Count < stonesPerSide; attempt++)
            {
                float offset = Mathf.Lerp(minOffset, maxOffset, (float)random.NextDouble());
                float d = Mathf.Lerp(depth.x, depth.y, (float)random.NextDouble());

                bool crowded = false;
                foreach (float other in offsets)
                {
                    if (Mathf.Abs(other - offset) < spacing) { crowded = true; break; }
                }
                if (crowded) continue;
                if (!TryPoint(center - offset, d, out Vector2 left) || !TryPoint(center + offset, d, out Vector2 right)) continue;

                offsets.Add(offset);
                float closeness = 1f - Mathf.InverseLerp(minOffset, maxOffset, offset);
                float amount = Mathf.Round(Mathf.Lerp(pearls.x, pearls.y, closeness));
                Spawn(left, amount, false);
                Spawn(right, amount, true);
            }
        }

        int Seed()
        {
            string key = loader != null && loader.Current != null ? loader.Current.name : "Harita";
            int hash = 17;
            foreach (char ch in key) hash = hash * 31 + ch;
            return hash;
        }

        // Taşın çevresi tamamen toprak olmalı
        bool TryPoint(float x, float d, out Vector2 point)
        {
            point = default;
            if (!terrain.TryGetSurfaceY(x, out float surface)) return false;
            point = new Vector2(x, surface - d);
            if (!terrain.IsSolidAt(point)) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                if (!terrain.IsSolidAt(point + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f)) return false;
            }
            return true;
        }

        void Spawn(Vector2 point, float amount, bool mirrored)
        {
            OreStone stone = Instantiate(stonePrefab, new Vector3(point.x, point.y, 0f), Quaternion.identity, transform);
            stone.name = "İnci Taşı";
            // Büyüklü küçüklü: inci miktarına göre ve biraz da rastgele; hafif eğik oturur
            float size = Mathf.Lerp(0.7f, 1.55f, Mathf.InverseLerp(pearls.x, pearls.y, amount)) * Random.Range(0.85f, 1.15f);
            stone.transform.localScale = new Vector3(mirrored ? -size : size, size, 1f);
            stone.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-18f, 18f));
            stone.Setup(amount);
            _spawned.Add(stone);
        }

        void Clear()
        {
            foreach (OreStone stone in _spawned)
            {
                if (stone != null) Destroy(stone.gameObject);
            }
            _spawned.Clear();
        }
    }
}
