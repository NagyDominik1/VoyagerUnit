using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// A wave-alapú védekező rendszer központja. Két hullámban spawn-ol
    /// ellenségeket (alapból 2 → 3), követi az életben lévőket, és jelez,
    /// amikor egy hullám indul, egy ellenség meghal, vagy minden hullám lezárult.
    /// A <see cref="MissionManager"/> és a HUD ezekre az eseményekre iratkozik fel.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveManager : MonoBehaviour
    {
        /// <summary>
        /// Egy spawn ponthoz tartozó útvonal. A tower defense pályán az innen induló
        /// ellenségek ezt a waypoint-sorozatot követik a bázisig.
        /// </summary>
        [System.Serializable]
        public class SpawnPointWaypoints
        {
            [Tooltip("Melyik spawn pontra vonatkozik ez az útvonal.")]
            public EnemySpawnPoint spawnPoint;

            [Tooltip("Az útvonal pontjai sorrendben; az utolsó a bázis bejárata.")]
            public Transform[] waypoints;
        }

        [Header("Spawn")]
        [Tooltip("Az Enemy_Fighter prefab, amit hullámonként példányosítunk.")]
        [SerializeField] private GameObject enemyPrefab;

        [Tooltip("A pályán elhelyezett fix spawn pontok (jellemzően 5 db).")]
        [SerializeField] private EnemySpawnPoint[] spawnPoints;

        [Header("Enemy Override (opcionális)")]
        [Tooltip("Ha be van állítva, felülírja az Enemy prefab-ba beépített EnemyData-t. " +
                 "Így ugyanaz a prefab különböző paraméterekkel spawn-olható (pl. Planet_02 nehezebb ellenségei). " +
                 "Üresen hagyva a prefab saját EnemyData-ja marad érvényben.")]
        [SerializeField] private EnemyData overrideEnemyData = null;

        [Header("Waypoint Paths (opcionális — tower defense)")]
        [Tooltip("Spawn pontonként megadható útvonal. Ha egy spawn ponthoz van bejegyzés, " +
                 "az onnan induló ellenség WaypointFollower komponense ezt az útvonalat kapja. " +
                 "Üresen hagyva az ellenségek a saját AI-jukkal mozognak (Planet_01 viselkedés).")]
        [SerializeField] private SpawnPointWaypoints[] spawnPointWaypointMapping;

        [Header("Base (opcionális — tower defense)")]
        [Tooltip("A védendő bázis. Ha be van kötve, a hullám csak akkor számít teljesítettnek, " +
                 "ha a bázis túlélte — az elpusztult bázis ágát a GameOverManager kezeli. " +
                 "Üresen hagyva a hullám a bázis állapotától függetlenül lezárul (Planet_01 viselkedés).")]
        [SerializeField] private PowerGenerator powerGenerator = null;

        [Header("Wave Sizes")]
        [SerializeField] private int firstWaveCount = 2;    // első hullám mérete
        [SerializeField] private int secondWaveCount = 3;   // második hullám mérete

        [Header("Timing")]
        [SerializeField] private float delayBetweenSpawns = 1.5f;   // spawn-ok között (mp)
        [SerializeField] private float delayBetweenWaves = 4f;      // hullámok között (mp)

        // --- Események ---

        /// <summary>Egy hullám indulásakor sül el (mindkét hullám elején).</summary>
        public event Action OnWaveStarted;

        /// <summary>Minden ellenség megsemmisülése után sül el (minden hullám lezárult).</summary>
        public event Action OnAllWavesCompleted;

        /// <summary>Egy ellenség halálakor sül el; paramétere az életben maradt ellenségek száma.</summary>
        public event Action<int> OnEnemyKilled;

        // --- Belső állapot ---

        // A jelenleg életben lévő, spawn-olt ellenségek követése
        private readonly List<GameObject> aliveEnemies = new List<GameObject>();
        private bool isSpawning;                 // true, amíg még jön több ellenség (mindkét hullám spawn-ja alatt)
        private bool sequenceCompleted;          // true, ha az OnAllWavesCompleted már elsült (egyszeri zárás)
        private Coroutine sequenceRoutine;       // a futó WaveSequence, hogy újraindításkor leállítható legyen

        // --- Public állapot ---

        /// <summary>True, amíg spawn folyik vagy él legalább egy ellenség.</summary>
        public bool IsWaveActive => aliveEnemies.Count > 0 || isSpawning;

        /// <summary>A jelenleg életben lévő ellenségek száma.</summary>
        public int AliveEnemyCount => aliveEnemies.Count;

        /// <summary>True, ha minden hullám lezárult (minden ellenség meghalt).</summary>
        public bool AllWavesFinished { get; private set; }

        /// <summary>Az első hullám mérete (csak olvasható — diagnosztikához).</summary>
        public int FirstWaveCount => firstWaveCount;

        /// <summary>A második hullám mérete (csak olvasható — diagnosztikához).</summary>
        public int SecondWaveCount => secondWaveCount;

        // -------------------------------------------------------

        /// <summary>
        /// Elindítja a wave szekvenciát: első hullám → szünet → második hullám.
        /// Csak akkor lép ki üresen, ha hiányzik a prefab/spawn pont (konfigurációs hiba),
        /// vagy ha ÉPP spawn folyik. Egy korábban már lezárult (vagy a túlélők miatt még
        /// "aktív") szekvencia nem akadályozza az újraindítást — a <see cref="ResetSequenceState"/>
        /// tiszta lappal indít.
        /// </summary>
        public void StartWaves()
        {
            // DEBUG: a wave-indítás állapota — melyik guard állítja meg (ha megáll).
            // A LogTag tartalmazza az InstanceID-t is, így az azonos NEVŰ (duplikált)
            // WaveManager objektumok megkülönböztethetők a Console-on.
            // A második paraméter (context) miatt a Console-sorra kattintva a Unity
            // kijelöli EZT a GameObject-et a Hierarchy-ben.
            Debug.Log($"{LogTag} StartWaves called. isSpawning: {isSpawning}, IsWaveActive: {IsWaveActive}, " +
                      $"enemyPrefab: {(enemyPrefab != null ? enemyPrefab.name : "null")}, " +
                      $"spawnPoints count: {spawnPoints?.Length ?? 0}, " +
                      $"waypointMapping entries: {spawnPointWaypointMapping?.Length ?? 0}, " +
                      $"firstWaveCount: {firstWaveCount}, secondWaveCount: {secondWaveCount}", this);

            // 1) Konfigurációs hiba: nincs mit spawnolni — ez az egyetlen "nem tudom
            //    végrehajtani" eset, itt lépünk ki üresen.
            if (enemyPrefab == null || spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning($"{LogTag} StartWaves IGNORÁLVA — hiányzó enemyPrefab vagy spawn pont.", this);
                return;
            }

            // 2) Ha ÉPP spawn folyik, ne indítsuk újra (védelem a duplikált hívás ellen).
            //    Figyelem: itt szándékosan NEM nézzük az IsWaveActive-ot — az előző hullám
            //    túlélői már nem blokkolják az új hullámot.
            if (isSpawning)
            {
                Debug.LogWarning($"{LogTag} StartWaves IGNORÁLVA — épp spawn folyik " +
                                 $"(alive: {aliveEnemies.Count}).", this);
                return;
            }

            // 3) A reset MINDIG lefut → egy korábban lezárult szekvencia után is
            //    indítható új hullám.
            ResetSequenceState();

            sequenceRoutine = StartCoroutine(WaveSequence());
        }

        /// <summary>
        /// Tiszta lapot csinál egy új szekvencia előtt: leállítja az esetleg még futó
        /// előző szekvenciát, elengedi a korábbi hullám túlélőit (azok a jelenetben
        /// maradnak, csak már nem ehhez a szekvenciához számítanak), és nullázza a
        /// lezárás-jelzőket.
        /// </summary>
        private void ResetSequenceState()
        {
            // Az előző WaveSequence coroutine még futhat (pl. a "várjuk, hogy meghaljanak"
            // fázisban). Ha nem állítanánk le, két szekvencia spawnolna párhuzamosan.
            if (sequenceRoutine != null)
            {
                StopCoroutine(sequenceRoutine);
                sequenceRoutine = null;
            }

            aliveEnemies.Clear();
            isSpawning = false;
            sequenceCompleted = false;
            AllWavesFinished = false;
        }

        // Egységes log-előtag: név + InstanceID, hogy az azonos nevű objektumok
        // szétválaszthatók legyenek a Console-on.
        private string LogTag => $"[WaveManager:{name}#{GetInstanceID()}]";

        // -------------------------------------------------------

        // A teljes két-hullámos szekvencia
        private IEnumerator WaveSequence()
        {
            isSpawning = true;          // amíg spawn folyik, nem szabad lezárni a szekvenciát
            sequenceCompleted = false;

            // --- Első hullám ---
            Debug.Log($"{LogTag} WAVE 1 starting — spawning {firstWaveCount} enemies.");
            OnWaveStarted?.Invoke();
            yield return SpawnWave(firstWaveCount);

            // Megvárjuk, amíg az ELSŐ hullám összes ellensége meghal.
            // (isSpawning ilyenkor is true, így a TryCompleteSequence nem zár le idő előtt.)
            while (CountAlive() > 0)
                yield return null;

            Debug.Log($"{LogTag} WAVE 1 cleared. Waiting {delayBetweenWaves}s before WAVE 2 " +
                      $"(secondWaveCount: {secondWaveCount}).");

            // Rövid szünet a hullámok között
            yield return new WaitForSeconds(delayBetweenWaves);

            // --- Második hullám ---
            Debug.Log($"{LogTag} WAVE 2 starting — spawning {secondWaveCount} enemies.");
            OnWaveStarted?.Invoke();
            yield return SpawnWave(secondWaveCount);

            // Minden ellenség létrejött: a spawn szakasz lezárult.
            isSpawning = false;

            // Biztonsági figyelő: amíg a szekvencia le nem zárult, takarítjuk a listát
            // és egyetlen guard-olt ponton próbáljuk lezárni. Ez elkapja azt is, ha egy
            // ellenség halál-esemény nélkül semmisült meg (RemoveAll), és azt is, ha a
            // második hullám már a spawn közben teljesen elfogyott.
            while (!sequenceCompleted)
            {
                aliveEnemies.RemoveAll(e => e == null);
                TryCompleteSequence();
                if (sequenceCompleted) yield break;
                yield return null;
            }
        }

        // Kitakarítja a megsemmisült (null) elemeket, majd visszaadja az élő ellenségek számát
        private int CountAlive()
        {
            aliveEnemies.RemoveAll(e => e == null);
            return aliveEnemies.Count;
        }

        // Egyetlen, guard-olt zárási pont: pontosan egyszer sül el az OnAllWavesCompleted,
        // csak akkor, ha már minden ellenség eltűnt (isSpawning == false és a lista üres).
        // "Eltűnt" = meghalt VAGY átjutott a bázison — a bázison átjutókat a BaseEntrance
        // semmisíti meg, így ők is kikerülnek a listából. A hullám teljesítéséhez tehát
        // nem kell mindet megölni, csak a bázisnak kell túlélnie.
        private void TryCompleteSequence()
        {
            if (sequenceCompleted) return;      // már lezártuk
            if (isSpawning) return;             // még jön több ellenség
            if (aliveEnemies.Count > 0) return; // él még valaki

            // A bázis elpusztult → ez nem teljesített hullám. Nem sütjük el az
            // OnAllWavesCompleted-et; a "bázis elpusztult" ágat a GameOverManager kezeli.
            // powerGenerator == null esetén ez a blokk kimarad (Planet_01 viselkedés).
            if (powerGenerator != null && !powerGenerator.IsAlive)
            {
                sequenceCompleted = true;   // guard: ne fusson újra minden frame-ben
                Debug.Log($"{LogTag} Base destroyed — wave sequence closed without completion.");
                return;
            }

            sequenceCompleted = true;
            AllWavesFinished = true;

            Debug.Log($"{LogTag} All waves finished. Firing OnAllWavesCompleted event.");
            OnAllWavesCompleted?.Invoke();
        }

        // Kirak <paramref name="count"/> darab ellenséget, lehetőleg különböző spawn pontokra
        private IEnumerator SpawnWave(int count)
        {
            // A még szabad spawn pontok másolata (hogy egy hullámon belül ne duplázzunk)
            List<EnemySpawnPoint> availablePoints = new List<EnemySpawnPoint>(spawnPoints);

            for (int i = 0; i < count; i++)
            {
                // Ha elfogytak a pontok, kezdjük elölről (ismétlés megengedett, ha kevés a pont)
                if (availablePoints.Count == 0)
                    availablePoints = new List<EnemySpawnPoint>(spawnPoints);

                int idx = UnityEngine.Random.Range(0, availablePoints.Count);
                EnemySpawnPoint sp = availablePoints[idx];
                availablePoints.RemoveAt(idx);

                if (sp == null) continue;

                // DEBUG: melyik ellenség jön melyik spawn pontra
                Debug.Log($"{LogTag} Spawning enemy {i + 1}/{count} at {sp?.name}");

                GameObject enemy = Instantiate(enemyPrefab, sp.transform.position, Quaternion.identity);
                aliveEnemies.Add(enemy);

                // Opcionális felülírás: ha a jelenetben más paraméterezésű ellenséget kérünk
                // (pl. Planet_02 keményebb Fighter-e), a prefab EnemyData-ját lecseréljük.
                // overrideEnemyData == null esetén ez a blokk kimarad → a prefab default marad.
                ApplyEnemyDataOverride(enemy);

                // Opcionális útvonal: a tower defense pályán a bomberek waypointokat
                // követnek. Mapping nélkül ez a hívás nem csinál semmit.
                ApplyWaypointPath(enemy, sp);

                // DEBUG: minden létrehozás után az aktuális élő létszám
                Debug.Log($"{LogTag} Enemy spawned. Alive: {aliveEnemies.Count}");

                // Feliratkozás az ellenség halálára, hogy a listát karban tudjuk tartani
                EnemyHealth eh = enemy.GetComponent<EnemyHealth>();
                if (eh != null)
                    eh.OnEnemyDied += () => HandleEnemyDeath(enemy);

                yield return new WaitForSeconds(delayBetweenSpawns);
            }
        }

        // Ráteszi a jelenet-specifikus EnemyData-t a frissen spawn-olt ellenségre.
        // Ha nincs override beállítva, nem nyúl hozzá semmihez (Planet_01 útvonal).
        private void ApplyEnemyDataOverride(GameObject enemy)
        {
            if (overrideEnemyData == null || enemy == null) return;

            EnemyAI ai = enemy.GetComponent<EnemyAI>();
            if (ai != null) ai.SetEnemyData(overrideEnemyData);

            // A Health-et az AI után állítjuk: itt áll be a teljes HP az új maxHealth-re
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            if (health != null) health.SetEnemyData(overrideEnemyData);

            Debug.Log($"{LogTag} Enemy data overridden with '{overrideEnemyData.name}'.");
        }

        // Beállítja a spawn ponthoz tartozó útvonalat a frissen létrehozott ellenségen.
        // Ha nincs mapping vagy nincs bejegyzés ehhez a ponthoz, nem történik semmi
        // (Planet_01 útvonal: az ellenségek a saját EnemyAI-jukkal járőröznek).
        private void ApplyWaypointPath(GameObject enemy, EnemySpawnPoint sp)
        {
            if (enemy == null || sp == null) return;
            if (spawnPointWaypointMapping == null || spawnPointWaypointMapping.Length == 0) return;

            // Megkeressük az ehhez a spawn ponthoz tartozó útvonalat
            SpawnPointWaypoints match = null;
            foreach (SpawnPointWaypoints entry in spawnPointWaypointMapping)
            {
                if (entry != null && entry.spawnPoint == sp)
                {
                    match = entry;
                    break;
                }
            }

            if (match == null || match.waypoints == null || match.waypoints.Length == 0) return;

            WaypointFollower follower = enemy.GetComponent<WaypointFollower>();
            if (follower == null)
            {
                Debug.LogWarning($"{LogTag} A '{sp.name}' spawn ponthoz van útvonal beállítva, " +
                                 "de a spawn-olt prefabon nincs WaypointFollower komponens.");
                return;
            }

            follower.SetWaypoints(match.waypoints);
            Debug.Log($"{LogTag} Waypoint path assigned ({match.waypoints.Length} points) from '{sp.name}'.");
        }

        // Egy ellenség halálakor kiveszi a listából és jelez a feliratkozóknak
        private void HandleEnemyDeath(GameObject enemy)
        {
            // Dupla-halál védelem: csak akkor számít, ha tényleg a listánkban volt.
            // Így egy enemy kétszeri halál-eseménye sem rontja el a létszámot.
            if (!aliveEnemies.Remove(enemy)) return;

            // DEBUG: hány ellenség maradt életben a halál után
            Debug.Log($"{LogTag} Enemy died. Alive remaining: {aliveEnemies.Count}");

            OnEnemyKilled?.Invoke(aliveEnemies.Count);

            // Esemény-vezérelt zárás: ha ez volt az utolsó élő és már minden ellenség
            // létrejött, itt zárjuk le a szekvenciát (a guard biztosítja az egyszeri hívást).
            TryCompleteSequence();
        }
    }
}
