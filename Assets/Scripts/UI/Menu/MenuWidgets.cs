using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CannonDeepSea.UI.Menu
{
    /// <summary>Menü panellerinin şablondan kopya üretirken kullandığı küçük yardımcılar.</summary>
    public static class MenuWidgets
    {
        public static T Clone<T>(T template) where T : Component
        {
            T copy = Object.Instantiate(template, template.transform.parent);
            copy.gameObject.SetActive(true);
            return copy;
        }

        public static void ClearClones(Transform parent, GameObject template)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (child != template) Object.Destroy(child);
            }
        }

        public static void SetText(Component root, string child, string value)
        {
            Transform t = root.transform.Find(child);
            if (t != null && t.TryGetComponent(out Text text)) text.text = value;
        }

        public static void SetColor(Component root, string child, Color color)
        {
            Transform t = root.transform.Find(child);
            if (t != null && t.TryGetComponent(out Graphic g)) g.color = color;
        }

        public static void SetActive(Component root, string child, bool active)
        {
            Transform t = root.transform.Find(child);
            if (t != null) t.gameObject.SetActive(active);
        }

        public static void OnClick(Button button, UnityAction action)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
            button.onClick.AddListener(CannonDeepSea.Audio.AudioManager.PlayClick);
        }
    }
}
