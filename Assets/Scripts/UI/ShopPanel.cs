using System.Collections.Generic;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Levels;
using CannonDeepSea.Submarine;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>
    /// Bay Yengeç'in dükkânı. Denizaltı kendi Cephanelik'inin üstündeyken C ile açılır.
    /// Her silah için bir satır: çizim, ad, açıklama, seviye ve tek bir düğme (Aç / Güçlendir).
    /// Açıkken nişan ve inşa durur; maç akmaya devam eder. Denizaltı uzaklaşırsa dükkân kapanır.
    /// </summary>
    public sealed class ShopPanel : MonoBehaviour
    {
        [Tooltip("Oyuncunun denizaltısındaki Cephanelik ziyareti.")]
        [SerializeField] ArmoryVisitor visitor;
        [SerializeField] GameObject panel;
        [Tooltip("Gizli şablon satır: Simge (Image), Ad, Bilgi, Seviye (Text), Düğme (Button > Etiket Text).")]
        [SerializeField] RectTransform rowTemplate;
        [SerializeField] Text speech;
        [SerializeField] Text pearls;
        [Tooltip("Bay Yengeç'in portresi; satışta zıplar.")]
        [SerializeField] RectTransform shopkeeper;

        static readonly string[] Greetings = { "Hoş geldin kaptan! Ne lazım?", "Taze silahlar, tuzlu fiyatlar!", "Kıskacımla yemin ederim, en iyisi burada." };
        static readonly string[] Thanks = { "İyi alışveriş! Bol patlamalar.", "Hah! Bunu sevecekler.", "Kıskaçlarım sana uğur getirsin." };

        sealed class Row
        {
            public WeaponDefinition Weapon;
            public Text Level;
            public Button Button;
            public Text Label;
            public Image Icon;
        }

        readonly List<Row> _rows = new List<Row>();
        MatchController _match;
        bool _open;
        float _hop = -1f;
        Vector2 _shopkeeperBase;

        public bool IsOpen => _open;

        void Awake()
        {
            // Şablon satır hiçbir durumda görünmesin
            if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
            if (panel != null) panel.SetActive(false);
        }

        void Start()
        {
            _match = FindAnyObjectByType<MatchController>();
            if (shopkeeper != null) _shopkeeperBase = shopkeeper.anchoredPosition;
            if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
            BuildRows();
            if (panel != null) panel.SetActive(false);
        }

        void OnDisable()
        {
            if (_open) UiFocus.Captured = false;
            _open = false;
        }

        // Hazırlık destesinde olmayan silahlar dükkânda listelenmez
        bool InDeck(WeaponDefinition weapon)
        {
            var builder = visitor != null ? visitor.GetComponent<CannonDeepSea.Buildings.BuildController>() : null;
            if (builder == null || weapon.building == null) return true;
            foreach (var d in builder.Slots) if (d == weapon.building) return true;
            return false;
        }

        void BuildRows()
        {
            if (Arsenal.Instance == null || rowTemplate == null) return;
            foreach (WeaponDefinition weapon in Arsenal.Instance.Weapons)
            {
                if (weapon == null || !InDeck(weapon)) continue;
                RectTransform rect = Instantiate(rowTemplate, rowTemplate.parent);
                rect.gameObject.name = "Satır " + weapon.displayName;
                rect.gameObject.SetActive(true);

                var row = new Row
                {
                    Weapon = weapon,
                    Icon = rect.Find("Simge").GetComponent<Image>(),
                    Level = rect.Find("Seviye").GetComponent<Text>(),
                    Button = rect.Find("Düğme").GetComponent<Button>(),
                    Label = rect.Find("Düğme/Etiket").GetComponent<Text>()
                };
                rect.Find("Ad").GetComponent<Text>().text = weapon.displayName;
                rect.Find("Bilgi").GetComponent<Text>().text = weapon.description;
                Sprite icon = weapon.icon != null ? weapon.icon : (weapon.building != null ? weapon.building.icon : null);
                row.Icon.sprite = icon;
                row.Icon.preserveAspect = true;
                row.Icon.enabled = icon != null;
                WeaponDefinition captured = weapon;
                row.Button.onClick.AddListener(() => Buy(captured));
                _rows.Add(row);
            }
        }

        void Update()
        {
            bool playing = _match == null || _match.State == MatchController.MatchState.Playing;
            bool atArmory = visitor != null && visitor.Current != null && playing;

            if (!_open)
            {
                if (atArmory && KeyboardInput.ArmoryPressedThisFrame) Open();
            }
            else if (!atArmory || KeyboardInput.ArmoryPressedThisFrame || KeyboardInput.CancelPressedThisFrame)
            {
                Close();
            }

            if (_open) Refresh();
            AnimateShopkeeper();
        }

        void Open()
        {
            _open = true;
            UiFocus.Captured = true;
            if (panel != null) panel.SetActive(true);
            if (speech != null) speech.text = Greetings[Random.Range(0, Greetings.Length)];
            Refresh();
        }

        void Close()
        {
            _open = false;
            UiFocus.Captured = false;
            if (panel != null) panel.SetActive(false);
        }

        void Buy(WeaponDefinition weapon)
        {
            if (visitor == null) return;
            if (visitor.TryBuy(weapon))
            {
                if (speech != null) speech.text = Thanks[Random.Range(0, Thanks.Length)];
                _hop = 0f;
            }
            else if (speech != null) speech.text = "İncin yetmiyor kaptan. Çiftliklere bak!";
        }

        void Refresh()
        {
            Arsenal arsenal = Arsenal.Instance;
            if (arsenal == null || visitor == null) return;
            Team team = visitor.Team;
            if (pearls != null && arsenal.Wallet != null) pearls.text = arsenal.Wallet.Get(team) + " inci";

            foreach (Row row in _rows)
            {
                int level = arsenal.Level(team, row.Weapon);
                int cost = arsenal.NextCost(team, row.Weapon);
                row.Level.text = level == 0 ? "KİLİTLİ" : "SEVİYE " + level + " / " + row.Weapon.MaxLevel;
                row.Label.text = cost < 0 ? "EN ÜST" : (level == 0 ? "AÇ  " : "GÜÇLENDİR  ") + cost;
                row.Button.interactable = cost >= 0 && (arsenal.Wallet == null || arsenal.Wallet.CanAfford(team, cost));
                row.Icon.color = level == 0 ? new Color(0.55f, 0.6f, 0.7f, 0.8f) : Color.white;
            }
        }

        void AnimateShopkeeper()
        {
            if (shopkeeper == null) return;
            float idle = Mathf.Sin(Time.unscaledTime * 2.4f) * 4f;
            float hop = 0f;
            if (_hop >= 0f)
            {
                _hop += Time.unscaledDeltaTime / 0.45f;
                hop = Mathf.Sin(Mathf.PI * Mathf.Clamp01(_hop)) * 26f;
                if (_hop >= 1f) _hop = -1f;
            }
            shopkeeper.anchoredPosition = _shopkeeperBase + new Vector2(0f, idle + hop);
        }
    }
}
