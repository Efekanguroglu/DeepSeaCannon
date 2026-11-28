using CannonDeepSea.AI;
using CannonDeepSea.Core;
using CannonDeepSea.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Maç öncesi zorluk seçimi: Kolay / Normal / Zor / Çok Zor. Tıklayarak ya da 1–4 tuşlarıyla seçilir.
    /// Seçim kaydedilir; bir sonraki maçta son seçim öne çıkar. Ana menü gelince oraya taşınacak.
    /// </summary>
    public sealed class DifficultyPanel : MonoBehaviour
    {
        [SerializeField] AiDifficultySet difficulties;
        [SerializeField] AiCaptain opponent;
        [SerializeField] MatchController match;

        [Header("Görünüm")]
        [Tooltip("Her seviye için kopyalanan düğme. İçinde Tus, Ad ve Aciklama adlı yazılar olmalı.")]
        [SerializeField] Button optionTemplate;
        [SerializeField] Color optionColor = new Color(0.10f, 0.17f, 0.32f, 0.95f);
        [SerializeField] Color lastChoiceColor = new Color(0.15f, 0.40f, 0.60f, 1f);

        bool _chosen;

        void Start()
        {
            if (difficulties == null || optionTemplate == null) return;

            int last = Mathf.Clamp(GameSettings.DifficultyIndex, 0, Mathf.Max(0, difficulties.Count - 1));
            for (int i = 0; i < difficulties.Count; i++)
            {
                AiDifficulty level = difficulties.Get(i);
                Button button = Instantiate(optionTemplate, optionTemplate.transform.parent);
                button.name = level.displayName;
                button.gameObject.SetActive(true);

                SetText(button.transform, "Tus", (i + 1).ToString());
                SetText(button.transform, "Ad", level.displayName);
                SetText(button.transform, "Aciklama", level.description);
                Paint(button, i == last ? lastChoiceColor : optionColor);

                int index = i;
                button.onClick.AddListener(() => Choose(index));
            }
            optionTemplate.gameObject.SetActive(false);
        }

        void Update()
        {
            int key = KeyboardInput.SlotPressedThisFrame;
            if (difficulties != null && key >= 0 && key < difficulties.Count) Choose(key);
        }

        /// <summary>Bir seviye seçer, kaydeder, rakibe uygular ve maçı başlatır.</summary>
        public void Choose(int index)
        {
            if (_chosen || difficulties == null) return;
            _chosen = true;

            GameSettings.DifficultyIndex = index;
            // Bütün rakip kaptanlar (beş kişilik maçta dördü) aynı zorlukta oynar
            foreach (AiCaptain captain in FindObjectsByType<AiCaptain>())
                captain.SetDifficulty(difficulties.Get(index));
            if (opponent != null && !opponent.isActiveAndEnabled) opponent.SetDifficulty(difficulties.Get(index));

            if (match != null) match.BeginMatch();
            else gameObject.SetActive(false);
        }

        static void SetText(Transform root, string child, string value)
        {
            Transform t = root.Find(child);
            if (t != null && t.TryGetComponent(out Text text)) text.text = value;
        }

        // Düğmenin rengi: üstüne gelince açılır, basınca koyulaşır
        static void Paint(Button button, Color color)
        {
            if (button.targetGraphic != null) button.targetGraphic.color = Color.white;
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.25f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.25f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }
    }
}
