using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Az aktív küldetés adatait megjelenítő HUD panel.
    /// A Canvas egyik gyerek GameObject-jére kerüljön.
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionHUD : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private MissionManager missionManager;

        // A wave-alapú küldetéshez (élő ellenségek számának mutatása); lehet null
        [SerializeField] private WaveManager waveManager;

        [SerializeField] private TMP_Text titleText;

        [SerializeField] private TMP_Text descriptionText;

        // "TELJESÍTVE!" overlay — null esetén nem kötelező
        [SerializeField] private GameObject completedBanner;

        // Az egész panel root-ja — null esetén nem hide-oljuk
        [SerializeField] private GameObject panelRoot;

        // --- Belső állapot ---

        // Az aktuálisan megjelenített küldetés (a wave-szöveg típus-ellenőrzéséhez)
        private MissionData currentMission;

        // -------------------------------------------------------

        private void OnEnable()
        {
            if (missionManager != null)
            {
                missionManager.OnMissionAssigned        += HandleMissionAssigned;
                missionManager.OnMissionProgressChanged += HandleMissionProgressChanged;
                missionManager.OnMissionCompleted       += HandleMissionCompleted;
            }

            if (waveManager != null)
            {
                waveManager.OnEnemyKilled  += HandleEnemyKilled;
                waveManager.OnWaveStarted  += HandleWaveStarted;
            }
        }

        private void OnDisable()
        {
            if (missionManager != null)
            {
                missionManager.OnMissionAssigned        -= HandleMissionAssigned;
                missionManager.OnMissionProgressChanged -= HandleMissionProgressChanged;
                missionManager.OnMissionCompleted       -= HandleMissionCompleted;
            }

            if (waveManager != null)
            {
                waveManager.OnEnemyKilled  -= HandleEnemyKilled;
                waveManager.OnWaveStarted  -= HandleWaveStarted;
            }
        }

        private void Start()
        {
            // Nincs aktív küldetés → elrejti a panelt
            if (missionManager == null || !missionManager.IsMissionActive)
            {
                if (panelRoot != null) panelRoot.SetActive(false);
            }

            if (completedBanner != null) completedBanner.SetActive(false);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Lefut, ha új küldetést kapott a játékos.
        /// </summary>
        /// <param name="mission">Az újonnan hozzárendelt küldetés adatai.</param>
        public void HandleMissionAssigned(MissionData mission)
        {
            if (mission == null) return;

            // DEBUG: mit ír ki a HUD és melyik küldetésre
            Debug.Log($"[MissionHUD] Mission assigned → title: '{mission.Title}', " +
                      $"asset: {mission.name}, goal: {mission.GoalType}");

            currentMission = mission;

            if (panelRoot != null) panelRoot.SetActive(true);
            if (completedBanner != null) completedBanner.SetActive(false);

            if (titleText != null)
                titleText.text = mission.Title;

            if (descriptionText != null)
                descriptionText.text = mission.Description;
        }

        /// <summary>
        /// Lefut, ha a küldetés előrehaladása megváltozik; frissíti a leírásszöveget.
        /// </summary>
        /// <param name="mission">Az aktív küldetés adatai.</param>
        /// <param name="current">Jelenlegi gyűjtött mennyiség.</param>
        /// <param name="required">Szükséges mennyiség a teljesítéshez.</param>
        public void HandleMissionProgressChanged(MissionData mission, int current, int required)
        {
            if (mission == null || descriptionText == null) return;

            descriptionText.text = $"{mission.Description}\n({current}/{required})";
        }

        /// <summary>
        /// Lefut, ha a küldetés teljesítve lett; megjeleníti a befejező üzenetet és a banner-t.
        /// </summary>
        /// <param name="mission">A teljesített küldetés adatai.</param>
        public void HandleMissionCompleted(MissionData mission)
        {
            if (completedBanner != null) completedBanner.SetActive(true);

            if (mission != null && descriptionText != null)
                descriptionText.text = mission.CompletionMessage;
        }

        // -------------------------------------------------------
        // Wave-küldetés HUD kezelők
        // -------------------------------------------------------

        /// <summary>Egy hullám indulásakor frissíti a wave-szöveget (csak SurviveWave küldetésnél).</summary>
        private void HandleWaveStarted()
        {
            if (currentMission == null) return;
            if (currentMission.GoalType != MissionData.MissionGoalType.SurviveWave) return;

            UpdateWaveText();
        }

        /// <summary>Egy ellenség halálakor frissíti az élő ellenségek számát (csak SurviveWave küldetésnél).</summary>
        /// <param name="aliveCount">A még életben lévő ellenségek száma.</param>
        private void HandleEnemyKilled(int aliveCount)
        {
            if (currentMission == null) return;
            if (currentMission.GoalType != MissionData.MissionGoalType.SurviveWave) return;

            UpdateWaveText();
        }

        // Beírja a wave-státuszt a leírás-szövegbe
        private void UpdateWaveText()
        {
            if (waveManager == null || descriptionText == null) return;

            descriptionText.text = $"Semmisítsd meg mind az ellenséget!\nÉlő: {waveManager.AliveEnemyCount}";
        }
    }
}
