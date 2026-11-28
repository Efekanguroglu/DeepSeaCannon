using CannonDeepSea.Meta;
using UnityEngine;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>Ana menüdeki büyük denizaltı önizlemesi seçili görünümü gösterir (mağazada değişince güncellenir).</summary>
    [RequireComponent(typeof(SkinPreview))]
    public sealed class MainMenuSkin : MonoBehaviour
    {
        [SerializeField] GameCatalog catalog;

        void OnEnable()
        {
            SaveSystem.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => SaveSystem.Changed -= Refresh;

        void Refresh()
        {
            if (catalog != null) GetComponent<SkinPreview>().Apply(catalog.SelectedSkin);
        }
    }
}
