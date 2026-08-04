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

        // --- Public állapot ---

        /// <summary>True, amíg spawn folyik vagy él legalább egy ellenség.</summary>
        public bool IsWaveActive => aliveEnemies.Count > 0 || isSpawning;

        /// <summary>A jelenleg életben lévő ellenségek száma.</summary>
        public int AliveEnemyCount => aliveEnemies.Count;

        /// <summary>True, ha minden hullám lezárult (minden ellenség meghalt).</summary>
        public bool AllWavesFinished { get; private set; }

        // -------------------------------------------------------

        /// <summary>
        /// Elindítja a wave szekvenciát: első hullám → szünet → második hullám.
        /// Nem indul újra, ha épp fut egy szekvencia, vagy hiányzik a prefab/spawn pont.
        /// </summary>
        public void StartWaves()
        {
            // DEBUG: a wave-indítás állapota — melyik guard állítja meg (ha megáll)
            Debug.Log($"[WaveManager] StartWaves called. isSpawning: {isSpawning}, IsWaveActive: {IsWaveActive}, enemyPrefab: {enemyPrefab != null}, spawnPoints count: {spawnPoints?.Length ?? 0}");

            if (isSpawning || IsWaveActive) return;
            if (enemyPrefab == null || spawnPoints == null || spawnPoints.Length == 0) return;

            AllWavesFinished = false;
            StartCoroutine(WaveSequence());
        }

        // -------------------------------------------------------

        // A teljes két-hullámos szekvencia
        private IEnumerator WaveSequence()
        {
            isSpawning = true;          // amíg spawn folyik, nem szabad lezárni a szekvenciát
            sequenceCompleted = false;

            // --- Első hullám ---
            OnWaveStarted?.Invoke();
            yield return SpawnWave(firstWaveCount);

            // Megvárjuk, amíg az ELSŐ hullám összes ellensége meghal.
            // (isSpawning ilyenkor is true, így a TryCompleteSequence nem zár le idő előtt.)
            while (CountAlive() > 0)
                yield return null;

            // Rövid szünet a hullámok között
            yield return new WaitForSeconds(delayBetweenWaves);

            // --- Második hullám ---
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
        // csak akkor, ha már minden ellenség létrejött (isSpawning == false) és egyik sem él.
        private void TryCompleteSequence()
        {
            if (sequenceCompleted) return;      // már lezártuk
            if (isSpawning) return;             // még jön több ellenség
            if (aliveEnemies.Count > 0) return; // él még valaki

            sequenceCompleted = true;
            AllWavesFinished = true;

            Debug.Log("[WaveManager] All waves finished. Firing OnAllWavesCompleted event.");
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
                Debug.Log($"[WaveManager] Spawning enemy {i + 1}/{count} at {sp?.name}");

                GameObject enemy = Instantiate(enemyPrefab, sp.transform.position, Quaternion.identity);
                aliveEnemies.Add(enemy);

                // Opcionális felülírás: ha a jelenetben más paraméterezésű ellenséget kérünk
                // (pl. Planet_02 keményebb Fighter-e), a prefab EnemyData-ját lecseréljük.
                // overrideEnemyData == null esetén ez a blokk kimarad → a prefab default marad.
                ApplyEnemyDataOverride(enemy);

                // DEBUG: minden létrehozás után az aktuális élő létszám
                Debug.Log($"[WaveManager] Enemy spawned. Alive: {aliveEnemies.Count}");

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

            Debug.Log($"[WaveManager] Enemy data overridden with '{overrideEnemyData.name}'.");
        }

        // Egy ellenség halálakor kiveszi a listából és jelez a feliratkozóknak
        private void HandleEnemyDeath(GameObject enemy)
        {
            // Dupla-halál védelem: csak akkor számít, ha tényleg a listánkban volt.
            // Így egy enemy kétszeri halál-eseménye sem rontja el a létszámot.
            if (!aliveEnemies.Remove(enemy)) return;

            // DEBUG: hány ellenség maradt életben a halál után
            Debug.Log($"[WaveManager] Enemy died. Alive remaining: {aliveEnemies.Count}");

            OnEnemyKilled?.Invoke(aliveEnemies.Count);

            // Esemény-vezérelt zárás: ha ez volt az utolsó élő és már minden ellenség
            // létrejött, itt zárjuk le a szekvenciát (a guard biztosítja az egyszeri hívást).
            TryCompleteSequence();
        }
    }
}
