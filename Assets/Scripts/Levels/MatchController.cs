using System;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CannonDeepSea.Levels
{
    /// <summary>
    /// Maçın akışı: hazırlık (zorluk seçimi) → oyun → sonuç.
    /// Bir takımın karargâhı (Batık Kale) yıkılınca maç biter: sonuç paneli açılır,
    /// oyun ağır çekime geçer; R ile yeniden başlar, M ile menüye döner (MatchRewards).
    /// </summary>
    public sealed class MatchController : MonoBehaviour
    {
        public enum MatchState { Preparing, Playing, Won, Lost }

        [SerializeField] Team playerTeam = Team.Left;

        [Header("Paneller")]
        [Tooltip("Maç başlamadan önce gösterilen panel (zorluk seçimi). Boşsa maç hemen başlar.")]
        [SerializeField] GameObject preMatchPanel;
        [SerializeField] GameObject resultPanel;
        [SerializeField] Text resultTitle;
        [SerializeField] Text resultSubtitle;

        [Tooltip("Maç bitince oyunun yavaşlama oranı.")]
        [SerializeField, Range(0f, 1f)] float endTimeScale = 0.25f;

        bool _armed;

        public MatchState State { get; private set; } = MatchState.Preparing;
        public event Action Began;
        public event Action<MatchState> Ended;

        void Start()
        {
            if (resultPanel != null) resultPanel.SetActive(false);
            if (State != MatchState.Preparing) return; // menüden gelen kurulum maçı çoktan başlatmış olabilir

            // Menüden gelindiyse hazırlığı GameSceneSetup yürütür (diyalog ya da doğrudan başlangıç)
            if (preMatchPanel != null && CannonDeepSea.Meta.MatchSetup.HasSetup)
            {
                preMatchPanel.SetActive(false);
                Time.timeScale = 0f;
                return;
            }

            if (preMatchPanel != null)
            {
                // Seçim yapılana kadar oyun bekler
                preMatchPanel.SetActive(true);
                Time.timeScale = 0f;
            }
            else
            {
                BeginMatch();
            }
        }

        /// <summary>Hazırlıktan oyuna geçer; zorluk seçilince çağrılır.</summary>
        public void BeginMatch()
        {
            if (State != MatchState.Preparing) return;

            if (preMatchPanel != null) preMatchPanel.SetActive(false);
            Time.timeScale = 1f;
            State = MatchState.Playing;
            Began?.Invoke();
        }

        void Update()
        {
            if (State == MatchState.Playing)
            {
                CheckHeadquarters();
            }
            else if (State != MatchState.Preparing && KeyboardInput.RestartPressedThisFrame)
            {
                Restart();
            }
        }

        readonly bool[] _seen = new bool[Teams.Count];
        readonly bool[] _eliminated = new bool[Teams.Count];

        /// <summary>Kalesi yıkılıp oyundan düşen takım (beş kişilik maçta).</summary>
        public event Action<Team> TeamEliminated;

        int _seenCount { get { int n = 0; foreach (bool b in _seen) if (b) n++; return n; } }

        /// <summary>Bu maçta kalesi görülen ve henüz düşmemiş takımların sayısı.</summary>
        public int TeamsAlive { get; private set; }

        void CheckHeadquarters()
        {
            var alive = new bool[Teams.Count];
            foreach (Building building in Building.All)
            {
                if (building.Definition == null || !building.Definition.isHeadquarters) continue;
                alive[(int)building.Team] = true;
            }

            int seen = 0, living = 0;
            for (int i = 0; i < Teams.Count; i++)
            {
                if (alive[i]) _seen[i] = true;
                if (_seen[i]) seen++;
                if (alive[i]) living++;
            }
            TeamsAlive = living;

            // En az iki karargâh sahnede görülmeden maç bitmesin (açılış anı)
            if (!_armed)
            {
                _armed = seen >= 2 && living == seen;
                return;
            }

            for (int i = 0; i < Teams.Count; i++)
            {
                if (!_seen[i] || alive[i] || _eliminated[i]) continue;
                _eliminated[i] = true;
                if ((Team)i != playerTeam) Eliminate((Team)i);
            }

            if (!alive[(int)playerTeam]) End(MatchState.Lost);
            else if (living == 1) End(MatchState.Won);
        }

        // Kalesi düşen takımın yapıları çöker, denizaltısı batar
        void Eliminate(Team team)
        {
            TeamEliminated?.Invoke(team);
            float delay = 0.3f;
            foreach (Building building in new System.Collections.Generic.List<Building>(Building.All))
            {
                if (building == null || building.Team != team || building.Health == null) continue;
                StartCoroutine(Collapse(building.Health, delay));
                delay += 0.25f;
            }
            foreach (var captain in FindObjectsByType<CannonDeepSea.AI.AiCaptain>())
                if (captain.Team == team) captain.gameObject.SetActive(false);
            foreach (var repairer in FindObjectsByType<CannonDeepSea.Submarine.Repairer>())
                if (repairer.Team == team) repairer.gameObject.SetActive(false);
        }

        static System.Collections.IEnumerator Collapse(Health health, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (health != null) health.Damage(health.Current + 1f);
        }

        void End(MatchState result)
        {
            State = result;
            Time.timeScale = endTimeScale;

            if (resultPanel != null) resultPanel.SetActive(true);
            if (resultTitle != null) resultTitle.text = result == MatchState.Won ? "ZAFER!" : "YENİLGİ";
            if (resultSubtitle != null)
            {
                resultSubtitle.text = result == MatchState.Won
                    ? (TeamsAlive > 1 || _seenCount > 2 ? "Denizin tek hâkimi sensin.   R: Yeniden oyna" : "Rakibin kalesi dibe gömüldü.   R: Yeniden oyna")
                    : "Kalen yıkıldı.   R: Yeniden oyna";
            }

            Ended?.Invoke(result);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
                return;
            }
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        }
    }
}
