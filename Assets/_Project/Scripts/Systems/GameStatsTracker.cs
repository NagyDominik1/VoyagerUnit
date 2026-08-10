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
    /// </summary>
    [DisallowMultipleComponent]
    public class GameStatsTracker : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Tracking")]
        [Tooltip("Ha be van pipálva, a mérés a jelenet indulásakor automatikusan elindul.")]
        [SerializeField] private bool autoStartOnAwake = true;

        // --- Belső állapot ---

        private int killedEnemies;
        private float startTime;
        private float stoppedElapsed;   // a leállításkor rögzített időtartam
        private bool isRunning;

        // --- Public állapot ---

        /// <summary>A megölt ellenségek száma a mérés indulása óta.</summary>
        public int KilledEnemies => killedEnemies;

        /// <summary>
        /// Az eltelt idő másodpercben. Leállított mérés esetén a leállításkori
        /// értéket adja vissza (nem fut tovább).
        /// </summary>
        public float ElapsedSeconds => isRunning ? Time.time - startTime : stoppedElapsed;

        /// <summary>Igaz, amíg a mérés fut.</summary>
        public bool IsRunning => isRunning;

        // -------------------------------------------------------

        private void Awake()
        {
            if (autoStartOnAwake)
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
            killedEnemies = 0;
            startTime = Time.time;
            stoppedElapsed = 0f;
            isRunning = true;
        }

        /// <summary>
        /// Leállítja a mérést. Az <see cref="ElapsedSeconds"/> ezután a leállítás
        /// pillanatában rögzített értéket adja vissza.
        /// </summary>
        public void StopTracking()
        {
            if (!isRunning) return;

            stoppedElapsed = Time.time - startTime;
            isRunning = false;
        }

        /// <summary>Eggyel növeli a megölt ellenségek számlálóját.</summary>
        public void IncrementKills()
        {
            killedEnemies++;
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
            if (!isRunning) return;

            IncrementKills();
        }
    }
}
