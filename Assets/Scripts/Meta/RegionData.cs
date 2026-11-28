using System;
using System.Collections.Generic;
using CannonDeepSea.Levels;
using UnityEngine;

namespace CannonDeepSea.Meta
{
    [Serializable]
    public struct DialogueLine
    {
        [Tooltip("Konuşan. \"{kaptan}\" oyuncunun seçtiği kaptanın adıyla değişir.")]
        public string speaker;
        [TextArea(1, 3)] public string text;
    }

    /// <summary>
    /// Hikayenin bir bölgesi: iki harita ve bölgeye girerken oynanan kısa diyalog.
    /// Bir bölgenin bütün haritaları kazanılınca sıradaki bölge açılır.
    /// </summary>
    [CreateAssetMenu(menuName = "Cannon DeepSea/Bölge", fileName = "Bolge")]
    public sealed class RegionData : ScriptableObject
    {
        public string displayName;
        [TextArea(1, 2)] public string subtitle;
        public Color color = new Color(0.3f, 0.7f, 0.9f, 1f);
        public List<MapData> maps = new List<MapData>();
        public List<DialogueLine> dialogue = new List<DialogueLine>();
    }
}
