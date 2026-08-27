using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// A ranglista tárolása JSON fájlban (Application.persistentDataPath).
    /// Statikus osztály: nem kell GameObject a jelenetbe, bárhonnan hívható.
    /// Ha a fájl nem létezik vagy sérült, üres listával tér vissza — a játék
    /// működését soha nem akasztja meg.
    /// </summary>
    public static class ScoreboardManager
    {
        // Legfeljebb ennyi rekordot tartunk meg (top 10)
        private const int MAX_ENTRIES = 10;

        private const string FILE_NAME = "voyager_scoreboard.json";

        // A MainMenu-ben megadott név PlayerPrefs kulcsa
        private const string PLAYER_NAME_KEY = "VoyagerPlayerName";

        // Név nélküli futás esetén ez kerül a listába
        public const string DEFAULT_PLAYER_NAME = "Anonymous";

        /// <summary>A ranglista fájl teljes elérési útja.</summary>
        public static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);

        // -------------------------------------------------------

        /// <summary>
        /// Beolvassa a ranglistát a lemezről. Hiányzó vagy hibás fájl esetén
        /// üres <see cref="ScoreboardData"/>-t ad vissza (nem dob kivételt).
        /// </summary>
        public static ScoreboardData Load()
        {
            if (!File.Exists(FilePath))
                return new ScoreboardData();

            try
            {
                string json = File.ReadAllText(FilePath);
                ScoreboardData data = JsonUtility.FromJson<ScoreboardData>(json);

                if (data == null)
                    return new ScoreboardData();

                // Régi / kézzel szerkesztett fájlból hiányozhat a tömb
                if (data.entries == null)
                    data.entries = new List<ScoreboardEntry>();

                return data;
            }
            catch (Exception e)
            {
                Debug.LogError("[Scoreboard] Load hiba: " + e.Message);
                return new ScoreboardData();
            }
        }

        /// <summary>Kiírja a ranglistát a lemezre (olvasható, behúzott JSON-ként).</summary>
        public static void Save(ScoreboardData data)
        {
            if (data == null) return;

            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(FilePath, json);
                Debug.Log("[Scoreboard] Mentve: " + FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[Scoreboard] Save hiba: " + e.Message);
            }
        }

        /// <summary>
        /// Új rekord felvétele: betölt, hozzáfűz, idő szerint növekvő sorrendbe rendez
        /// (a leggyorsabb futás kerül előre), majd a top 10-re vágva visszaír.
        /// </summary>
        public static void AddEntry(ScoreboardEntry newEntry)
        {
            if (newEntry == null) return;

            if (string.IsNullOrWhiteSpace(newEntry.playerName))
                newEntry.playerName = DEFAULT_PLAYER_NAME;

            ScoreboardData data = Load();
            if (data.entries == null)
                data.entries = new List<ScoreboardEntry>();

            data.entries.Add(newEntry);

            // Rendezés idő szerint növekvő — a gyorsabb futás előrébb kerül
            data.entries.Sort((a, b) =>
            {
                float left = a != null ? a.timeSeconds : float.MaxValue;
                float right = b != null ? b.timeSeconds : float.MaxValue;
                return left.CompareTo(right);
            });

            // Csak a legjobb MAX_ENTRIES darabot tartjuk meg
            if (data.entries.Count > MAX_ENTRIES)
                data.entries = data.entries.GetRange(0, MAX_ENTRIES);

            Save(data);
        }

        /// <summary>Törli a teljes ranglistát (a JSON fájl eltávolításával).</summary>
        public static void ResetScoreboard()
        {
            try
            {
                if (File.Exists(FilePath))
                    File.Delete(FilePath);

                Debug.Log("[Scoreboard] Reset");
            }
            catch (Exception e)
            {
                Debug.LogError("[Scoreboard] Reset hiba: " + e.Message);
            }
        }

        // -------------------------------------------------------

        /// <summary>Elmenti a MainMenu-ben megadott játékosnevet (PlayerPrefs).</summary>
        public static void SetPlayerName(string name)
        {
            string safeName = string.IsNullOrWhiteSpace(name) ? DEFAULT_PLAYER_NAME : name.Trim();

            PlayerPrefs.SetString(PLAYER_NAME_KEY, safeName);
            PlayerPrefs.Save();
        }

        /// <summary>A legutóbb megadott játékosnév; ha még nem volt, "Anonymous".</summary>
        public static string GetPlayerName()
        {
            return PlayerPrefs.GetString(PLAYER_NAME_KEY, DEFAULT_PLAYER_NAME);
        }
    }
}
