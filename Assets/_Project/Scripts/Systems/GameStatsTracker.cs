using System;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// A játékmenet statisztikáit gyűjti: hány ellenséget ölt meg a játékos és
    /// mennyi idő telt el. A megölt ellenségeket az <see cref="EnemyHealth.AnyEnemyDied"/>
    /// statikus eseményen keresztül számolja, így a futásidőben spawn-olt ellenségek
    /// (hullámok, bomberek) is beleszámítanak — nem kell előre feliratkozni rájuk.
    /// A <see cref="VoyagerUnit.UI.StatsResultPanel"/> olvassa ki az értékeket a végén.
    /// Az állapot statikus mezőkben él (mint a <see cref="VoyagerUnit.Player.PlayerShield"/>),
    /// így túléli a jelenetváltást és a scene reloadot is — pl. a Planet_02 bázis-pusztulás
    /// utáni újratöltéskor a mérés ott folytatódik, ahol abbamaradt. Új játék indításakor
    /// a <see cref="ResetPersistentState"/> nullázza.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameStatsTracker : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Tracking")]
        [Tooltip("Ha be van pipálva, a mérés a jelenet indulásakor automatikusan elindul.")]
        [SerializeField] private bool autoStartOnAwake = true;

        // --- STATIKUS PERZISZTENS ÁLLAPOT (túléli a scene-váltást és a reloadot) ---

        // A megölt ellenségek száma a futás kezdete óta
        private static int persistentKilledEnemies = 0;

        // A mérés indulásának időbélyege. -1 → a mérés még soha nem indult el.
        // Time.time a játék indulása óta telt időt adja, és NEM nullázódik
        // jelenetváltáskor (ellentétben a Time.timeSinceLevelLoad-dal), ezért
        // marad érvényes referenciapont a reload után is.
        private static float persistentStartTime = -1f;

        // A leállításkor rögzített időtartam (a "befagyasztott" végeredmény)
        private static float persistentFrozenSeconds = 0f;

        private static bool persistentIsRunning = false;

        // --- Public állapot ---

        /// <summary>A megölt ellenségek száma a mérés indulása óta.</summary>
        public int KilledEnemies => persistentKilledEnemies;

        /// <summary>
        /// Az eltelt idő másodpercben. Leállított mérés esetén a leállításkori
        /// értéket adja vissza (nem fut tovább).
        /// </summary>
        public float ElapsedSeconds => persistentIsRunning
            ? Time.time - persistentStartTime
            : persistentFrozenSeconds;

        /// <summary>Igaz, amíg a mérés fut.</summary>
        public bool IsRunning => persistentIsRunning;

        // -------------------------------------------------------

        private void Awake()
        {
            if (!autoStartOnAwake)
                return;

            // Csak akkor indítunk új mérést, ha még soha nem indult el. Ha a statikus
            // állapot már él (jelenetváltás vagy scene reload után), érintetlenül hagyjuk,
            // így az óra tovább jár és a killcounter sem esik vissza nullára.
            if (persistentStartTime < 0f)
                StartTracking();
        }

        private void OnEnable()
        {
            // Statikus esemény: minden EnemyHealth halála ide fut be, a spawn-oltaké is
            EnemyHealth.AnyEnemyDied += HandleEnemyDied;
        }

        private void OnDisable()
        {
            // Fontos: statikus eseményről mindenképp le kell iratkozni, különben a
            // megsemmisült tracker referenciája bennragadna a jelenetváltás után
            EnemyHealth.AnyEnemyDied -= HandleEnemyDied;
        }

        // -------------------------------------------------------

        /// <summary>Nullázza a számlálókat és (újra)indítja a mérést.</summary>
        public void StartTracking()
        {
            persistentKilledEnemies = 0;
            persistentStartTime = Time.time;
            persistentFrozenSeconds = 0f;
            persistentIsRunning = true;
        }

        /// <summary>
        /// Leállítja a mérést. Az <see cref="ElapsedSeconds"/> ezután a leállítás
        /// pillanatában rögzített értéket adja vissza.
        /// </summary>
        public void StopTracking()
        {
            if (!persistentIsRunning) return;

            persistentFrozenSeconds = Time.time - persistentStartTime;
            persistentIsRunning = false;
        }

        /// <summary>Eggyel növeli a megölt ellenségek számlálóját.</summary>
        public void IncrementKills()
        {
            persistentKilledEnemies++;
        }

        /// <summary>
        /// Nullázza a perzisztens statisztika-állapotot. Új játék indítása előtt
        /// hívandó (Main Menu → Start), hogy a következő futás 0 killel és 0 idővel
        /// kezdjen. A -1-es <c>persistentStartTime</c> jelzi, hogy a mérés még nem indult.
        /// </summary>
        public static void ResetPersistentState()
        {
            persistentKilledEnemies = 0;
            persistentStartTime = -1f;
            persistentFrozenSeconds = 0f;
            persistentIsRunning = false;
        }

        /// <summary>
        /// Az eltelt időt MM:SS formátumban adja vissza (pl. "03:47").
        /// </summary>
        public string GetFormattedTime()
        {
            int totalSeconds = Mathf.Max(0, (int)ElapsedSeconds);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            return $"{minutes:00}:{seconds:00}";
        }

        // -------------------------------------------------------

        // Az EnemyHealth.AnyEnemyDied statikus eseményre feliratkozott callback
        private void HandleEnemyDied(EnemyHealth enemy)
        {
            // Leállított mérés után már nem számolunk (pl. a stats popup megjelenése után)
            if (!persistentIsRunning) return;

            IncrementKills();
        }
    }
}
