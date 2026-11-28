using CannonDeepSea.Core;
using CannonDeepSea.Economy;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Buildings
{
    /// <summary>
    /// Bir yapının nereye kurulabileceğinin ortak kuralları.
    /// Oyuncunun denizaltısı da rakip yapay zeka da aynı kuralı kullanır; kimse hile yapamaz.
    /// </summary>
    public static class BuildPlacement
    {
        public const float DefaultMaxDepth = 12f;
        public const float DefaultMaxSlopeDrop = 0.35f;

        /// <summary>
        /// probe noktasının altındaki zemine yapı kurulabilir mi?
        /// position: yapının taban ortası; hasGround: altta zemin bulundu mu (önizleme için).
        /// Para kontrolü burada yapılmaz, onu çağıran taraf yapar.
        /// </summary>
        public static bool TryFind(
            BuildingDefinition definition, Team team, Vector2 probe,
            DestructibleTerrain terrain, InfluenceMap influence,
            float maxDepth, float maxSlopeDrop,
            out Vector2 position, out bool hasGround)
        {
            position = probe;
            hasGround = false;

            if (definition == null || definition.prefab == null || terrain == null) return false;
            if (definition.floating) return TryFindFloating(definition, team, probe, terrain, influence, out position, out hasGround);
            if (!terrain.TryGetGroundBelow(probe, maxDepth, out float groundY)) return false;

            hasGround = true;
            position = new Vector2(probe.x, groundY);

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

            // Şamandıra gibi yapılar: erişiminde boşta bir inci taşı olmalı
            if (definition.stoneReach > 0f && OreStone.FindFree(position, definition.stoneReach, null) == null) return false;

            return true;
        }

        /// <summary>Yüzen yapı: denizaltının biraz altındaki suya kurulur. Zemine ve başka yapıya değmemeli, etki alanında olmalı.</summary>
        static bool TryFindFloating(BuildingDefinition definition, Team team, Vector2 probe,
            DestructibleTerrain terrain, InfluenceMap influence, out Vector2 position, out bool hasGround)
        {
            Vector2 size = definition.size;
            Vector2 center = probe + Vector2.down * (0.55f + size.y * 0.5f);
            position = center - new Vector2(0f, size.y * 0.5f);
            hasGround = true;

            if (influence != null && !influence.Contains(team, center)) return false;
            // Gövde ve çevresi suda olmalı (zemine gömülmesin, yere oturmasın)
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector2 edge = center + new Vector2(Mathf.Cos(a) * (size.x * 0.5f + 0.15f), Mathf.Sin(a) * (size.y * 0.5f + 0.15f));
                if (terrain.IsSolidAt(edge)) return false;
            }
            if (terrain.IsSolidAt(center)) return false;
            if (Physics2D.OverlapBox(center, size * 0.95f, 0f, PhysicsLayers.BuildingMask) != null) return false;
            Rect bounds = terrain.WorldBounds;
            return center.y < bounds.yMax - 1f;
        }

        /// <summary>Yapıyı verilen noktaya kurar ve takımına bağlar.</summary>
        public static Building Spawn(BuildingDefinition definition, Team team, Vector2 position, DestructibleTerrain terrain)
        {
            Building building = Object.Instantiate(definition.prefab, position, Quaternion.identity);
            building.Initialize(definition, team, terrain);
            return building;
        }
    }
}
