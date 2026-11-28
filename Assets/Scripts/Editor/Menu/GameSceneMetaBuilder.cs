using CannonDeepSea.Audio;
using CannonDeepSea.Captains;
using CannonDeepSea.Economy;
using CannonDeepSea.Levels;
using CannonDeepSea.Meta;
using CannonDeepSea.Submarine;
using CannonDeepSea.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.EditorTools
{
    /// <summary>
    /// Oyun sahnesine menüyle bağlantılı parçaları ekler: maç kurulumu ve ödüller, kaptan (oyuncu denizaltısında),
    /// kaptan göstergesi, bölge diyaloğu paneli ve ses yöneticisi. Tekrar çalıştırılabilir; eskilerini değiştirir.
    /// </summary>
    public static class GameSceneMetaBuilder
    {
        const string CatalogPath = "Assets/Data/OyunKatalogu.asset";
        const string LibraryPath = "Assets/Data/Audio/SesKutuphanesi.asset";

        [MenuItem("Cannon DeepSea/Sahneler/Oyun Sahnesini Menüye Bağla")]
        public static void Build()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(CatalogPath);
            var canvas = GameObject.Find("Arayüz");
            var player = GameObject.Find("Denizaltı (Oyuncu)");
            var match = Object.FindAnyObjectByType<MatchController>();
            if (catalog == null || canvas == null || player == null || match == null)
            {
                Debug.LogError("Oyun sahnesi açık değil ya da katalog yok.");
                return;
            }

            // ---- Kaptan (oyuncu denizaltısı)
            var captain = player.GetComponent<CaptainController>() ?? player.AddComponent<CaptainController>();
            UiKit.Set(captain, "catalog", catalog);
            UiKit.Set(captain, "wallet", Object.FindAnyObjectByType<TeamWallet>());
            UiKit.Set(captain, "match", match);
            Transform burstT = player.transform.Find("Yetenek Parıltısı");
            if (burstT == null)
            {
                var patlama = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/Patlama.prefab");
                var burst = Object.Instantiate(patlama.transform.Find("Biyolüminesans").gameObject, player.transform);
                burst.name = "Yetenek Parıltısı";
                burst.transform.localPosition = Vector3.zero;
                foreach (var ps in burst.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = ps.main;
                    m.playOnAwake = false;
                    m.loop = false;
                    m.stopAction = ParticleSystemStopAction.None;
                }
                burstT = burst.transform;
            }
            UiKit.Set(captain, "abilityBurst", burstT.GetComponent<ParticleSystem>());

            // ---- Kaptan göstergesi
            Remove(canvas.transform, "Kaptan Göstergesi");
            RectTransform hud = UiKit.Rect("Kaptan Göstergesi", canvas.transform, new Vector2(0f, 1f), new Vector2(32f, -150f), new Vector2(760f, 48f));
            hud.pivot = new Vector2(0f, 0.5f);
            hud.anchoredPosition = new Vector2(32f, -150f);
            Image emblem = UiKit.Image("Arma", hud, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(48f, 48f), Color.white, UiKit.Art("Kaptan/Nur"));
            Image ring = UiKit.Image("Dolum", hud, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(56f, 56f), new Color(1f, 1f, 1f, 0.35f), UiKit.Knob);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.transform.SetAsFirstSibling();
            Text label = UiKit.Text("Yazı", hud, "Kaptan", 28, Color.white, new Vector2(0f, 0.5f), new Vector2(380f, 0f), new Vector2(660f, 48f), TextAnchor.MiddleLeft);
            UiKit.Shade(label);
            var captainHud = hud.gameObject.AddComponent<CaptainHud>();
            UiKit.Set(captainHud, "captain", captain);
            UiKit.Set(captainHud, "label", label);
            UiKit.Set(captainHud, "emblem", emblem);
            UiKit.Set(captainHud, "fill", ring);

            // ---- Diyalog paneli
            Remove(canvas.transform, "Diyalog");
            RectTransform dialogueRoot = UiKit.Stretch("Diyalog", canvas.transform);
            var dim = dialogueRoot.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0.02f, 0.06f, 0.45f);
            Text regionTitle = UiKit.Text("Bölge Başlığı", dialogueRoot, "Bölge", 76, UiKit.Accent, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1400f, 200f), TextAnchor.MiddleCenter, true);
            UiKit.Shade(regionTitle, 4f);
            Image box = UiKit.Image("Kutu", dialogueRoot, new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(1500f, 300f), UiKit.PanelColor);
            Image accent = UiKit.Image("Şerit", box.transform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(14f, 260f), UiKit.Accent);
            Text speaker = UiKit.Text("Konuşan", box.transform, "Amiral", 40, UiKit.Accent, new Vector2(0f, 1f), new Vector2(420f, -48f), new Vector2(760f, 56f), TextAnchor.MiddleLeft, true);
            Text line = UiKit.Text("Söz", box.transform, "", 34, Color.white, new Vector2(0.5f, 0.5f), new Vector2(20f, -10f), new Vector2(1380f, 150f), TextAnchor.UpperLeft);
            Text hint = UiKit.Text("İpucu", box.transform, "", 22, UiKit.Soft, new Vector2(1f, 0f), new Vector2(-260f, 26f), new Vector2(500f, 34f), TextAnchor.MiddleRight);
            var dialogue = dialogueRoot.gameObject.AddComponent<DialoguePanel>();
            UiKit.Set(dialogue, "root", dialogueRoot.gameObject);
            UiKit.Set(dialogue, "speaker", speaker);
            UiKit.Set(dialogue, "line", line);
            UiKit.Set(dialogue, "hint", hint);
            UiKit.Set(dialogue, "accent", accent);
            UiKit.Set(dialogue, "regionTitle", regionTitle);
            dialogueRoot.SetAsLastSibling();
            dialogueRoot.gameObject.SetActive(false);
            // Panel kapalı başladığı için bileşen kendi nesnesinde olmamalı: ayrı bir yönetici nesnesine taşı
            Object.DestroyImmediate(dialogue);
            var dialogueHost = new GameObject("Diyalog Yöneticisi");
            dialogueHost.transform.SetParent(canvas.transform, false);
            dialogue = dialogueHost.AddComponent<DialoguePanel>();
            UiKit.Set(dialogue, "root", dialogueRoot.gameObject);
            UiKit.Set(dialogue, "speaker", speaker);
            UiKit.Set(dialogue, "line", line);
            UiKit.Set(dialogue, "hint", hint);
            UiKit.Set(dialogue, "accent", accent);
            UiKit.Set(dialogue, "regionTitle", regionTitle);
            Remove(canvas.transform, "Diyalog Yöneticisi", dialogueHost);

            // ---- Sonuç yazısı üç satıra sığsın
            Transform result = canvas.transform.Find("Sonuç Paneli/Alt Başlık");
            Text resultSubtitle = result != null ? result.GetComponent<Text>() : null;
            if (resultSubtitle != null)
            {
                resultSubtitle.rectTransform.sizeDelta = new Vector2(1400f, 160f);
                resultSubtitle.rectTransform.anchoredPosition = new Vector2(0f, -100f);
                resultSubtitle.supportRichText = true;
            }

            // ---- Maç kurulumu ve ödüller
            var setupObject = GameObject.Find("Maç Kurulumu") ?? new GameObject("Maç Kurulumu");
            var setup = setupObject.GetComponent<GameSceneSetup>() ?? setupObject.AddComponent<GameSceneSetup>();
            UiKit.Set(setup, "catalog", catalog);
            UiKit.Set(setup, "playerSkin", player.GetComponent<SubmarineSkinView>());
            UiKit.Set(setup, "difficultyPanel", Object.FindAnyObjectByType<DifficultyPanel>(FindObjectsInactive.Include));
            UiKit.Set(setup, "dialogue", dialogue);
            var rewards = setupObject.GetComponent<MatchRewards>() ?? setupObject.AddComponent<MatchRewards>();
            UiKit.Set(rewards, "catalog", catalog);
            UiKit.Set(rewards, "match", match);
            UiKit.Set(rewards, "mapLoader", Object.FindAnyObjectByType<MapLoader>());
            UiKit.Set(rewards, "resultSubtitle", resultSubtitle);

            // ---- Ses
            var soundObject = GameObject.Find("Ses") ?? new GameObject("Ses");
            var audio = soundObject.GetComponent<AudioManager>() ?? soundObject.AddComponent<AudioManager>();
            UiKit.Set(audio, "library", AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath));

            // ---- Tuş ipucu
            foreach (Text t in canvas.GetComponentsInChildren<Text>(true))
                if (t.text.Contains("Q: Onar") && !t.text.Contains("V: Kaptan"))
                    t.text = "WASD: Yüz   Tab: İnşa çarkı   Boşluk: İnşa   Sol tık: Ateş   E: Savuştur   Q: Onar   G: Kalkan   V: Kaptan   F: Yükselt   C: Cephanelik";

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            Debug.Log("Oyun sahnesi menüye bağlandı.");
        }

        static void Remove(Transform parent, string name, GameObject keep = null)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name && c.gameObject != keep) Object.DestroyImmediate(c.gameObject);
            }
        }
    }
}
