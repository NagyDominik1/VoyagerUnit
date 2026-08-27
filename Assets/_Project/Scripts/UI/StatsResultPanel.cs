using DG.Tweening;
using TMPro;
using UnityEngine;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Játék végi összegző panel: megmutatja a megölt ellenségek számát és a
    /// teljesítési időt a <see cref="GameStatsTracker"/> adataiból. A záró dialog
    /// után az <see cref="NPC"/> hívja meg a <see cref="Show"/> metódust; a főmenübe
    /// való visszatérést továbbra is az NPC kezeli (M gomb).
    /// </summary>
    [DisallowMultipleComponent]
    public class StatsResultPanel : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Root")]
        [Tooltip("A panel gyökere — a jelenetben alapból INAKTÍV legyen.")]
        [SerializeField] private GameObject panelRoot;

        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Texts")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text killedText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text hintText;

        [Header("Content")]
        [SerializeField] private string titleMessage = "KÜLDETÉS TELJESÍTVE!";
        [SerializeField] private string hintMessage = "Nyomd meg az M gombot a folytatáshoz";

        [Header("Data")]
        [SerializeField] private GameStatsTracker gameStats;

        [Header("Animation")]
        [SerializeField] private float fadeDuration = 0.5f;

        [Tooltip("A sorok egymás utáni megjelenésének késleltetése (mp).")]
        [SerializeField] private float lineStagger = 0.25f;

        // --- Belső állapot ---

        // Igaz, ha ezt a futást már felvettük a ranglistára (duplikátum védelem)
        private bool scoreSaved;

        // -------------------------------------------------------

        private void Awake()
        {
            // Ha nincs kézzel beállítva, a saját CanvasGroup-ot használjuk
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
        }

        private void OnDisable()
        {
            // A futó tween-eket leállítjuk (null reference védelem)
            if (canvasGroup != null)
                canvasGroup.DOKill();
        }

        // -------------------------------------------------------

        /// <summary>
        /// Megjeleníti az összegző panelt, és kiírja rá az aktuális statisztikákat.
        /// Egyúttal leállítja a <see cref="GameStatsTracker"/> időmérését, hogy a
        /// kijelzett idő a teljesítés pillanatát mutassa.
        /// </summary>
        public void Show()
        {
            if (panelRoot != null)
                panelRoot.SetActive(true);

            // --- Statisztikák kiolvasása ---
            if (gameStats != null)
            {
                // Az idő itt fagy be — innentől a kiírt érték nem változik
                gameStats.StopTracking();

                if (killedText != null)
                    killedText.text = $"Megölt ellenségek: {gameStats.KilledEnemies}";

                if (timeText != null)
                    timeText.text = $"Idő: {gameStats.GetFormattedTime()}";

                // A futás felkerül a ranglistára. Ide csak akkor jutunk el, ha a játékos
                // TÉNYLEG végigvitte a történetet (a záró dialog után az NPC hívja a Show-t),
                // így elrontott run (halál, bázis megsemmisülés) nem kerül mentésre.
                SaveToScoreboard();
            }
            else
            {
                Debug.LogWarning("[StatsResultPanel] Nincs bekötve GameStatsTracker — " +
                                 "a statisztika sorok üresen maradnak.");
            }

            // --- Statikus szövegek ---
            if (titleText != null)
                titleText.text = titleMessage;

            if (hintText != null)
                hintText.text = hintMessage;

            // --- Megjelenés animáció ---
            if (canvasGroup == null) return;

            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;   // ne fogja el a bemenetet
            canvasGroup.interactable = false;

            canvasGroup.DOFade(1f, fadeDuration).SetLink(canvasGroup.gameObject);

            // A sorok egymás után "úsznak be" — kis dráma a lezáráshoz
            AnimateLine(killedText, fadeDuration);
            AnimateLine(timeText, fadeDuration + lineStagger);
            AnimateLine(hintText, fadeDuration + lineStagger * 2f);
        }

        /// <summary>Elrejti a panelt (pl. ha mégsem a stats lezárást használjuk).</summary>
        public void Hide()
        {
            if (canvasGroup != null)
                canvasGroup.DOKill();

            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        // -------------------------------------------------------

        /// <summary>
        /// A befejezett futás rögzítése a ranglistán a MainMenu-ben megadott névvel.
        /// Futásonként csak egyszer ment (<see cref="scoreSaved"/>), így ha a
        /// <see cref="Show"/> valamiért többször futna le, nem lesz duplikált rekord.
        /// </summary>
        private void SaveToScoreboard()
        {
            if (scoreSaved || gameStats == null) return;

            scoreSaved = true;

            ScoreboardEntry entry = new ScoreboardEntry
            {
                playerName = ScoreboardManager.GetPlayerName(),
                timeSeconds = gameStats.ElapsedSeconds,
                killedEnemies = gameStats.KilledEnemies,
                dateIso = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };

            ScoreboardManager.AddEntry(entry);

            Debug.Log($"[Scoreboard] Új rekord mentve: {entry.playerName} " +
                      $"- {entry.GetFormattedTime()} - {entry.killedEnemies} kill");
        }

        // -------------------------------------------------------

        // Egy szövegsor késleltetett fade-in-je (alpha 0 → 1).
        // Szándékosan a generikus DOTween.To-t használjuk a TMP_Text.DOFade helyett:
        // az utóbbihoz a DOTween TextMeshPro modulja kellene, ami nincs telepítve.
        private void AnimateLine(TMP_Text text, float delay)
        {
            if (text == null) return;

            text.DOKill();
            text.alpha = 0f;

            DOTween.To(() => text.alpha, value => text.alpha = value, 1f, 0.4f)
                   .SetDelay(delay)
                   .SetTarget(text)              // hogy a text.DOKill() elérje
                   .SetLink(text.gameObject);
        }
    }
}
