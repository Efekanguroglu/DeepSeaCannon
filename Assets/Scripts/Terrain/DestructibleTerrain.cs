using System;
using System.Collections.Generic;
using UnityEngine;

namespace CannonDeepSea.TerrainSystem
{
    /// <summary>
    /// Yıkılabilir zeminin ana bileşeni. Haritayı okur, görüntüyü ve collider parçalarını yönetir.
    /// Diğer sistemler (mermiler, yapılar) zeminle yalnızca bu sınıf üzerinden konuşur.
    /// Not: Zemin nesnesi döndürülmemeli ve ölçeği (1,1,1) kalmalı.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TerrainView))]
    public sealed class DestructibleTerrain : MonoBehaviour
    {
        [SerializeField] TerrainSettings settings;

        [Tooltip("Harita: renkli, saydam alanları boş olan PNG. Read/Write açık olmalı (Sprites/Terrain klasörüne konan haritalarda otomatik).")]
        [SerializeField] Texture2D map;

        [SerializeField] Transform chunkRoot;

        readonly List<TerrainChunk> _chunks = new List<TerrainChunk>();
        TerrainView _view;
        int _chunksX;
        int _chunksY;

        /// <summary>Zemin oyulunca değişen hücre alanıyla tetiklenir. Yapılar düşme kontrolü için dinleyecek.</summary>
        public event Action<RectInt> Changed;

        /// <summary>Zemin baştan kurulunca tetiklenir (ör. harita değişince).</summary>
        public event Action Rebuilt;

        
public TerrainGrid Grid { get; private set; }
        public TerrainSettings Settings => settings;

        public Rect WorldBounds => Grid == null
            ? default
            : new Rect(transform.position, new Vector2(Grid.Width, Grid.Height) * settings.cellSize);

        void Awake()
        {
            Build();
        }

        /// <summary>Haritayı baştan okur ve tüm collider parçalarını yeniden kurar.</summary>
        [ContextMenu("Zemini Yeniden Kur")]
        public void Build()
        {
            if (!Validate()) return;

            Grid = TerrainGrid.FromTexture(map, settings.solidAlphaThreshold);

            if (Application.isPlaying)
            {
                _view = GetComponent<TerrainView>();
                _view.Bind(Grid, settings.cellSize);
            }

            EnsureChunks();
            foreach (TerrainChunk chunk in _chunks)
                chunk.Rebuild(Grid, settings.cellSize);

            Rebuilt?.Invoke();
        }

        /// <summary>Haritayı değiştirir. rebuild true ise zemin hemen yeniden kurulur.</summary>
        public void SetMap(Texture2D newMap, bool rebuild = true)
        {
            map = newMap;
            if (rebuild) Build();
        }

        /// <summary>
        /// Verilen noktadan aşağı doğru, en fazla maxDepth birim içindeki ilk zemin yüzeyini bulur.
        /// Nokta zeminin içindeyse false döner.
        /// </summary>
        public bool TryGetGroundBelow(Vector2 from, float maxDepth, out float surfaceY)
        {
            surfaceY = 0f;
            if (Grid == null) return false;

            Vector2 cell = WorldToCell(from);
            int x = Mathf.FloorToInt(cell.x);
            int startY = Mathf.FloorToInt(cell.y);
            int minY = Mathf.Max(0, Mathf.FloorToInt(cell.y - maxDepth / settings.cellSize));
            if (x < 0 || x >= Grid.Width || Grid.IsSolid(x, startY)) return false;

            for (int y = Mathf.Min(startY, Grid.Height - 1); y >= minY; y--)
            {
                if (!Grid.IsSolid(x, y)) continue;
                surfaceY = CellToWorld(new Vector2(x, y + 1)).y;
                return true;
            }
            return false;
        }

        /// <summary>Verilen x konumundaki en üst katı yüzeyin yüksekliğini bulur.</summary>
        public bool TryGetSurfaceY(float worldX, out float surfaceY)
        {
            surfaceY = 0f;
            if (Grid == null) return false;

            int x = Mathf.FloorToInt(WorldToCell(new Vector2(worldX, transform.position.y)).x);
            if (x < 0 || x >= Grid.Width) return false;

            for (int y = Grid.Height - 1; y >= 0; y--)
            {
                if (!Grid.IsSolid(x, y)) continue;
                surfaceY = CellToWorld(new Vector2(x, y + 1)).y;
                return true;
            }
            return false;
        }


