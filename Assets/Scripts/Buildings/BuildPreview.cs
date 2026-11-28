using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// İnşa önizlemesi: yapının konacağı yerde kendi çiziminin yarı saydam bir hayaleti ve denizaltıdan inen kılavuz çizgi.
    /// Kurulabiliyorsa yeşile, kurulamıyorsa kırmızıya çalar. Çizimi olmayan yapıda kutu gösterilir.
    /// </summary>
    public sealed class BuildPreview : MonoBehaviour
    {
        [SerializeField] SpriteRenderer ghost;
        [SerializeField] LineRenderer guide;
        [SerializeField] Color validColor = new Color(0.45f, 1f, 0.6f, 0.45f);
        [SerializeField] Color invalidColor = new Color(1f, 0.35f, 0.35f, 0.45f);
        [Tooltip("Yapının çizimi gösterilirken saydamlığı ve renge ne kadar çalacağı.")]
        [SerializeField, Range(0f, 1f)] float artAlpha = 0.62f;
        [SerializeField, Range(0f, 1f)] float artTint = 0.55f;

        Sprite _box;

        void Awake()
        {
            if (ghost != null) _box = ghost.sprite;
        }

        public void Show(BuildingDefinition definition, Vector2 position, bool hasGround, bool valid, Vector2 origin)
        {
            bool visible = definition != null && hasGround;
            if (ghost != null) ghost.enabled = visible;
            if (guide != null) guide.enabled = visible;
            if (!visible) return;

            Color color = valid ? validColor : invalidColor;

            if (ghost != null)
            {
                ghost.transform.rotation = Quaternion.identity;
                if (definition.icon != null)
                {
                    // Yapının kendi çizimi, gerçek boyutunda; pivotu taban ortası
                    ghost.sprite = definition.icon;
                    ghost.transform.position = position;
                    ghost.transform.localScale = Vector3.one;
                    Color c = Color.Lerp(Color.white, color, artTint);
                    c.a = artAlpha;
                    ghost.color = c;
                }
                else
                {
                    ghost.sprite = _box;
                    ghost.transform.position = position + new Vector2(0f, definition.size.y * 0.5f);
                    ghost.transform.localScale = new Vector3(definition.size.x, definition.size.y, 1f);
                    ghost.color = color;
                }
            }

            if (guide != null)
            {
                guide.positionCount = 2;
                guide.SetPosition(0, origin);
                guide.SetPosition(1, position + new Vector2(0f, definition.size.y));
                guide.startColor = color;
                guide.endColor = new Color(color.r, color.g, color.b, 0.1f);
            }
        }

        /// <summary>Önizlemeyi gizler (örneğin denizaltıyı yapay zeka sürüyorsa).</summary>
        public void Hide()
        {
            if (ghost != null) ghost.enabled = false;
            if (guide != null) guide.enabled = false;
        }
    }
}
