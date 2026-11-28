using CannonDeepSea.Buildings;
using CannonDeepSea.Effects;
using CannonDeepSea.EditorTools.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CannonDeepSea.EditorTools.Meta
{
    /// <summary>
    /// Yüzen Kabarcık yapısını kurar: tanım, prefab (İnci Çiftliği iskeletinden; zemine oturmaz, suda süzülür)
    /// ve açık oyun sahnesindeki oyuncu yuvalarına ekler. Çizimler BuildingArt'tan (Kabarcik/...).
    /// Menü: Cannon DeepSea > Veri > Yüzen Kabarcığı Kur.
    /// </summary>
    public static class FloatingBubbleFactory
    {
        const string DefinitionPath = "Assets/Data/Buildings/YuzenKabarcik.asset";
        const string PrefabPath = "Assets/Prefabs/Buildings/YuzenKabarcik.prefab";
        const string TemplatePrefab = "Assets/Prefabs/Buildings/InciCiftligi.prefab";
        const string TemplateDefinition = "Assets/Data/Buildings/InciCiftligi.asset";

        [MenuItem("Cannon DeepSea/Veri/Yüzen Kabarcığı Kur")]
        public static void Build()
        {
            BuildingDefinition definition = Definition();
            GameObject prefab = BuildPrefab(definition);
            definition.prefab = prefab.GetComponent<Building>();
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            AddToScene(definition);
            Debug.Log("Yüzen Kabarcık kuruldu.");
        }

        static BuildingDefinition Definition()
        {
            var definition = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(DefinitionPath);
            if (definition == null)
            {
                definition = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BuildingDefinition>(TemplateDefinition));
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }
            definition.name = "YuzenKabarcik";
            definition.displayName = "Yüzen Kabarcık";
            definition.description = "Suda süzülen kabarcık: etki alanını genişletir, kıyıdan uzağa köprü kurar.";
            definition.cost = 20;
            definition.maxHealth = 50f;
            definition.influenceRadius = 4.2f;
            definition.size = new Vector2(0.86f, 0.9f);
            definition.category = BuildCategory.Destek;
            definition.floating = true;
            definition.unique = false;
            definition.isHeadquarters = false;
            definition.tint = new Color(0.62f, 0.95f, 1f, 1f);
            return definition;
        }

        static GameObject BuildPrefab(BuildingDefinition definition)
        {
            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefab));
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "YuzenKabarcik";

            Transform visual = root.transform.Find("Görsel");
            Material material = visual.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            foreach (string child in new[] { "Üretim Parıltısı", "Üretim Yazısı", "Seviye", "Yükseltme Parıltısı" })
            {
                Transform t = root.transform.Find(child);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
            RemoveByName(root, "ProductionFeedback");
            RemoveByName(root, "PearlFarm");
            RemoveByName(root, "Upgradable");
            RemoveByName(root, "SnapToGround");

            var bob = visual.gameObject.AddComponent<IdleBob>();
            var bobSo = new SerializedObject(bob);
            bobSo.FindProperty("height").floatValue = 0.07f;
            bobSo.FindProperty("period").floatValue = 3.6f;
            bobSo.FindProperty("tilt").floatValue = 3f;
            bobSo.ApplyModifiedPropertiesWithoutUndo();

            SpriteRenderer body = Sprite(visual, "Kabarcık", "Kabarcik/Govde", Vector2.zero, 6, material);
            SpriteRenderer ring = Sprite(visual, "Takım Halkası", "Kabarcik/Halka", Vector2.zero, 7, material);
            ring.color = new Color(1f, 1f, 1f, 0.75f);
            SpriteRenderer core = Sprite(visual, "Çekirdek", "Kabarcik/Cekirdek", new Vector2(0f, 0.53f), 8, material);
            var coreBob = core.gameObject.AddComponent<IdleBob>();
            var coreSo = new SerializedObject(coreBob);
            coreSo.FindProperty("height").floatValue = 0.04f;
            coreSo.FindProperty("period").floatValue = 2.2f;
            coreSo.FindProperty("tilt").floatValue = 0f;
            coreSo.ApplyModifiedPropertiesWithoutUndo();

            var box = root.GetComponent<BoxCollider2D>();
            box.size = new Vector2(0.86f, 0.9f);
            box.offset = new Vector2(0f, 0.53f);

            Transform bar = root.transform.Find("Can Çubuğu");
            if (bar != null) bar.localPosition = new Vector3(0f, 1.18f, 0f);

            var building = root.GetComponent<Building>();
            var bSo = new SerializedObject(building);
            bSo.FindProperty("definition").objectReferenceValue = definition;
            bSo.ApplyModifiedPropertiesWithoutUndo();

            Component tint = root.GetComponent("TeamTint");
            if (tint != null)
            {
                var so = new SerializedObject(tint);
                SerializedProperty targets = so.FindProperty("targets");
                targets.arraySize = 1;
                targets.GetArrayElementAtIndex(0).objectReferenceValue = ring;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Component flash = root.GetComponent("HitFlash");
            if (flash != null)
            {
                var so = new SerializedObject(flash);
                SerializedProperty visuals = so.FindProperty("visuals");
                if (visuals != null)
                {
                    visuals.arraySize = 1;
                    visuals.GetArrayElementAtIndex(0).objectReferenceValue = visual;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void RemoveByName(GameObject root, string typeName)
        {
            Component c = root.GetComponent(typeName);
            if (c != null) Object.DestroyImmediate(c, true);
        }

        static SpriteRenderer Sprite(Transform parent, string name, string art, Vector2 position, int order, Material material)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BuildingArt.Root + art + ".png");
            sr.sortingOrder = order;
            if (material != null) sr.sharedMaterial = material;
            return sr;
        }

        static void AddToScene(BuildingDefinition definition)
        {
            GameObject player = GameObject.Find("Denizaltı (Oyuncu)");
            if (player == null) return;
            var controller = player.GetComponent<BuildController>();
            var so = new SerializedObject(controller);
            SerializedProperty slots = so.FindProperty("slots");
            for (int i = 0; i < slots.arraySize; i++)
                if (slots.GetArrayElementAtIndex(i).objectReferenceValue == definition) return;
            slots.arraySize++;
            slots.GetArrayElementAtIndex(slots.arraySize - 1).objectReferenceValue = definition;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
    }
}
