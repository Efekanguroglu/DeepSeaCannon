using CannonDeepSea.Core;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Geniş haritalarda kamera taşıyıcısı: denizaltıyı yumuşakça izler, fare yönüne biraz önden bakar
    /// ve görüntüyü harita sınırlarının içinde tutar. Kamera bu nesnenin çocuğudur; sarsıntı (CameraShake)
    /// kameranın yerel konumunda çalıştığı için ikisi birbirini bozmaz.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Camera view;
        [SerializeField] DestructibleTerrain terrain;
        [Tooltip("Hedefe yetişme süresi (sn): küçükse sıkı, büyükse yumuşak.")]
        [SerializeField, Min(0.01f)] float smoothTime = 0.35f;
        [Tooltip("Fare yönünde önden bakma (birim).")]
        [SerializeField, Min(0f)] float lookAhead = 3f;
        [Tooltip("Haritanın dışına bu kadar taşabilir (birim).")]
        [SerializeField, Min(0f)] float edgeSlack = 0.5f;

        [Header("Yakınlaştırma (Ctrl + tekerlek)")]
        [SerializeField, Min(2f)] float minSize = 5f;
        [Tooltip("Tekerleğin bir çentiğinde boyut oranı.")]
        [SerializeField, Range(0.02f, 0.5f)] float zoomStep = 0.12f;
        [SerializeField, Min(0.01f)] float zoomSmooth = 0.12f;

        Vector3 _velocity;
        float _targetSize = -1f;
        float _sizeVelocity;

        /// <summary>Bütün haritayı gösteren en büyük ortografik boyut.</summary>
        float MaxSize
        {
            get
            {
                if (terrain == null || terrain.Grid == null || view == null) return 12f;
                Rect r = terrain.WorldBounds;
                return Mathf.Max(r.height * 0.5f, r.width * 0.5f / Mathf.Max(0.1f, view.aspect)) + 0.5f;
            }
        }

        public Transform Target { get => target; set => target = value; }

        void Start()
        {
            if (view == null) view = GetComponentInChildren<Camera>();
            if (target != null) transform.position = Clamp(target.position);
        }

        void LateUpdate()
        {
            if (target == null || view == null) return;
            Zoom();
            Vector3 goal = target.position;

            // Fare ekranın kenarına yaklaştıkça kamera o yöne kayar
            Vector2 screen = PointerInput.ScreenPosition;
            var offset = new Vector2(screen.x / Mathf.Max(1f, Screen.width) - 0.5f, screen.y / Mathf.Max(1f, Screen.height) - 0.5f) * 2f;
            goal += (Vector3)(Vector2.ClampMagnitude(offset, 1f) * lookAhead);

            Vector3 next = Vector3.SmoothDamp(transform.position, Clamp(goal), ref _velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            transform.position = new Vector3(next.x, next.y, 0f);
        }

        // Ctrl (Mac'te Cmd de) basılıyken fare tekerleği yaklaşır / uzaklaşır; en uzakta bütün harita görünür
        void Zoom()
        {
            if (_targetSize < 0f) _targetSize = view.orthographicSize;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            bool modifier = keyboard != null && (keyboard.ctrlKey.isPressed || keyboard.leftCommandKey.isPressed || keyboard.rightCommandKey.isPressed);
            if (mouse != null && modifier)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    _targetSize *= Mathf.Pow(1f + zoomStep, -Mathf.Sign(scroll) * Mathf.Clamp(Mathf.Abs(scroll) / 120f, 0.3f, 3f));
            }
            _targetSize = Mathf.Clamp(_targetSize, minSize, Mathf.Max(minSize, MaxSize));
            view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, _targetSize, ref _sizeVelocity, zoomSmooth, Mathf.Infinity, Time.unscaledDeltaTime);
        }

        Vector3 Clamp(Vector3 p)
        {
            if (terrain == null || terrain.Grid == null || view == null) return new Vector3(p.x, p.y, 0f);
            Rect r = terrain.WorldBounds;
            float h = view.orthographicSize, w = h * view.aspect;
            float x = r.width <= 2f * w ? r.center.x : Mathf.Clamp(p.x, r.xMin + w - edgeSlack, r.xMax - w + edgeSlack);
            float y = r.height <= 2f * h ? r.center.y : Mathf.Clamp(p.y, r.yMin + h - edgeSlack, r.yMax - h + edgeSlack);
            return new Vector3(x, y, 0f);
        }
    }
}
