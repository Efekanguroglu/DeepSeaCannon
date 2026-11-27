using UnityEngine;

namespace CannonDeepSea.TerrainSystem
{
    /// <summary>
    /// Zeminin görüntüsü. Düzenleme modunda harita sprite'ını olduğu gibi gösterir;
    /// oyun başlayınca oyulabilen bir kopyaya geçer. Orijinal harita dosyası hiç değişmez.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TerrainView : MonoBehaviour
    {
        SpriteRenderer _spriteRenderer;
        Texture2D _runtimeTexture;
        Sprite _runtimeSprite;
        TerrainGrid _grid;

        public void Bind(TerrainGrid grid, float cellSize)
        {
            _grid = grid;
            _spriteRenderer = GetComponent<SpriteRenderer>();
            ReleaseRuntimeAssets();

            // linear: harita renk değil veri taşır, sRGB dönüşümü olmamalı
            _runtimeTexture = new Texture2D(grid.Width, grid.Height, TextureFormat.RGBA32, false, true)
            {
                name = "Terrain (runtime)",
                filterMode = FilterMode.Bilinear, // yumuşak kenar: boyalı shader eşiği bundan hesaplar
                wrapMode = TextureWrapMode.Clamp
            };
            _runtimeTexture.SetPixels32(grid.Pixels);
            _runtimeTexture.Apply(false, false);

            // Pivot sol alt köşe: harita sprite'ının import ayarıyla aynı, böylece konum kaymaz.
            _runtimeSprite = Sprite.Create(
                _runtimeTexture,
                new Rect(0, 0, grid.Width, grid.Height),
                Vector2.zero,
                1f / cellSize,
                0,
                SpriteMeshType.FullRect);
            _runtimeSprite.name = "Terrain (runtime)";
            _spriteRenderer.sprite = _runtimeSprite;
        }

        /// <summary>Veri değişince görüntüyü günceller.</summary>
        public void Refresh()
        {
            if (_runtimeTexture == null || _grid == null) return;
            _runtimeTexture.SetPixels32(_grid.Pixels);
            _runtimeTexture.Apply(false, false);
        }

        void OnDestroy() => ReleaseRuntimeAssets();

        void ReleaseRuntimeAssets()
        {
            if (_runtimeSprite != null) Destroy(_runtimeSprite);
            if (_runtimeTexture != null) Destroy(_runtimeTexture);
            _runtimeSprite = null;
            _runtimeTexture = null;
        }
    }
}
