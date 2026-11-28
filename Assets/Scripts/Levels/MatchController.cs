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

        void CheckHeadquarters()
        {
            bool playerAlive = false, enemyAlive = false;
            foreach (Building building in Building.All)
            {
                if (building.Definition == null || !building.Definition.isHeadquarters) continue;
                if (building.Team == playerTeam) playerAlive = true;
                else enemyAlive = true;
            }

            // İki karargâh da sahnede görülmeden maç bitmesin (açılış anı)
            if (!_armed)
            {
                _armed = playerAlive && enemyAlive;
                return;
            }

            if (!playerAlive) End(MatchState.Lost);
            else if (!enemyAlive) End(MatchState.Won);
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
                    ? "Rakibin kalesi dibe gömüldü.   R: Yeniden oyna"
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
