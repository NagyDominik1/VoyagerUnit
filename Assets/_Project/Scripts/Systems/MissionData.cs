using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// ScriptableObject, ami egy küldetés összes statikus adatát tárolja.
    /// Új küldetéshez hozz létre példányt: Create → Voyager Unit → Mission Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMission", menuName = "Voyager Unit/Mission Data")]
    public class MissionData : ScriptableObject
    {
        /// <summary>
        /// A küldetés célja határozza meg, hogyan teljesül.
        /// </summary>
        public enum MissionGoalType
        {
            CollectResource,   // eredeti: adott erőforrásból gyűjts eleget (alapértelmezett)
            SurviveWave,       // új: éld túl / semmisítsd meg az ellenség-hullámot
            ReturnToNPC        // új: térj vissza az NPC-hez a lezáráshoz
        }

        // --- Inspector mezők ---

        [Header("Goal")]
        // A küldetés típusa; a ResourceType/RequiredAmount csak CollectResource esetén releváns
        [SerializeField] private MissionGoalType goalType = MissionGoalType.CollectResource;

        // Csak SurviveWave típusnál: melyik WaveManager GameObject-et indítsa el a
        // MissionManager. Üresen hagyva (alapértelmezés) a MissionManager Inspectorban
        // bekötött waveManager mezőjét használjuk — ez a Planet_01 útvonala.
        // Több hullám-küldetést tartalmazó pályán (Planet_02: Wave1 + Wave2) küldetésenként
        // külön WaveManager objektumra mutathatunk a nevével.
        [Tooltip("Csak SurviveWave küldetésnél. A jelenetbeli WaveManager GameObject NEVE " +
                 "(pl. 'WaveManager_P2_Wave1'). Üresen hagyva a MissionManager saját " +
                 "waveManager hivatkozása fut.")]
        [SerializeField] private string waveManagerName = "";

        // Csak SurviveWave típusnál: TOVÁBBI WaveManager objektumok nevei, amiket a
        // küldetés indulásakor szintén elindítunk (pl. a Planet_02 bomber-hullámai mellé
        // egy Fighter-hullám extra veszélynek). Ezek CSAK spawn-olnak: a küldetés
        // teljesítése továbbra is kizárólag a fő waveManager lezárulásán múlik, tehát
        // az innen jövő ellenségeket nem kötelező kiirtani.
        // Üres tömb (alapértelmezés) → semmi nem történik: ez a Planet_01 útvonala.
        [Tooltip("Csak SurviveWave küldetésnél. További, egyszerre elindítandó WaveManager " +
                 "GameObject-ek NEVEI. Ezek nem befolyásolják a küldetés teljesítését — " +
                 "azt továbbra is a fenti waveManagerName zárja le. Üresen hagyva nem történik semmi.")]
        [SerializeField] private string[] additionalWaveManagerNames = new string[0];

        [Header("General")]
        [SerializeField] private string title = "Első küldetés";

        [TextArea]
        [SerializeField] private string description = "Gyűjts 5 kristályt a bolygó felszínéről.";

        // Milyen erőforrást kell összegyűjteni
        [SerializeField] private ResourceData requiredResource;

        [SerializeField] private int requiredAmount = 5;

        [TextArea]
        [SerializeField] private string completionMessage = "Küldetés teljesítve! Térj vissza a bázisra.";

        // --- Property getterek ---

        /// <summary>A küldetés célja (gyűjtés / hullám túlélés / visszatérés).</summary>
        public MissionGoalType GoalType => goalType;

        /// <summary>
        /// A küldetéshez tartozó WaveManager GameObject neve, vagy üres string,
        /// ha a MissionManager saját hivatkozását kell használni.
        /// </summary>
        public string WaveManagerName => waveManagerName;

        /// <summary>
        /// További WaveManager objektumok nevei, amiket a küldetés indulásakor szintén
        /// elindítunk. Üres tömb esetén nincs plusz hullám (alapértelmezés).
        /// Ezek lezárulása NEM teljesíti a küldetést.
        /// </summary>
        public string[] AdditionalWaveManagerNames => additionalWaveManagerNames;

        /// <summary>A küldetés megjelenítési neve.</summary>
        public string Title => title;

        /// <summary>Rövid leírás a HUD-on és a mission log-ban.</summary>
        public string Description => description;

        /// <summary>Az összegyűjtendő erőforrás típusa.</summary>
        public ResourceData RequiredResource => requiredResource;

        /// <summary>A teljesítéshez szükséges erőforrás-mennyiség.</summary>
        public int RequiredAmount => requiredAmount;

        /// <summary>A teljesítés után megjelenő üzenet.</summary>
        public string CompletionMessage => completionMessage;
    }
}
