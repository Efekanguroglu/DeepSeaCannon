using CannonDeepSea.Core;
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

            return true;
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
