using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// İnşa önizlemesi: yapının konacağı yerde yarı saydam bir gölge ve denizaltıdan inen kılavuz çizgi.
    /// Kurulabiliyorsa yeşil, kurulamıyorsa kırmızı.
    /// </summary>
    public sealed class BuildPreview : MonoBehaviour
    {
        [SerializeField] SpriteRenderer ghost;
        [SerializeField] LineRenderer guide;
        [SerializeField] Color validColor = new Color(0.45f, 1f, 0.6f, 0.45f);
        [SerializeField] Color invalidColor = new Color(1f, 0.35f, 0.35f, 0.45f);

        public void Show(BuildingDefinition definition, Vector2 position, bool hasGround, bool valid, Vector2 origin)
        {
            bool visible = definition != null && hasGround;
            if (ghost != null) ghost.enabled = visible;
            if (guide != null) guide.enabled = visible;
            if (!visible) return;

            Color color = valid ? validColor : invalidColor;

            if (ghost != null)
            {
                ghost.transform.position = position + new Vector2(0f, definition.size.y * 0.5f);
                ghost.transform.rotation = Quaternion.identity;
                ghost.transform.localScale = new Vector3(definition.size.x, definition.size.y, 1f);
                ghost.color = color;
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
