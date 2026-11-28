using System.Collections.Generic;
using CannonDeepSea.Buildings;
using CannonDeepSea.Levels;

namespace CannonDeepSea.Meta
{
    public enum MatchMode { None, Story, Free }

    /// <summary>
    /// Menüden oyun sahnesine taşınan maç seçimi: mod, harita, kaptan, zorluk.
    /// Oyun sahnesi doğrudan açılırsa (geliştirme) boş kalır ve sahne eski akışıyla (zorluk paneli) çalışır.
    /// </summary>
    public static class MatchSetup
    {
        public static MatchMode Mode { get; private set; }
        public static MapData Map { get; private set; }
        public static int Region { get; private set; } = -1;
        public static int Difficulty { get; private set; } = 1;
        public static bool HasSetup => Mode != MatchMode.None && Map != null;

        /// <summary>Oyuncunun Hazırlık ekranında seçtiği yapı destesi (boşsa bütün yapılar).</summary>
        public static List<BuildingDefinition> PlayerDeck { get; set; }

        /// <summary>Hikayede bu maçtan önce bölge diyaloğu oynatılsın mı?</summary>
        public static bool PlayDialogue { get; set; }

        public static void Set(MatchMode mode, MapData map, int region, int difficulty, bool playDialogue)
        {
            Mode = mode;
            Map = map;
            Region = region;
            Difficulty = difficulty;
            PlayDialogue = playDialogue;
        }

        public static void Clear()
        {
            Mode = MatchMode.None;
            Map = null;
            Region = -1;
            PlayDialogue = false;
            PlayerDeck = null;
        }
    }
}
