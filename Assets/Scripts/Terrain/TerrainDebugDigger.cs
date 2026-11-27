using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.TerrainSystem
{
    /// <summary>
    /// Test aracı: sol tık zemini oyar, sağ tık imlecin olduğu yere test topu bırakır.
    /// Gerçek oyunda bu işi mermiler DestructibleTerrain.Carve ile yapacak.
    /// </summary>
    public sealed class TerrainDebugDigger : MonoBehaviour
    {
        [SerializeField] DestructibleTerrain terrain;
        [SerializeField] Camera viewCamera;
        [SerializeField, Min(0.05f)] float digRadius = 0.6f;
        [SerializeField] Rigidbody2D testBallPrefab;

        void Update()
        {
            if (terrain == null) return;

            if (PointerInput.PrimaryPressedThisFrame)
                terrain.Carve(PointerInput.WorldPosition(viewCamera), digRadius);

            if (PointerInput.SecondaryPressedThisFrame && testBallPrefab != null)
                Instantiate(testBallPrefab, PointerInput.WorldPosition(viewCamera), Quaternion.identity);
        }
    }
}
