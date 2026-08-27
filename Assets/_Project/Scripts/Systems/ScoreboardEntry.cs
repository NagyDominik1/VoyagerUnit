using System;
using System.Collections.Generic;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egy rekord a ranglistán: ki, mennyi idő alatt, hány killel teljesítette a futást.
    /// Sima [Serializable] osztály, hogy a Unity JsonUtility menteni/tölteni tudja.
    /// </summary>
    [Serializable]
    public class ScoreboardEntry
    {
        // A JsonUtility csak PUBLIC mezőket sorosít, ezért itt szándékosan nem
        // a [SerializeField] private + property mintát követjük.
        public string playerName;

        /// <summary>A futás hossza másodpercben (GameStatsTracker.ElapsedSeconds).</summary>
        public float timeSeconds;

        public int killedEnemies;

        /// <summary>A rögzítés időpontja "yyyy-MM-dd HH:mm" formátumban.</summary>
        public string dateIso;

        /// <summary>Az időt "MM:SS" alakban adja vissza a lista megjelenítéséhez.</summary>
        public string GetFormattedTime()
        {
            int total = timeSeconds > 0f ? (int)timeSeconds : 0;
            int min = total / 60;
            int sec = total % 60;
            return $"{min:00}:{sec:00}";
        }
    }

    /// <summary>
    /// A teljes ranglista — a JsonUtility csak osztályt tud sorosítani, listát
    /// önmagában nem, ezért kell ez a burkoló típus.
    /// </summary>
    [Serializable]
    public class ScoreboardData
    {
        public List<ScoreboardEntry> entries = new List<ScoreboardEntry>();
    }
}
