using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.AI
{
    /// <summary>Yapay zekanın sık sorduğu sorular: kalesi nerede, rakibi kim, cephe hangi yönde?</summary>
    public static class AiQueries
    {
        /// <summary>En yakın, kalesi ayakta düşman takım; yoksa takımın kendisi.</summary>
        public static Team Opponent(Team team)
        {
            TryGetHeadquarters(team, out Building home);
            Vector2 from = home != null ? home.Center : Vector2.zero;
            Team best = team;
            float bestDistance = float.MaxValue;
            foreach (Building building in Building.All)
            {
                if (building.Team == team || building.Definition == null || !building.Definition.isHeadquarters) continue;
                float d = (building.Center - from).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = building.Team; }
            }
            return best;
        }

        public static bool TryGetHeadquarters(Team team, out Building headquarters)
        {
            foreach (Building building in Building.All)
            {
                if (building.Team == team && building.Definition != null && building.Definition.isHeadquarters)
                {
                    headquarters = building;
                    return true;
                }
            }
            headquarters = null;
            return false;
        }

        /// <summary>Rakip kaleye doğru yön: +1 sağa, -1 sola.</summary>
        public static float FrontDirection(Team team, Building home)
        {
            if (home != null && TryGetHeadquarters(Opponent(team), out Building enemy))
                return enemy.Center.x >= home.Center.x ? 1f : -1f;
            return team == Team.Left ? 1f : -1f;
        }
    }
}
