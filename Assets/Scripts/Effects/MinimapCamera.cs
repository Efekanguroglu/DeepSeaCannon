using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>Mini harita kamerası: bütün haritayı görecek şekilde kendini ortalar ve ölçekler.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MinimapCamera : MonoBehaviour
    {
        [SerializeField] DestructibleTerrain terrain;
        [Tooltip("Haritanın çevresinde bırakılan pay (birim).")]
        [SerializeField, Min(0f)] float margin = 0.5f;

        Camera _camera;

        void Start() => Fit();

        void LateUpdate()
        {
            if (Time.frameCount % 30 == 0) Fit();
        }

        void Fit()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (terrain == null || terrain.Grid == null) return;
            Rect r = terrain.WorldBounds;
            transform.position = new Vector3(r.center.x, r.center.y, -20f);
            float byHeight = r.height * 0.5f + margin;
            float byWidth = (r.width * 0.5f + margin) / Mathf.Max(0.1f, _camera.aspect);
            _camera.orthographicSize = Mathf.Max(byHeight, byWidth);
        }
    }
}
