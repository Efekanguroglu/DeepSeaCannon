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
        public IReadOnlyList<BuildingDefinition> Slots => slots;
        public int SelectedSlot => _selected;
        public BuildingDefinition Selected => slots.Count > 0 ? slots[Mathf.Clamp(_selected, 0, slots.Count - 1)] : null;

        void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

            if (playerControlled)
            {
                int slot = KeyboardInput.SlotPressedThisFrame;
                if (slot >= 0) Select(slot);
            }

            bool valid = TryGetPlacement(out Vector2 position, out bool hasGround);
            if (preview != null) preview.Show(Selected, position, hasGround, valid, transform.position);

            if (playerControlled && KeyboardInput.BuildPressedThisFrame) TryBuild();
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

            Building building = Instantiate(definition.prefab, position, Quaternion.identity);
            building.Initialize(definition, team, terrain);
            _cooldownTimer = cooldown;
            Built?.Invoke(building);
            return true;
        }

        /// <summary>Yapının konacağı yeri bulur. hasGround: altta zemin var mı; dönüş: kurulabilir mi.</summary>
        public bool TryGetPlacement(out Vector2 position, out bool hasGround)
        {
            position = transform.position;
            hasGround = false;

            BuildingDefinition definition = Selected;
            if (definition == null || definition.prefab == null || terrain == null) return false;
            if (!terrain.TryGetGroundBelow(transform.position, maxBuildDepth, out float groundY)) return false;

            hasGround = true;
            position = new Vector2(transform.position.x, groundY);

            // Takımın etki alanında mı?
            if (influence != null && !influence.Contains(team, position)) return false;

            // Zemin yeterince düz mü: tabanın iki ucunun altında, en fazla maxSlopeDrop kadar aşağıda zemin olmalı
            float half = definition.size.x * 0.4f;
            if (!terrain.IsSolidAt(position + new Vector2(-half, -maxSlopeDrop)) ||
                !terrain.IsSolidAt(position + new Vector2(half, -maxSlopeDrop))) return false;

            // Yapının gövdesi zemine ya da başka bir yapıya girmesin
            Vector2 center = position + new Vector2(0f, definition.size.y * 0.5f + 0.02f);
            if (terrain.IsSolidAt(center)) return false;
            if (Physics2D.OverlapBox(center, definition.size * 0.92f, 0f, PhysicsLayers.BuildingMask) != null) return false;

            // Yeterli inci var mı?
            return CanAfford(definition);
        }
    }
}
