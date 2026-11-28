using System;
using System.Collections.Generic;
using CannonDeepSea.Combat;
using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Denizaltının inşa yeteneği: seçili yapıyı denizaltının tam altındaki zemine kurar.
    /// Kurulabilmesi için yer takımın etki alanında, düz ve boş olmalı.
    /// TryBuild() herkese açıktır; rakip yapay zeka da aynı yolu kullanacak.
    /// </summary>
    public sealed class BuildController : MonoBehaviour
    {
        [SerializeField] Team team = Team.Left;
        [SerializeField] DestructibleTerrain terrain;
        [SerializeField] InfluenceMap influence;
        [SerializeField] TeamWallet wallet;
        [SerializeField] BuildPreview preview;
        [SerializeField] List<BuildingDefinition> slots = new List<BuildingDefinition>();
        [SerializeField] bool playerControlled = true;

        [Tooltip("Denizaltının en fazla bu kadar altındaki zemine inşa edilebilir (birim).")]
        [SerializeField, Min(0.5f)] float maxBuildDepth = 12f;

        [Tooltip("Eğimli zeminde tabanın bir ucu en fazla bu kadar boşlukta kalabilir (birim).")]
        [SerializeField, Min(0.05f)] float maxSlopeDrop = 0.35f;

        [Tooltip("İki inşa arası bekleme (sn).")]
        [SerializeField, Min(0f)] float cooldown = 0.35f;

        int _selected;
        float _cooldownTimer;

        public event Action<int> SelectionChanged;
        public event Action<Building> Built;

        /// <summary>Herhangi bir denizaltı bir yapı kurunca (ses ve efektler için).</summary>
        public static event Action<Building> AnyBuilt;

        public Team Team => team;
        public bool PlayerControlled { get => playerControlled; set => playerControlled = value; }

        /// <summary>Denizaltı başka bir işle meşgulken (onarım) inşa kapalıdır; onarım bileşeni ayarlar.</summary>
        public bool Locked { get; set; }

        /// <summary>Sayı tuşunun hangi yuvayı seçeceği (alt çubuk kategoriye göre ayarlar). Boşsa tuş = yuva sırası.</summary>
        public System.Func<int, int> SlotKeyMap { get; set; }

        CannonDeepSea.Submarine.SubmarineController _sub;
        bool SubStunned => (_sub != null ? _sub : (_sub = GetComponent<CannonDeepSea.Submarine.SubmarineController>())) != null && _sub.IsStunned;
        public IReadOnlyList<BuildingDefinition> Slots => slots;
        public int SelectedSlot => _selected;
        public BuildingDefinition Selected => slots.Count > 0 ? slots[Mathf.Clamp(_selected, 0, slots.Count - 1)] : null;

void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

            // Yapay zekanın denizaltısında önizleme gösterilmez; o TryBuild()'i doğrudan çağırır
            if (!playerControlled)
            {
                if (preview != null) preview.Hide();
                return;
            }

            int slot = KeyboardInput.SlotPressedThisFrame;
            if (slot >= 0) Select(SlotKeyMap != null ? SlotKeyMap(slot) : slot);

            if (Locked || UiFocus.Captured || SubStunned)
            {
                if (preview != null) preview.Hide();
                return;
            }

            bool valid = TryGetPlacement(out Vector2 position, out bool hasGround);
            if (preview != null) preview.Show(Selected, position, hasGround, valid, transform.position);

            if (KeyboardInput.BuildPressedThisFrame) TryBuild();
        }

        public TeamWallet Wallet => wallet;

        public bool CanAfford(BuildingDefinition definition) =>
            definition != null && IsAvailable(definition) && (wallet == null || wallet.CanAfford(team, definition.cost));

        /// <summary>Yapı şu an kurulabilir türde mi: silah kulesiyse silahı açılmış, tekse henüz kurulmamış olmalı.</summary>
        public bool IsAvailable(BuildingDefinition definition)
        {
            if (definition == null) return false;
            if (Arsenal.Instance != null && !Arsenal.Instance.CanBuild(team, definition)) return false;
            if (definition.unique)
            {
                foreach (Building building in Building.All)
                {
                    if (building.Team == team && building.Definition == definition) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Kurulabilecek yapıları desteyle sınırlar (Hazırlık ekranı). Sıra mevcut yuvaların sırasıdır;
        /// destede olup yuvalarda olmayanlar sona eklenir.
        /// </summary>
        public void UseSlots(IReadOnlyCollection<BuildingDefinition> deck)
        {
            if (deck == null || deck.Count == 0) return;
            var kept = new List<BuildingDefinition>();
            foreach (BuildingDefinition d in slots) if (d != null && Contains(deck, d)) kept.Add(d);
            foreach (BuildingDefinition d in deck) if (d != null && !kept.Contains(d)) kept.Add(d);
            if (kept.Count == 0) return;
            slots = kept;
            _selected = 0;
            SelectionChanged?.Invoke(_selected);
        }

        static bool Contains(IReadOnlyCollection<BuildingDefinition> list, BuildingDefinition d)
        {
            foreach (BuildingDefinition x in list) if (x == d) return true;
            return false;
        }

        public void Select(int index)
        {
            if (index < 0 || index >= slots.Count || index == _selected) return;
            _selected = index;
            SelectionChanged?.Invoke(_selected);
        }

        /// <summary>Seçili yapıyı denizaltının altına kurmayı dener.</summary>
public bool TryBuild()
        {
            if (Locked || SubStunned || _cooldownTimer > 0f || !TryGetPlacement(out Vector2 position, out _)) return false;

            BuildingDefinition definition = Selected;
            if (wallet != null && !wallet.TrySpend(team, definition.cost)) return false;

            Building building = BuildPlacement.Spawn(definition, team, position, terrain);
            _cooldownTimer = cooldown;
            Built?.Invoke(building);
            AnyBuilt?.Invoke(building);
            return true;
        }

        /// <summary>Yapının konacağı yeri bulur. hasGround: altta zemin var mı; dönüş: kurulabilir mi.</summary>
public bool TryGetPlacement(out Vector2 position, out bool hasGround)
        {
            bool fits = BuildPlacement.TryFind(Selected, team, transform.position, terrain, influence,
                maxBuildDepth, maxSlopeDrop, out position, out hasGround);
            return fits && CanAfford(Selected);
        }
    }
}
