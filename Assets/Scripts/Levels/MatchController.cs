using System;
using CannonDeepSea.Buildings;
using CannonDeepSea.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CannonDeepSea.Levels
{
    /// <summary>
    /// Maçın akışı: bir takımın karargâhı (Batık Kale) yıkılınca maç biter.
    /// Sonuç paneli açılır, oyun ağır çekime geçer; R ile yeniden başlar.
    /// </summary>
    public sealed class MatchController : MonoBehaviour
    {
        public enum MatchState { Playing, Won, Lost }

        [SerializeField] Team playerTeam = Team.Left;
        [SerializeField] GameObject resultPanel;
        [SerializeField] Text resultTitle;
        [SerializeField] Text resultSubtitle;
        [Tooltip("Maç bitince oyunun yavaşlama oranı.")]
        [SerializeField, Range(0f, 1f)] float endTimeScale = 0.25f;

        bool _armed;

        public MatchState State { get; private set; } = MatchState.Playing;
        public event Action<MatchState> Ended;

        void Start()
        {
            Time.timeScale = 1f;
            if (resultPanel != null) resultPanel.SetActive(false);
        }

        void Update()
        {
            if (State == MatchState.Playing)
            {
                CheckHeadquarters();
            }
            else if (KeyboardInput.RestartPressedThisFrame)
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
