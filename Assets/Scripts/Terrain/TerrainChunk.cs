using System.Collections.Generic;
using UnityEngine;

namespace CannonDeepSea.TerrainSystem
{
    /// <summary>
    /// Zeminin bir parçasının fizik şekli. Katı hücreleri birleştirip
    /// olabildiğince az dikdörtgenle PolygonCollider2D'ye yazar.
    /// </summary>
    [RequireComponent(typeof(PolygonCollider2D))]
    public sealed class TerrainChunk : MonoBehaviour
    {
        [SerializeField, HideInInspector] RectInt cells;

        PolygonCollider2D _collider;
        readonly List<RectInt> _rects = new List<RectInt>();
        Dictionary<long, int> _openRuns = new Dictionary<long, int>();
        Dictionary<long, int> _nextRuns = new Dictionary<long, int>();
        readonly Vector2[] _path = new Vector2[4];

        public RectInt Cells => cells;

        public void Setup(RectInt cellArea) => cells = cellArea;

        public void Rebuild(TerrainGrid grid, float cellSize)
        {
            if (_collider == null) _collider = GetComponent<PolygonCollider2D>();
            BuildRects(grid);

            _collider.pathCount = _rects.Count;
            for (int i = 0; i < _rects.Count; i++)
            {
                RectInt r = _rects[i];
                float x0 = r.xMin * cellSize, x1 = r.xMax * cellSize;
                float y0 = r.yMin * cellSize, y1 = r.yMax * cellSize;
                _path[0] = new Vector2(x0, y0);
                _path[1] = new Vector2(x1, y0);
                _path[2] = new Vector2(x1, y1);
                _path[3] = new Vector2(x0, y1);
                _collider.SetPath(i, _path);
            }
        }

        // Her satırdaki dolu aralıkları bulur. Alt satırda aynı aralık varsa
        // yeni dikdörtgen açmak yerine alttakini bir satır uzatır.
        void BuildRects(TerrainGrid grid)
        {
            _rects.Clear();
            _openRuns.Clear();

            for (int y = cells.yMin; y < cells.yMax; y++)
            {
                _nextRuns.Clear();
                int x = cells.xMin;
                while (x < cells.xMax)
                {
                    if (!grid.IsSolid(x, y)) { x++; continue; }

                    int start = x;
                    while (x < cells.xMax && grid.IsSolid(x, y)) x++;

                    long key = ((long)start << 32) | (uint)x;
                    if (_openRuns.TryGetValue(key, out int index))
                    {
                        RectInt r = _rects[index];
                        r.height += 1;
                        _rects[index] = r;
                        _nextRuns[key] = index;
                    }
                    else
                    {
                        _rects.Add(new RectInt(start, y, x - start, 1));
                        _nextRuns[key] = _rects.Count - 1;
                    }
                }

                (_openRuns, _nextRuns) = (_nextRuns, _openRuns);
            }
        }
    }
}
