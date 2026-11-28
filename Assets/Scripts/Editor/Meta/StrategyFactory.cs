using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Meta;
using UnityEditor;
using UnityEngine;

namespace CannonDeepSea.EditorTools.Meta
{
    /// <summary>
    /// Hazırlık ekranının verisini kurar: dört strateji (Hücum, Kale Savunması, Tüccar, Dengeli),
    /// desteye alınabilecek yapıların sırası ve deste boyutu. Tekrar çalıştırılırsa varlıkları günceller.
    /// Menü: Cannon DeepSea > Veri > Stratejileri Kur.
    /// </summary>
    public static class StrategyFactory
    {
        const string Folder = "Assets/Data/Stratejiler";
        const string CatalogPath = "Assets/Data/OyunKatalogu.asset";

        static readonly string[] Pool =
        {
            "InciCiftligi", "Samandira", "HazineSandigi", "YuzenKabarcik",
            "BaloncukKubbesi", "VolkanikBaca", "Cephanelik",
            "TorpidoKulesi", "FuzeRampasi", "YengecTopu", "FenerBaligi", "MatkapKulesi",
            "BalonBaligiKulesi", "DenizanasiKulesi", "KrakenBorusu", "AtomSilosu"
        };

        [MenuItem("Cannon DeepSea/Veri/Stratejileri Kur")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Data", "Stratejiler");
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(CatalogPath);
            if (catalog == null) { Debug.LogError("Katalog yok: " + CatalogPath); return; }

            catalog.deckPool.Clear();
            foreach (string id in Pool)
            {
                BuildingDefinition d = Def(id);
                if (d != null) catalog.deckPool.Add(d);
            }
            catalog.deckSize = 8;

            catalog.strategies.Clear();
            catalog.strategies.Add(Make("1_Hucum", "Hücum", "Erken bas, geri çekilme.",
                "Kuleleri öne kur, rakibin çiftliklerini ilk dakikalarda vur. Savunma zayıf; hızlı bitirmen gerekir.",
                new Color(1f, 0.55f, 0.48f), "FuzeRampasi",
                "InciCiftligi", "Samandira", "TorpidoKulesi", "FuzeRampasi", "YengecTopu", "FenerBaligi", "MatkapKulesi", "BalonBaligiKulesi"));
            catalog.strategies.Add(Make("2_KaleSavunmasi", "Kale Savunması", "Kubbeler kapanır, toplar konuşur.",
                "Kabarcık kubbeleri ve volkanik bacalarla kalkan duvarı ör, uzun menzilli silahlarla sabırla karşılık ver.",
                new Color(0.5f, 0.9f, 1f), "BaloncukKubbesi",
                "InciCiftligi", "Samandira", "BaloncukKubbesi", "VolkanikBaca", "TorpidoKulesi", "FenerBaligi", "DenizanasiKulesi", "Cephanelik"));
            catalog.strategies.Add(Make("3_Tuccar", "Tüccar", "Önce zenginleş, sonra ez.",
                "Çiftlik, şamandıra ve hazine sandığıyla inciyi katla; maç uzayınca Kraken ve Atom'la tek hamlede bitir.",
                new Color(1f, 0.84f, 0.42f), "HazineSandigi",
                "InciCiftligi", "Samandira", "HazineSandigi", "BaloncukKubbesi", "TorpidoKulesi", "KrakenBorusu", "AtomSilosu", "Cephanelik"));
            catalog.strategies.Add(Make("4_Dengeli", "Dengeli", "Her duruma bir cevap.",
                "Biraz ekonomi, biraz kalkan, birkaç farklı silah. İlk maçlar ve rakibi tanımadığın haritalar için ideal.",
                new Color(0.78f, 0.68f, 1f), "TorpidoKulesi",
                "InciCiftligi", "Samandira", "BaloncukKubbesi", "TorpidoKulesi", "FuzeRampasi", "YengecTopu", "DenizanasiKulesi", "Cephanelik"));

            // Cephanelik artık silah açmaz (destedeki silahlar açık başlar), yalnız güçlendirir
            BuildingDefinition armory = Def("Cephanelik");
            if (armory != null)
            {
                armory.description = "Bay Yengeç'in dükkânı. Üstündeyken C: destedeki silahları güçlendir.";
                EditorUtility.SetDirty(armory);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("Stratejiler kuruldu: " + catalog.strategies.Count + " strateji, " + catalog.deckPool.Count + " yapı.");
        }

        static BuildingDefinition Def(string id) => AssetDatabase.LoadAssetAtPath<BuildingDefinition>("Assets/Data/Buildings/" + id + ".asset");

        static StrategyData Make(string file, string name, string motto, string description, Color color, string iconOf, params string[] deck)
        {
            string path = Folder + "/" + file + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<StrategyData>(path);
            if (s == null)
            {
                s = ScriptableObject.CreateInstance<StrategyData>();
                AssetDatabase.CreateAsset(s, path);
            }
            s.displayName = name;
            s.motto = motto;
            s.description = description;
            s.color = color;
            BuildingDefinition iconDef = Def(iconOf);
            s.icon = iconDef != null ? iconDef.icon : null;
            s.buildings = new List<BuildingDefinition>();
            foreach (string id in deck)
            {
                BuildingDefinition d = Def(id);
                if (d != null) s.buildings.Add(d);
            }
            EditorUtility.SetDirty(s);
            return s;
        }
    }
}