        /// <summary>Dünya koordinatında bir daire oyar. Bir şey oyulduysa true döner.</summary>
        public bool Carve(Vector2 worldCenter, float worldRadius)
        {
            if (Grid == null) return false;

            RectInt changed = Grid.CarveCircle(
                WorldToCell(worldCenter),
                worldRadius / settings.cellSize,
                settings.tintCraterRim,
                settings.craterScorch,
                settings.craterRimWidth);

            if (changed.width == 0) return false;

            if (_view != null) _view.Refresh();
            RebuildChunks(changed);
            Changed?.Invoke(changed);
            return true;
        }

        /// <summary>
        /// Dünya koordinatında bir yapının altını zeminle doldurur: [left, right] arası, bottomY'den aşağı.
        /// Yapı ile yamaç arasında boşluk kalmaz; zemin kendi dokusuyla yapının altına yığılır.
        /// </summary>
        public bool FillUnder(float left, float right, float bottomY, float feather = 0.6f)
        {
            if (Grid == null) return false;
            Vector2 a = WorldToCell(new Vector2(left, bottomY));
            Vector2 b = WorldToCell(new Vector2(right, bottomY));
            int featherCells = Mathf.RoundToInt(feather / settings.cellSize);
            RectInt changed = Grid.FillMound(Mathf.FloorToInt(a.x), Mathf.CeilToInt(b.x), Mathf.FloorToInt(a.y) - 1,
                featherCells, 1.2f, Mathf.RoundToInt(4f / settings.cellSize));
            if (changed.width == 0) return false;
            if (_view != null) _view.Refresh();
            RebuildChunks(changed);
            Changed?.Invoke(changed);
            return true;
        }

        public bool IsSolidAt(Vector2 world)
        {
            if (Grid == null) return false;
            Vector2 cell = WorldToCell(world);
            return Grid.IsSolid(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
        }

        public Vector2 WorldToCell(Vector2 world) => (world - (Vector2)transform.position) / settings.cellSize;

        public Vector2 CellToWorld(Vector2 cell) => (Vector2)transform.position + cell * settings.cellSize;

        void EnsureChunks()
        {
            if (chunkRoot == null)
            {
                var root = new GameObject("Chunks");
                root.transform.SetParent(transform, false);
                chunkRoot = root.transform;
            }

            int size = settings.chunkSize;
            _chunksX = Mathf.CeilToInt(Grid.Width / (float)size);
            _chunksY = Mathf.CeilToInt(Grid.Height / (float)size);
            _chunks.Clear();

            for (int cy = 0; cy < _chunksY; cy++)
            {
                for (int cx = 0; cx < _chunksX; cx++)
                {
                    string chunkName = $"Chunk_{cx}_{cy}";
                    Transform t = chunkRoot.Find(chunkName);
                    if (t == null)
                    {
                        var go = new GameObject(chunkName, typeof(PolygonCollider2D), typeof(TerrainChunk));
                        go.layer = gameObject.layer;
                        t = go.transform;
                        t.SetParent(chunkRoot, false);
                    }

                    var chunk = t.GetComponent<TerrainChunk>();
                    int x = cx * size;
                    int y = cy * size;
                    chunk.Setup(new RectInt(x, y, Mathf.Min(size, Grid.Width - x), Mathf.Min(size, Grid.Height - y)));
                    _chunks.Add(chunk);
                }
            }
        }

        void RebuildChunks(RectInt area)
        {
            int size = settings.chunkSize;
            int cx0 = Mathf.Max(0, area.xMin / size);
            int cx1 = Mathf.Min(_chunksX - 1, (area.xMax - 1) / size);
            int cy0 = Mathf.Max(0, area.yMin / size);
            int cy1 = Mathf.Min(_chunksY - 1, (area.yMax - 1) / size);

            for (int cy = cy0; cy <= cy1; cy++)
                for (int cx = cx0; cx <= cx1; cx++)
                    _chunks[cy * _chunksX + cx].Rebuild(Grid, settings.cellSize);
        }

        bool Validate()
        {
            if (settings == null)
            {
                Debug.LogError("DestructibleTerrain: TerrainSettings atanmamış.", this);
                return false;
            }
            if (map == null)
            {
                Debug.LogError("DestructibleTerrain: Harita (map) atanmamış.", this);
                return false;
            }
            if (!map.isReadable)
            {
                Debug.LogError($"DestructibleTerrain: '{map.name}' okunabilir değil. Import ayarlarında Read/Write'ı aç.", this);
                return false;
            }
            return true;
        }
    }
}
