using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Yapının üstündeki küçük can çubuğu. Can tamken gizlenir; azaldıkça yeşilden kırmızıya döner.
    /// </summary>
    public sealed class HealthBar : MonoBehaviour
    {
        [SerializeField] Health health;
        [SerializeField] SpriteRenderer background;
        [SerializeField] SpriteRenderer fill;
        [SerializeField] Color fullColor = new Color(0.45f, 1f, 0.55f, 1f);
        [SerializeField] Color lowColor = new Color(1f, 0.35f, 0.3f, 1f);
        [SerializeField] bool hideWhenFull = true;

        Vector3 _fillScale;
        float _fillX;

        void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
            if (fill != null)
            {
                _fillScale = fill.transform.localScale;
                _fillX = fill.transform.localPosition.x;
            }
        }

        void LateUpdate()
        {
            if (fill == null) return;

            float t = health != null ? health.Normalized : 1f;
            bool show = !hideWhenFull || t < 0.999f;
            fill.enabled = show;
            if (background != null) background.enabled = show;

            // Soldan sağa dolan çubuk
            fill.transform.localScale = new Vector3(_fillScale.x * t, _fillScale.y, 1f);
            fill.transform.localPosition = new Vector3(_fillX - (1f - t) * _fillScale.x * 0.5f, fill.transform.localPosition.y, 0f);
            fill.color = Color.Lerp(lowColor, fullColor, t);

            // Yapı eğilse de çubuk düz dursun
            transform.rotation = Quaternion.identity;
        }
    }
}
