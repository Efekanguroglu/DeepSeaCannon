using System.Collections.Generic;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.EnvironmentSystem
{
    /// <summary>
    /// Haritadaki canlıları kurar: birkaç balık sürüsü ve gezen denizanaları.
    /// Sönen denizanasının yerine bir süre sonra yenisi gelir. Harita değişince canlılar baştan dağıtılır.
    /// </summary>
    public sealed class SeaLife : MonoBehaviour
    {
        [SerializeField] FishSchool schoolPrefab;
        [SerializeField] Color[] schoolTints = { new Color(1f, 0.86f, 0.5f, 1f), new Color(0.62f, 0.95f, 1f, 1f), new Color(1f, 0.68f, 0.64f, 1f) };
        [SerializeField, Range(0, 8)] int schools = 3;
        [SerializeField] Jellyfish jellyfishPrefab;
        [SerializeField, Range(0, 8)] int jellyfish = 2;
        [SerializeField, Min(1f)] float respawnDelay = 14f;
        [Tooltip("Denizanaları haritanın orta bölümünde doğar (0–1 arası genişlik oranı).")]
        [SerializeField] Vector2 jellyBand = new Vector2(0.3f, 0.7f);

        readonly List<Jellyfish> _jellies = new List<Jellyfish>();
        readonly List<GameObject> _spawned = new List<GameObject>();
        DestructibleTerrain _terrain;
        float _respawnTimer;

        void Start()
        {
            _terrain = FindAnyObjectByType<DestructibleTerrain>();
            if (_terrain != null) _terrain.Rebuilt += Populate;
            Populate();
        }

        void OnDestroy()
        {
            if (_terrain != null) _terrain.Rebuilt -= Populate;
        }

        void Populate()
        {
            foreach (GameObject go in _spawned) if (go != null) Destroy(go);
            _spawned.Clear();
            _jellies.Clear();

            for (int i = 0; i < schools && schoolPrefab != null; i++)
            {
                FishSchool school = Instantiate(schoolPrefab, RandomWaterPoint(0.15f, 0.85f), Quaternion.identity, transform);
                school.name = "Balık Sürüsü " + (i + 1);
                school.SetTint(schoolTints.Length > 0 ? schoolTints[i % schoolTints.Length] : Color.white);
                _spawned.Add(school.gameObject);
            }
            for (int i = 0; i < jellyfish; i++) SpawnJelly();
        }

        void Update()
        {
            _jellies.RemoveAll(j => j == null || !j.IsAlive);
            if (_jellies.Count >= jellyfish || jellyfishPrefab == null) return;
            _respawnTimer += Time.deltaTime;
            if (_respawnTimer < respawnDelay) return;
            _respawnTimer = 0f;
            SpawnJelly();
        }

        void SpawnJelly()
        {
            if (jellyfishPrefab == null) return;
            Jellyfish jelly = Instantiate(jellyfishPrefab, RandomWaterPoint(jellyBand.x, jellyBand.y), Quaternion.identity, transform);
            _jellies.Add(jelly);
            _spawned.Add(jelly.gameObject);
        }

        Vector3 RandomWaterPoint(float minX, float maxX)
        {
            Rect bounds = _terrain != null ? _terrain.WorldBounds : new Rect(0f, 0f, 32f, 18f);
            float x = Mathf.Lerp(bounds.xMin, bounds.xMax, Random.Range(minX, maxX));
            float floor = bounds.yMin + 2f;
            if (_terrain != null && _terrain.TryGetSurfaceY(x, out float surface)) floor = surface + 1.5f;
            float y = Random.Range(floor, Mathf.Max(floor + 0.5f, bounds.yMax - 3f));
            return new Vector3(x, y, 0f);
        }
    }
}
