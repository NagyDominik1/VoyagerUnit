using System;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egy időben egyetlen aktív küldetést kezel.
    /// A drón GameObject-re vagy egy dedikált GameManager objektumra kerüljön.
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionManager : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private Inventory inventory;

        // A wave-alapú küldetéshez; null, ha ez az NPC/manager nem használ hullámokat
        [SerializeField] private WaveManager waveManager;

        // Az induláskor aktív küldetés; null marad, ha nincs kezdő küldetés
        [SerializeField] private MissionData currentMission;

        // --- Belső állapot ---

        private bool isCompleted;

        // Ha egy küldetés név alapján egy MÁSIK WaveManager-t indított el (lásd
        // MissionData.WaveManagerName), itt tartjuk számon, hogy annak a befejezés-
        // eseményéről is le tudjunk iratkozni. Null, ha csak a beépített waveManager fut.
        private WaveManager dynamicWaveManager;

        // Az aktuális küldetéshez TÉNYLEGESEN elindított WaveManager. Több hullám-
        // küldetéses pályán (Planet_02) egyszerre több WaveManager-re is fel vagyunk
        // iratkozva (a beépített hivatkozásra + a név alapján megtaláltra), ezért a
        // befejezés-jelzést ehhez kötjük. Null → nincs szűrés (régi viselkedés).
        private WaveManager activeWaveManager;

        // --- Public állapot ---

        /// <summary>True, ha van aktív és még nem teljesített küldetés.</summary>
        public bool IsMissionActive => currentMission != null && !isCompleted;

        /// <summary>True, ha az aktuális küldetés teljesítve lett.</summary>
        public bool IsMissionCompleted => isCompleted;

        /// <summary>A szükséges erőforrásból jelenleg az inventoryban lévő mennyiség.</summary>
        public int CurrentProgress =>
            currentMission != null && inventory != null
                ? inventory.GetResourceCount(currentMission.RequiredResource)
                : 0;

        // --- Események ---

        /// <summary>
        /// Lefut, ha a küldetés előrehaladása megváltozik.
        /// Paraméterek: aktív küldetés, jelenlegi mennyiség, szükséges mennyiség.
        /// </summary>
        public event Action<MissionData, int, int> OnMissionProgressChanged;

        /// <summary>Lefut, ha a küldetés teljesítve lett.</summary>
        public event Action<MissionData> OnMissionCompleted;

        /// <summary>Lefut, ha új küldetést kapott a játékos.</summary>
        public event Action<MissionData> OnMissionAssigned;

        // -------------------------------------------------------

        private void OnEnable()
        {
            if (inventory != null)
                inventory.OnInventoryChanged += HandleInventoryChanged;

            if (waveManager != null)
                waveManager.OnAllWavesCompleted += HandleAllWavesCompleted;
        }

        private void OnDisable()
        {
            if (inventory != null)
                inventory.OnInventoryChanged -= HandleInventoryChanged;

            if (waveManager != null)
                waveManager.OnAllWavesCompleted -= HandleAllWavesCompleted;

            // A név alapján megtalált WaveManager-ről is le kell iratkozni
            UnsubscribeDynamicWaveManager();
        }

        private void Start()
        {
            // Ha az Inspectorban be van állítva kezdő küldetés, hirdessük ki
            if (currentMission == null) return;

            isCompleted = false;
            OnMissionAssigned?.Invoke(currentMission);

            // Előző gyűjtés esetén helyes kezdőértéket számolunk
            int initial = inventory != null
                ? inventory.GetResourceCount(currentMission.RequiredResource)
                : 0;
            OnMissionProgressChanged?.Invoke(currentMission, initial, currentMission.RequiredAmount);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Új küldetést rendel hozzá a menedzserhez, felülírva az esetleges korábbiat.
        /// </summary>
        /// <param name="mission">Az aktiválandó küldetés adatai.</param>
        public void AssignMission(MissionData mission)
        {
            // DEBUG: a lánc belépési pontja — mit és milyen céllal kapunk, és pontosan
            // MELYIK WaveManager neveket olvassuk ki az assetből
            string extras = mission != null && mission.AdditionalWaveManagerNames != null
                ? string.Join(", ", mission.AdditionalWaveManagerNames)
                : "";
            Debug.Log($"[MissionManager] AssignMission called with: {mission?.name}, GoalType: {mission?.GoalType}, " +
                      $"waveManagerName: '{mission?.WaveManagerName}', " +
                      $"additionalWaveManagerNames: [{extras}]");

            if (mission == null) return;

            currentMission = mission;
            isCompleted = false;

            OnMissionAssigned?.Invoke(currentMission);

            // A cél típusa dönti el, hogyan indul / követhető a küldetés
            if (mission.GoalType == MissionData.MissionGoalType.SurviveWave)
            {
                // A küldetéshez tartozó WaveManager: vagy a név alapján megtalált
                // (több hullám-küldetéses pálya), vagy a beépített hivatkozás.
                WaveManager target = ResolveWaveManager(mission);

                // Ehhez a példányhoz kötjük a küldetés lezárását
                activeWaveManager = target;

                // DEBUG: kiírjuk az állapotot AKKOR IS, ha null,
                // hogy látsszon, ha a bekötés hiányzik ezen a példányon
                // Az InstanceID megmutatja, hogy azonos nevű duplikátumok közül
                // PONTOSAN melyik példányt kaptuk el
                Debug.Log($"[MissionManager] Calling WaveManager.StartWaves() on " +
                          $"'{(target != null ? target.name : "null")}'" +
                          $"{(target != null ? $" #{target.GetInstanceID()}" : "")}.");

                if (target != null)
                    target.StartWaves();

                // Opcionális extra hullámok: csak elindítjuk őket, feliratkozás nélkül.
                // Üres tömb (minden régi MissionData asset) esetén ez nem csinál semmit.
                StartAdditionalWaveManagers(mission);
            }
            else if (mission.GoalType == MissionData.MissionGoalType.CollectResource)
            {
                // Eredeti logika: kezdeti progress kiszámítása az inventory alapján
                int currentAmount = inventory != null
                    ? inventory.GetResourceCount(mission.RequiredResource)
                    : 0;
                OnMissionProgressChanged?.Invoke(mission, currentAmount, mission.RequiredAmount);
            }
            else
            {
                // ReturnToNPC: nincs számszerű progress — az NPC-vel beszélgetés zárja le
            }
        }

        // -------------------------------------------------------

        /// <summary>
        /// Elindítja a küldetéshez megadott TOVÁBBI WaveManager-eket (pl. a bomber-hullámok
        /// mellé egy Fighter-hullámot). Szándékosan NEM iratkozunk fel az
        /// <see cref="WaveManager.OnAllWavesCompleted"/> eseményükre: a küldetést továbbra is
        /// kizárólag a fő WaveManager zárja le, így az innen jövő ellenségeket nem kötelező
        /// megölni. Üres/null lista esetén nem történik semmi (Planet_01 útvonala).
        /// </summary>
        private void StartAdditionalWaveManagers(MissionData mission)
        {
            string[] names = mission != null ? mission.AdditionalWaveManagerNames : null;
            if (names == null || names.Length == 0) return;

            foreach (string extraName in names)
            {
                if (string.IsNullOrEmpty(extraName)) continue;

                GameObject go = GameObject.Find(extraName);
                if (go == null)
                {
                    Debug.LogWarning($"[MissionManager] Additional WaveManager '{extraName}' nem található " +
                                     "a jelenetben (aktív objektumok között keresünk) — kihagyva.");
                    continue;
                }

                WaveManager wm = go.GetComponent<WaveManager>();
                if (wm == null)
                {
                    Debug.LogWarning($"[MissionManager] A '{extraName}' objektumon nincs WaveManager " +
                                     "komponens — kihagyva.");
                    continue;
                }

                wm.StartWaves();
                Debug.Log($"[MissionManager] Started additional WaveManager: {extraName}");
            }
        }

        // -------------------------------------------------------

        /// <summary>
        /// Kiválasztja a küldetéshez tartozó WaveManager-t. Ha a MissionData megad egy
        /// nevet, a jelenetből keressük ki azt az objektumot; egyébként a beépített
        /// <see cref="waveManager"/> hivatkozás marad (Planet_01 útvonala).
        /// A talált példány befejezés-eseményére fel is iratkozunk, különben a
        /// küldetés sosem teljesülne.
        /// </summary>
        private WaveManager ResolveWaveManager(MissionData mission)
        {
            // Nincs név → régi viselkedés, a beépített hivatkozás
            if (mission == null || string.IsNullOrEmpty(mission.WaveManagerName))
                return waveManager;

            GameObject go = GameObject.Find(mission.WaveManagerName);
            if (go == null)
            {
                Debug.LogWarning($"[MissionManager] Nem található '{mission.WaveManagerName}' nevű " +
                                 "GameObject a jelenetben (aktív objektumok között keresünk). " +
                                 "Visszaesünk a beépített waveManager hivatkozásra.");
                return waveManager;
            }

            // Diagnosztika: ha több azonos nevű WaveManager van a jelenetben, a
            // GameObject.Find találata esetleges — ilyenkor nem determinisztikus,
            // melyik hullám indul el. A duplikátumot Unity-ben kell megszüntetni.
            WaveManager[] allInScene = FindObjectsByType<WaveManager>(FindObjectsSortMode.None);
            int sameNameCount = 0;
            foreach (WaveManager wm in allInScene)
            {
                if (wm != null && wm.name == mission.WaveManagerName)
                    sameNameCount++;
            }

            if (sameNameCount > 1)
            {
                Debug.LogWarning($"[MissionManager] {sameNameCount} db '{mission.WaveManagerName}' nevű " +
                                 "WaveManager van a jelenetben — a GameObject.Find találata esetleges. " +
                                 "Az alábbi sorokra KATTINTVA a Hierarchy-ben kijelölődik az adott objektum:");

                // Duplikátumonként külön sor, context objektummal: a Console-ban rákattintva
                // a Unity kijelöli a Hierarchy-ben pontosan azt a példányt. Így megtalálható,
                // melyiken van a "jó" beállítás és melyiket kell törölni.
                foreach (WaveManager wm in allInScene)
                {
                    if (wm == null || wm.name != mission.WaveManagerName) continue;

                    Debug.LogWarning($"[MissionManager]   ↳ duplikátum #{wm.GetInstanceID()} — " +
                                     $"firstWaveCount: {wm.FirstWaveCount}, secondWaveCount: {wm.SecondWaveCount}, " +
                                     $"pozíció: {wm.transform.position}", wm);
                }
            }

            WaveManager found = go.GetComponent<WaveManager>();
            if (found == null)
            {
                Debug.LogWarning($"[MissionManager] A '{mission.WaveManagerName}' objektumon nincs " +
                                 "WaveManager komponens. Visszaesünk a beépített hivatkozásra.");
                return waveManager;
            }

            // A beépített példányra már az OnEnable-ben feliratkoztunk — ne duplázzuk
            if (found == waveManager)
                return found;

            // Váltás egy másik WaveManager-re: a korábbiról leiratkozunk, az újra fel.
            // Enélkül a hullám lezárulása sosem érkezne meg ide, és a küldetés
            // örökre aktív maradna.
            if (dynamicWaveManager != found)
            {
                UnsubscribeDynamicWaveManager();

                dynamicWaveManager = found;
                dynamicWaveManager.OnAllWavesCompleted += HandleAllWavesCompleted;

                Debug.Log($"[MissionManager] Subscribed to WaveManager '{found.name}'.");
            }

            return found;
        }

        // Leiratkozás a név alapján megtalált WaveManager befejezés-eseményéről
        private void UnsubscribeDynamicWaveManager()
        {
            if (dynamicWaveManager == null) return;

            dynamicWaveManager.OnAllWavesCompleted -= HandleAllWavesCompleted;
            dynamicWaveManager = null;
        }

        // -------------------------------------------------------

        // Az Inventory.OnInventoryChanged eseményre feliratkozott callback
        private void HandleInventoryChanged(ResourceData changedResource, int newAmount)
        {
            if (!IsMissionActive) return;
            if (changedResource != currentMission.RequiredResource) return;

            int currentAmount = inventory.GetResourceCount(currentMission.RequiredResource);
            OnMissionProgressChanged?.Invoke(currentMission, currentAmount, currentMission.RequiredAmount);

            if (currentAmount >= currentMission.RequiredAmount)
            {
                isCompleted = true;
                OnMissionCompleted?.Invoke(currentMission);

                // Küldetés-teljesítés hang
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayMissionComplete();
            }
        }

        // A WaveManager.OnAllWavesCompleted eseményre feliratkozott callback:
        // egy SurviveWave típusú küldetést teljesítettnek jelöl, ha minden hullám lezárult.
        private void HandleAllWavesCompleted()
        {
            if (currentMission == null || isCompleted) return;
            if (currentMission.GoalType != MissionData.MissionGoalType.SurviveWave) return;

            // Ha tudjuk, melyik WaveManager tartozik a küldetéshez, csak akkor fogadjuk
            // el a jelzést, ha tényleg AZ zárult le. Enélkül egy másik, szintén feliratkozott
            // WaveManager (pl. a jelenetben maradt régi példány) is teljesítené a küldetést.
            if (activeWaveManager != null && !activeWaveManager.AllWavesFinished)
            {
                Debug.Log("[MissionManager] OnAllWavesCompleted figyelmen kívül hagyva — nem a " +
                          $"küldetéshez tartozó ('{activeWaveManager.name}') WaveManager jelzett.");
                return;
            }

            Debug.Log($"[MissionManager] Wave mission completed: {currentMission.name} " +
                      $"(WaveManager: '{(activeWaveManager != null ? activeWaveManager.name : "built-in")}')");

            isCompleted = true;
            OnMissionCompleted?.Invoke(currentMission);

            // Küldetés-teljesítés hang (ugyanaz, mint a gyűjtős küldetésnél)
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayMissionComplete();
        }
    }
}
