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

        // A hullám-küldetéseknél az élő ellenségek száma félrevezető tud lenni (a
        // bázison átjutó ellenségek is kikerülnek a számlálóból), ezért alapból nem
        // írjuk ki — a küldetés címe és leírása marad a HUD-on.
        [Tooltip("Ha be van pipálva, a SurviveWave küldetéseknél megjelenik az élő " +
                 "ellenségek száma is (régi viselkedés). Alapból ki van kapcsolva.")]
        [SerializeField] private bool showProgressForSurviveWave = false;

        // --- Belső állapot ---

        // Az aktuálisan megjelenített küldetés (a wave-szöveg típus-ellenőrzéséhez)
        private MissionData currentMission;

        // Elrejtéshez használt CanvasGroup — csak akkor jön létre, ha a panelRoot
        // maga a HUD GameObject-je (vagy annak őse). Lásd SetPanelVisible().
        private CanvasGroup selfHideGroup;

        // -------------------------------------------------------

        // FONTOS: a feliratkozás Awake/OnDestroy párban történik, NEM OnEnable/OnDisable-ben.
        // A panelRoot ugyanis a legtöbb jelenetben maga a HUD GameObject-je: ha üres
        // küldetéslistával indulunk és elrejtjük, az OnDisable leiratkoztatna, így a
        // Királytól kapott új küldetés OnMissionAssigned eseménye már sosem érne ide,
        // és a HUD örökre rejtve maradna.
        private void Awake()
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

        private void OnDestroy()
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
                SetPanelVisible(false);
            }

            if (completedBanner != null) completedBanner.SetActive(false);
        }

        // -------------------------------------------------------

        /// <summary>
        /// A küldetéspanel megjelenítése / elrejtése.
        /// Ha a panelRoot maga a HUD GameObject-je (vagy annak őse), a SetActive(false)
        /// ezt a komponenst is kikapcsolná — ilyenkor CanvasGroup-pal rejtünk, hogy a
        /// MissionManager eseményeit továbbra is megkapjuk és vissza tudjunk jönni.
        /// Külön panel objektum esetén marad az eredeti SetActive viselkedés.
        /// </summary>
        private void SetPanelVisible(bool visible)
        {
            if (panelRoot == null) return;

            if (IsSelfOrAncestor(panelRoot.transform))
            {
                if (selfHideGroup == null)
                {
                    selfHideGroup = panelRoot.GetComponent<CanvasGroup>();
                    if (selfHideGroup == null)
                        selfHideGroup = panelRoot.AddComponent<CanvasGroup>();
                }

                selfHideGroup.alpha         = visible ? 1f : 0f;
                selfHideGroup.interactable  = visible;
                selfHideGroup.blocksRaycasts = visible;
                return;
            }

            // A CanvasGroup-os útról visszatérve is legyen látható a panel
            if (selfHideGroup != null) selfHideGroup.alpha = visible ? 1f : 0f;

            panelRoot.SetActive(visible);
        }

        // True, ha a megadott transform maga a HUD objektuma vagy annak egyik őse
        private bool IsSelfOrAncestor(Transform candidate)
        {
            for (Transform cur = transform; cur != null; cur = cur.parent)
            {
                if (cur == candidate) return true;
            }

            return false;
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

            SetPanelVisible(true);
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

            // Hullám-küldetésnél a szám-progresszió kikapcsolható — ilyenkor csak a
            // küldetés leírása marad. A gyűjtős küldetések (CollectResource) útvonala
            // változatlan, ott továbbra is kiírjuk az (x/y) állást.
            if (mission.GoalType == MissionData.MissionGoalType.SurviveWave &&
                !showProgressForSurviveWave)
            {
                descriptionText.text = mission.Description;
                return;
            }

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
            // Kikapcsolt számláló: a HandleMissionAssigned által kiírt küldetés-leírást
            // hagyjuk a helyén, nem írjuk felül élő-ellenség számmal
            if (!showProgressForSurviveWave) return;

            if (waveManager == null || descriptionText == null) return;

            descriptionText.text = $"Semmisítsd meg mind az ellenséget!\nÉlő: {waveManager.AliveEnemyCount}";
        }
    }
}
