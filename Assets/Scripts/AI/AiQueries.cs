using CannonDeepSea.Buildings;
using CannonDeepSea.Core;

namespace CannonDeepSea.AI
{
    /// <summary>Yapay zekanın sık sorduğu sorular: kalesi nerede, rakibi kim, cephe hangi yönde?</summary>
    public static class AiQueries
    {
        public static Team Opponent(Team team) => team == Team.Left ? Team.Right : Team.Left;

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
