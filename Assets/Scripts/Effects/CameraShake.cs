using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Kamera sarsıntısı. Her olay bir "sarsıntı payı" ekler; pay zamanla söner.
    /// Sarsıntı payın karesiyle büyür: küçük vuruşlar hafif, büyük patlamalar sert hissedilir.
    /// Gerçek zamanla çalışır, maç sonundaki ağır çekimde de sarsar.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraShake : MonoBehaviour
    {
        [Tooltip("En sert sarsıntıda kameranın kayması (birim).")]
        [SerializeField, Min(0f)] float maxOffset = 0.35f;

        [Tooltip("En sert sarsıntıda kameranın dönmesi (derece).")]
        [SerializeField, Min(0f)] float maxAngle = 1.2f;

        [Tooltip("Sarsıntının titreşim hızı.")]
        [SerializeField, Min(0f)] float frequency = 22f;

        [Tooltip("Sarsıntı payının saniyede sönme miktarı.")]
        [SerializeField, Min(0f)] float decay = 1.6f;

        static CameraShake s_main;

        Vector3 _basePosition;
        Quaternion _baseRotation;
        float _trauma;
        float _seed;

        /// <summary>Sahnedeki ana sarsıntı (ana kameradaki).</summary>
        public static CameraShake Main => s_main;

        /// <summary>Şu anki sarsıntı payı (0–1).</summary>
        public float Trauma => _trauma;

        /// <summary>Ana kamerayı sarsar: 0–1 arası pay ekler.</summary>
        public static void Shake(float amount)
        {
            if (s_main != null) s_main.AddTrauma(amount);
        }

        public void AddTrauma(float amount)
        {
            // Ayarlardan ekran sarsıntısı kapatılabilir
            if (!CannonDeepSea.Meta.SaveSystem.Data.screenShake) return;
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        void Awake()
        {
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
            _seed = Random.value * 100f;
        }

        void OnEnable()
        {
            if (s_main == null) s_main = this;
        }

        void OnDisable()
        {
            if (s_main == this) s_main = null;
            transform.localPosition = _basePosition;
            transform.localRotation = _baseRotation;
        }

        void LateUpdate()
        {
            if (_trauma <= 0f) return;

            _trauma = Mathf.Max(0f, _trauma - decay * Time.unscaledDeltaTime);
            if (_trauma <= 0f)
            {
                transform.localPosition = _basePosition;
                transform.localRotation = _baseRotation;
                return;
            }

            float shake = _trauma * _trauma;
            float t = Time.unscaledTime * frequency;
            float x = (Mathf.PerlinNoise(_seed, t) * 2f - 1f) * maxOffset * shake;
            float y = (Mathf.PerlinNoise(_seed + 7.3f, t) * 2f - 1f) * maxOffset * shake;
            float angle = (Mathf.PerlinNoise(_seed + 13.1f, t) * 2f - 1f) * maxAngle * shake;

            transform.localPosition = _basePosition + new Vector3(x, y, 0f);
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
