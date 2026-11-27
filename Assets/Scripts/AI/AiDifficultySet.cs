using System.Collections.Generic;
using CannonDeepSea.Core;
using UnityEngine;

namespace CannonDeepSea.AI
{
    /// <summary>Seçilebilir zorluk seviyeleri, kolaydan zora sıralı.</summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Yapay Zeka/Zorluk Listesi", fileName = "Zorluklar")]
    public sealed class AiDifficultySet : ScriptableObject
    {
        public List<AiDifficulty> levels = new List<AiDifficulty>();

        public int Count => levels.Count;

        public AiDifficulty Get(int index) =>
            levels.Count == 0 ? null : levels[Mathf.Clamp(index, 0, levels.Count - 1)];

        public int IndexOf(AiDifficulty level) => levels.IndexOf(level);

        /// <summary>Oyuncunun en son seçtiği seviye (kayıtlı ayardan).</summary>
        public AiDifficulty Saved => Get(GameSettings.DifficultyIndex);
    }
}
