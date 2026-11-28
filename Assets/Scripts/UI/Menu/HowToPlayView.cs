using System;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>Nasıl oynanır: birkaç sayfalık kısa anlatım. Oklar ya da düğmelerle sayfa değişir.</summary>
    public sealed class HowToPlayView : MonoBehaviour
    {
        [Serializable]
        public struct Page
        {
            public string title;
            [TextArea(4, 12)] public string body;
            public Sprite picture;
        }

        [SerializeField] Page[] pages;
        [SerializeField] Text title;
        [SerializeField] Text body;
        [SerializeField] Image picture;
        [SerializeField] Text pageLabel;
        [SerializeField] Button previous;
        [SerializeField] Button next;

        int _index;

        void OnEnable()
        {
            _index = 0;
            if (previous != null) MenuWidgets.OnClick(previous, () => Show(_index - 1));
            if (next != null) MenuWidgets.OnClick(next, () => Show(_index + 1));
            Show(0);
            CannonDeepSea.Meta.SaveSystem.Data.seenHowToPlay = true;
            CannonDeepSea.Meta.SaveSystem.Save();
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k == null) return;
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Show(_index + 1);
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Show(_index - 1);
#endif
        }

        void Show(int index)
        {
            if (pages == null || pages.Length == 0) return;
            _index = Mathf.Clamp(index, 0, pages.Length - 1);
            Page p = pages[_index];
            if (title != null) title.text = p.title;
            if (body != null) body.text = p.body;
            if (picture != null)
            {
                picture.sprite = p.picture;
                picture.enabled = p.picture != null;
            }
            if (pageLabel != null) pageLabel.text = (_index + 1) + " / " + pages.Length;
            if (previous != null) previous.interactable = _index > 0;
            if (next != null) next.interactable = _index < pages.Length - 1;
        }
    }
}
