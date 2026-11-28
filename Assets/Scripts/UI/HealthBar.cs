using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Yapının üstündeki küçük can çubuğu. Can tamken gizlenir; azaldıkça yeşilden kırmızıya döner.
    /// Hasar alınınca dolgu hızla iner; arkasında açık renkli bir "hasar izi" bir an kalıp yavaşça erir,
    /// böylece ne kadar can gittiği görülür. Onarımda dolgu yumuşakça yükselir.
    /// Onarılamayan kalıcı hasar, çubuğun sağ ucunda koyu bir bölüm olarak kalır.
    /// </summary>
    public sealed class HealthBar : MonoBehaviour
    {
        [SerializeField] Health health;
        [SerializeField] SpriteRenderer background;
        [SerializeField] SpriteRenderer fill;
        [Tooltip("Dolgunun arkasında kalan hasar izi (isteğe bağlı).")]
        [SerializeField] SpriteRenderer chip;
        [Tooltip("Kalıcı hasar: çubuğun sağ ucundaki koyu bölüm (isteğe bağlı).")]
        [SerializeField] SpriteRenderer scar;
        [SerializeField] Color fullColor = new Color(0.45f, 1f, 0.55f, 1f);
        [SerializeField] Color lowColor = new Color(1f, 0.35f, 0.3f, 1f);
        [SerializeField] bool hideWhenFull = true;

        [Header("Hareket")]
        [Tooltip("Dolgunun yeni değere yetişme hızı.")]
        [SerializeField, Min(0.1f)] float fillSpeed = 12f;
        [Tooltip("Hasar izinin erimeye başlamadan önce beklediği süre (sn).")]
        [SerializeField, Min(0f)] float chipDelay = 0.35f;
        [Tooltip("Hasar izinin saniyede eridiği miktar (çubuğun oranı).")]
        [SerializeField, Min(0.01f)] float chipSpeed = 0.9f;

        Vector3 _fillScale;
        float _fillX;
        float _shown = 1f;
        float _chipValue = 1f;
        float _chipWait;

        /// <summary>Çubukta şu an görünen can oranı (animasyonlu).</summary>
        public float Shown => _shown;

        /// <summary>Hasar izinin gösterdiği oran.</summary>
        public float ChipValue => _chipValue;

        void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
            if (fill != null)
            {
                _fillScale = fill.transform.localScale;
                _fillX = fill.transform.localPosition.x;
            }
        }

        void Start()
        {
            _shown = _chipValue = health != null ? health.Normalized : 1f;
        }

        void LateUpdate()
        {
            if (fill == null) return;

            float target = health != null ? health.Normalized : 1f;
            float dt = Time.deltaTime;

            if (target < _shown - 0.0005f) _chipWait = chipDelay; // yeni hasar: iz biraz beklesin

            _shown = Mathf.Lerp(_shown, target, 1f - Mathf.Exp(-fillSpeed * dt));
            if (Mathf.Abs(_shown - target) < 0.002f) _shown = target;

            if (_chipValue < _shown) _chipValue = _shown;
            else if (_chipWait > 0f) _chipWait -= dt;
            else _chipValue = Mathf.MoveTowards(_chipValue, _shown, chipSpeed * dt);

            bool show = !hideWhenFull || target < 0.999f || _chipValue < 0.999f;
            fill.enabled = show;
            if (background != null) background.enabled = show;
            if (chip != null) chip.enabled = show && _chipValue > _shown + 0.001f;

            // Soldan sağa dolan çubuk
            Place(fill.transform, _shown);
            if (chip != null) Place(chip.transform, _chipValue);
            if (scar != null)
            {
                float scarValue = health != null ? health.ScarNormalized : 0f;
                scar.enabled = show && scarValue > 0.002f;
                if (scar.enabled) PlaceFromRight(scar.transform, scarValue);
            }
            fill.color = Color.Lerp(lowColor, fullColor, _shown);

            // Yapı eğilse de çubuk düz dursun
            transform.rotation = Quaternion.identity;
        }

        void PlaceFromRight(Transform bar, float value)
        {
            bar.localScale = new Vector3(_fillScale.x * value, _fillScale.y, 1f);
            bar.localPosition = new Vector3(_fillX + (1f - value) * _fillScale.x * 0.5f, bar.localPosition.y, 0f);
        }

        void Place(Transform bar, float value)
        {
            bar.localScale = new Vector3(_fillScale.x * value, _fillScale.y, 1f);
            bar.localPosition = new Vector3(_fillX - (1f - value) * _fillScale.x * 0.5f, bar.localPosition.y, 0f);
        }
    }
}
