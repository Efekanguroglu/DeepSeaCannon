using CannonDeepSea.Submarine;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>Arayüzde denizaltı görünümü önizlemesi: denizaltı çiziminin katmanlarını görünümün renkleriyle boyar.</summary>
    public sealed class SkinPreview : MonoBehaviour
    {
        [SerializeField] Image outline;
        [SerializeField] Image hull;
        [SerializeField] Image hullLight;
        [SerializeField] Image tower;
        [SerializeField] Image periscope;
        [SerializeField] Image portholeRim;
        [SerializeField] Image porthole;
        [SerializeField] Image propeller;

        public void Apply(SubmarineSkin skin)
        {
            if (skin == null) return;
            Paint(outline, skin.outline);
            Paint(hull, skin.hull);
            Paint(hullLight, skin.hullLight);
            Paint(tower, skin.tower);
            Paint(periscope, skin.periscope);
            Paint(portholeRim, skin.portholeRim);
            Paint(porthole, skin.porthole);
            Paint(propeller, skin.propeller);
        }

        static void Paint(Image image, Color color)
        {
            if (image != null) image.color = color;
        }
    }
}
