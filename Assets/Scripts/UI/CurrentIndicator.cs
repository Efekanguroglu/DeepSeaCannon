using CannonDeepSea.EnvironmentSystem;
using UnityEngine;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Akıntı simgesi: ekranın sağ üst köşesinde, dalgıç işaretlerindeki gibi dalgalı bir ok.
    /// Okun yönü akıntının yönü; uzunluğu ve rengi şiddeti gösterir. Akıntı yokken düz dalga çizilir.
    /// Kamera hareket etse de köşede kalır.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class CurrentIndicator : MonoBehaviour
    {
        [SerializeField] WaterCurrent current;
        [SerializeField] Camera viewCamera;

        [Header("Konum")]
        [Tooltip("Ekranın sağ üst köşesinden uzaklık (birim).")]
        [SerializeField] Vector2 cornerOffset = new Vector2(-1.1f, -1.0f);

        [Header("Dalga oku")]
        [SerializeField, Min(0.1f)] float minLength = 0.55f;
        [SerializeField, Min(0.1f)] float maxLength = 1.15f;
        [SerializeField, Min(0f)] float amplitude = 0.09f;
        [SerializeField, Min(0.5f)] float waves = 2f;
        [SerializeField, Min(0f)] float headSize = 0.2f;
        [SerializeField, Range(8, 64)] int segments = 28;
        [SerializeField] Color calmColor = new Color(0.85f, 0.95f, 1f, 0.7f);
        [SerializeField] Color strongColor = new Color(0.35f, 1f, 0.9f, 1f);

        LineRenderer _line;
        Vector3[] _points;

        void Awake() => Init();

        void Init()
        {
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = false;
            _points = new Vector3[segments + 5];
        }

        void LateUpdate()
        {
            if (_line == null || _points == null || _points.Length != segments + 5) Init();
            FollowCorner();
            DrawWave();
        }

        void FollowCorner()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null) return;
            Vector3 corner = viewCamera.ViewportToWorldPoint(new Vector3(1f, 1f, Mathf.Abs(viewCamera.transform.position.z)));
            transform.position = new Vector3(corner.x + cornerOffset.x, corner.y + cornerOffset.y, transform.position.z);
        }

        void DrawWave()
        {
            float strength = current != null ? current.Strength : 0f;
            float max = current != null ? Mathf.Max(current.MaxStrength, 0.01f) : 1f;
            float t = Mathf.Clamp01(Mathf.Abs(strength) / max);
            float dir = strength >= 0f ? 1f : -1f;
            bool calm = t < 0.08f;
            float length = calm ? minLength : Mathf.Lerp(minLength, maxLength, t);
            float amp = calm ? amplitude * 0.6f : amplitude;

            // Dalgalı gövde: kuyruktan uca
            int count = 0;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float x = (u - 0.5f) * length * dir;
                float y = Mathf.Sin(u * waves * Mathf.PI * 2f) * amp;
                _points[count++] = new Vector3(x, y, 0f);
            }

            // Ok başı (akıntı varsa)
            if (!calm)
            {
                Vector3 tip = _points[count - 1];
                Vector3 back = (_points[count - 3] - tip).normalized;
                Vector3 side = new Vector3(-back.y, back.x, 0f);
                _points[count++] = tip + (back + side * 0.7f) * headSize;
                _points[count++] = tip;
                _points[count++] = tip + (back - side * 0.7f) * headSize;
            }

            _line.positionCount = count;
            _line.SetPositions(_points);

            Color c = Color.Lerp(calmColor, strongColor, t);
            _line.startColor = c;
            _line.endColor = c;
        }
    }
}
