using CannonDeepSea.Buildings;
using CannonDeepSea.TerrainSystem;
using UnityEngine;

namespace CannonDeepSea.Effects
{
    /// <summary>
    /// Yapı kurulunca altındaki boşluğu zeminin kendisiyle doldurur (DestructibleTerrain.FillUnder):
    /// yamaçta yapının altına toprak yığılır, renk ve doku zeminle birebir aynıdır, patlamayla da oyulur.
    /// Yüzen yapılarda çalışmaz. Bütün yapılara kendiliğinden eklenir.
    /// </summary>
    public sealed class GroundSkirt : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            BuildController.AnyBuilt -= Attach;
            BuildController.AnyBuilt += Attach;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            AttachAll();
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => AttachAll();

        static void AttachAll()
        {
            foreach (Building b in Object.FindObjectsByType<Building>()) Attach(b);
        }

        static void Attach(Building building)
        {
            if (building == null || building.GetComponent<GroundSkirt>() != null) return;
            if (building.Definition != null && building.Definition.floating) return;
            building.gameObject.AddComponent<GroundSkirt>();
        }

        System.Collections.IEnumerator Start()
        {
            // Yapı yerine otursun (SnapToGround) diye bir an bekle
            yield return new WaitForSeconds(0.25f);
            var terrain = FindAnyObjectByType<DestructibleTerrain>();
            var building = GetComponent<Building>();
            if (terrain == null || building == null) yield break;
            float half = (building.Definition != null ? building.Definition.size.x : 1f) * 0.5f;
            Vector2 p = transform.position;
            terrain.FillUnder(p.x - half * 0.9f, p.x + half * 0.9f, p.y + 0.02f, 0.5f + half * 0.4f);
        }
    }
}
