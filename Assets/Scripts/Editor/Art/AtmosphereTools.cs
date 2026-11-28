using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CannonDeepSea.EditorTools.Art
{
    /// <summary>
    /// Su altı atmosferi: hafif parıltı, kenar kararması, deniz rengine kayan gölgeler, ince film greni.
    /// Profil bir varlık olarak saklanır; sahnelere tek bir global Volume eklenir.
    /// </summary>
    public static class AtmosphereTools
    {
        public const string ProfilePath = "Assets/Data/Art/SuAltiAtmosferi.asset";
        const string VolumeName = "Su Altı Atmosferi";

        [MenuItem("Cannon DeepSea/Görsel/Su Altı Atmosferini Sahneye Ekle")]
        public static void AddToActiveScene()
        {
            Ensure(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        public static VolumeProfile LoadOrCreateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            var bloom = Get<Bloom>(profile);
            bloom.threshold.Override(0.78f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(0.78f, 0.97f, 1f));

            var vignette = Get<Vignette>(profile);
            vignette.color.Override(new Color(0.01f, 0.04f, 0.08f));
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.5f);

            var adjust = Get<ColorAdjustments>(profile);
            adjust.contrast.Override(8f);
            adjust.saturation.Override(-6f);
            adjust.colorFilter.Override(new Color(0.96f, 1f, 1f));

            var smh = Get<ShadowsMidtonesHighlights>(profile);
            smh.shadows.Override(new Vector4(0.92f, 1f, 1.12f, -0.02f));
            smh.midtones.Override(new Vector4(0.98f, 1f, 1.02f, 0f));
            smh.highlights.Override(new Vector4(1.04f, 1.02f, 0.96f, 0f));

            var grain = Get<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.14f);
            grain.response.Override(0.85f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component)) return component;
            component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        /// <summary>Sahneye atmosfer Volume'unu ekler (varsa günceller) ve kamerada son işlemeyi açar.</summary>
        public static void Ensure(Scene scene)
        {
            VolumeProfile profile = LoadOrCreateProfile();

            Volume volume = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == VolumeName) volume = root.GetComponent<Volume>();
            }
            if (volume == null)
            {
                var go = new GameObject(VolumeName);
                SceneManager.MoveGameObjectToScene(go, scene);
                volume = go.AddComponent<Volume>();
            }
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.sharedProfile = profile;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
                {
                    var data = camera.GetUniversalAdditionalCameraData();
                    data.renderPostProcessing = true;
                    EditorUtility.SetDirty(data);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
