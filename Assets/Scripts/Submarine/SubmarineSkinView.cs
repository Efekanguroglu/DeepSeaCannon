using UnityEngine;

namespace CannonDeepSea.Submarine
{
    /// <summary>Denizaltının görünümünü (skin) çizime uygular. Editörde de anında görünür.</summary>
    [ExecuteAlways]
    public sealed class SubmarineSkinView : MonoBehaviour
    {
        [SerializeField] SubmarineSkin skin;

        [Header("Parçalar")]
        [SerializeField] SpriteRenderer outline;
        [SerializeField] SpriteRenderer hull;
        [SerializeField] SpriteRenderer hullLight;
        [SerializeField] SpriteRenderer tower;
        [SerializeField] SpriteRenderer periscope;
        [SerializeField] SpriteRenderer portholeRim;
        [SerializeField] SpriteRenderer porthole;
        [SerializeField] SpriteRenderer propeller;

        public SubmarineSkin Skin
        {
            get => skin;
            set
            {
                skin = value;
                Apply();
            }
        }

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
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

        static void Paint(SpriteRenderer renderer, Color color)
        {
            if (renderer != null) renderer.color = color;
        }
    }
}
