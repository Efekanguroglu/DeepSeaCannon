using CannonDeepSea.AI;
using UnityEngine;
using UnityEngine.UI;

namespace CannonDeepSea.UI
{
    /// <summary>Köşedeki küçük yazı: rakibin hangi zorlukta oynadığı.</summary>
    public sealed class DifficultyLabel : MonoBehaviour
    {
        [SerializeField] AiCaptain opponent;
        [SerializeField] Text label;
        [SerializeField] string format = "Rakip: {0}";

        void OnEnable()
        {
            if (opponent == null) return;
            opponent.DifficultyChanged += Show;
            Show(opponent.Difficulty);
        }

        void OnDisable()
        {
            if (opponent != null) opponent.DifficultyChanged -= Show;
        }

        void Show(AiDifficulty level)
        {
            if (label != null) label.text = level != null ? string.Format(format, level.displayName) : string.Empty;
        }
    }
}
