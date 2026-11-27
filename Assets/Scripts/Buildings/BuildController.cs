using System;
using System.Collections.Generic;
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

        public Team Team => team;
        public bool PlayerControlled { get => playerControlled; set => playerControlled = value; }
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
            if (slot >= 0) Select(slot);

            bool valid = TryGetPlacement(out Vector2 position, out bool hasGround);
            if (preview != null) preview.Show(Selected, position, hasGround, valid, transform.position);

            if (KeyboardInput.BuildPressedThisFrame) TryBuild();
        }

        public TeamWallet Wallet => wallet;

        public bool CanAfford(BuildingDefinition definition) =>
            definition != null && (wallet == null || wallet.CanAfford(team, definition.cost));

        public void Select(int index)
        {
            if (index < 0 || index >= slots.Count || index == _selected) return;
            _selected = index;
            SelectionChanged?.Invoke(_selected);
        }

        /// <summary>Seçili yapıyı denizaltının altına kurmayı dener.</summary>
public bool TryBuild()
        {
            if (_cooldownTimer > 0f || !TryGetPlacement(out Vector2 position, out _)) return false;

            BuildingDefinition definition = Selected;
            if (wallet != null && !wallet.TrySpend(team, definition.cost)) return false;

            Building building = BuildPlacement.Spawn(definition, team, position, terrain);
            _cooldownTimer = cooldown;
            Built?.Invoke(building);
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
