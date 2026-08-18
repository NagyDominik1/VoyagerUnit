using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VoyagerUnit.Player;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Game Over UI megjelenítése és Restart logika. Kétféle Game Over típust kezel,
    /// külön felirattal és külön restart-útvonallal:
    /// <list type="bullet">
    /// <item>JÁTÉKOS HALÁL (<see cref="PlayerHealth.OnPlayerDied"/>) — teljes újrakezdés:
    /// opcionális pajzs-reset + a <c>playerDeathScene</c> betöltése.</item>
    /// <item>BÁZIS PUSZTULÁS (<see cref="PowerGenerator.OnDestroyed"/>, csak tower defense
    /// pályán) — csak az adott pálya újratöltése, a perzisztens állapot megmarad.</item>
    /// </list>
    /// A restart mindkét esetben R lenyomására indul. A <c>Time.timeScale</c>-hez
    /// szándékosan nem nyúlunk, hogy a <see cref="GameStatsTracker"/> tovább számoljon.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameOverManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerHealth playerHealth;          // a megfigyelt HP komponens
        [SerializeField] private PowerGenerator powerGenerator;      // opcionális: a védendő bázis (null → nincs bázis-vesztés)

        [Header("Game Over UI")]
        [SerializeField] private CanvasGroup gameOverCanvasGroup;    // a Game Over panel CanvasGroup-ja
        [SerializeField] private RectTransform gameOverPanel;        // a panel RectTransform-ja (skála animáció)
        [SerializeField] private TMP_Text gameOverTitleText;         // "GAME OVER" felirat
        [SerializeField] private TMP_Text restartHintText;           // "Press R to restart"

        [Header("Titles (üres → a felirat marad, ami az Inspectorban van)")]
        [SerializeField] private string gameOverTitle = "MEGHALTÁL - R = Új játék";           // a játékos halálakor kiírt cím
        [SerializeField] private string baseDestroyedTitle = "BÁZIS ELPUSZTULT - R = Újra próbálod"; // a bázis pusztulásakor kiírt cím

        [Header("Restart")]
        [Tooltip("Játékos halálakor betöltendő jelenet. Üres → az aktuális jelenet töltődik újra (régi viselkedés).")]
        [SerializeField] private string playerDeathScene = "Planet_01";
        [Tooltip("A bázis pusztulásakor betöltendő jelenet. Üres → az aktuális jelenet töltődik újra.")]
        [SerializeField] private string baseDestroyScene = "";
        [Tooltip("Játékos halálakor nullázza a perzisztens pajzs-állapotot (teljes újrakezdés).")]
        [SerializeField] private bool resetShieldOnPlayerDeath = true;

        private bool isGameOver;        // épp Game Over állapotban vagyunk-e
        private Action restartAction;   // az aktuális Game Over típushoz tartozó restart útvonal

        private void OnEnable()
        {
            if (playerHealth != null)
                playerHealth.OnPlayerDied += HandlePlayerDied;

            if (powerGenerator != null)
                powerGenerator.OnDestroyed += HandlePowerGeneratorDestroyed;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
                playerHealth.OnPlayerDied -= HandlePlayerDied;

            if (powerGenerator != null)
                powerGenerator.OnDestroyed -= HandlePowerGeneratorDestroyed;
        }

        private void Start()
        {
            // Indításkor a Game Over panel rejtve van
            if (gameOverCanvasGroup != null)
            {
                gameOverCanvasGroup.alpha = 0f;
                gameOverCanvasGroup.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            // Game Over közben R → a Game Over típusához tartozó restart útvonal
            if (isGameOver && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                restartAction?.Invoke();
            }
        }

        /// <summary>
        /// A játékos halálakor meghívott eseménykezelő — TÍPUS 1: teljes újrakezdés.
        /// A perzisztens pajzs-állapot nullázódik, és a <c>playerDeathScene</c> töltődik be.
        /// </summary>
        private void HandlePlayerDied()
        {
            TriggerGameOver(gameOverTitle, RestartAfterPlayerDeath);
        }

        /// <summary>
        /// A bázis (PowerGenerator) elpusztulásakor meghívott eseménykezelő — TÍPUS 2:
        /// csak az adott pálya indul újra, a perzisztens állapot (pajzs, arany kristály) megmarad.
        /// Csak akkor fut, ha a <c>powerGenerator</c> mező be van kötve.
        /// </summary>
        private void HandlePowerGeneratorDestroyed()
        {
            TriggerGameOver(baseDestroyedTitle, RestartAfterBaseDestroyed);
        }

        /// <summary>
        /// Közös Game Over belépési pont. Az első kiváltó ok nyer — ha a bázis
        /// és a játékos is elpusztul, nem indul újra az animáció, és az elsőként
        /// beállított restart útvonal marad érvényben.
        /// </summary>
        /// <param name="title">A kiírandó cím; üres string esetén a felirat változatlan marad.</param>
        /// <param name="restart">Az R lenyomására végrehajtandó restart útvonal.</param>
        private void TriggerGameOver(string title, Action restart)
        {
            if (isGameOver)
                return;

            isGameOver = true;
            restartAction = restart;

            // Üres cím → nem nyúlunk a szöveghez (a régi, Inspectorban beállított felirat marad)
            if (gameOverTitleText != null && !string.IsNullOrEmpty(title))
                gameOverTitleText.text = title;

            ShowGameOver();
        }

        // -------------------------------------------------------

        /// <summary>
        /// TÍPUS 1 restart: opcionális pajzs-reset, majd a <c>playerDeathScene</c>
        /// betöltése. Üres mező esetén az aktuális jelenet töltődik újra (régi viselkedés).
        /// </summary>
        private void RestartAfterPlayerDeath()
        {
            if (resetShieldOnPlayerDeath)
                PlayerShield.ResetPersistentState();

            // Játékos halál = teljes új játék → a timer és a killcounter is nullázódik
            GameStatsTracker.ResetPersistentState();

            LoadSceneOrReload(playerDeathScene);
        }

        /// <summary>
        /// TÍPUS 2 restart: a <c>baseDestroyScene</c> betöltése, üres mező esetén az
        /// aktuális jelenet újratöltése. A perzisztens állapotot szándékosan nem nyúljuk.
        /// </summary>
        private void RestartAfterBaseDestroyed()
        {
            LoadSceneOrReload(baseDestroyScene);
        }

        // Betölti a megadott jelenetet; üres név esetén az aktuálisat tölti újra
        private void LoadSceneOrReload(string sceneName)
        {
            SceneManager.LoadScene(string.IsNullOrEmpty(sceneName)
                ? SceneManager.GetActiveScene().name
                : sceneName);
        }

        /// <summary>
        /// Megjeleníti a Game Over panelt egy fade + scale (OutBack) animációval.
        /// </summary>
        private void ShowGameOver()
        {
            if (gameOverCanvasGroup == null)
                return;

            gameOverCanvasGroup.gameObject.SetActive(true);
            gameOverCanvasGroup.alpha = 0f;

            if (gameOverPanel != null)
                gameOverPanel.localScale = Vector3.zero;

            // Párhuzamos fade + scale a megjelenéshez
            Sequence seq = DOTween.Sequence();
            seq.Append(gameOverCanvasGroup.DOFade(1f, 0.5f));
            if (gameOverPanel != null)
                seq.Join(gameOverPanel.DOScale(1f, 0.5f).SetEase(Ease.OutBack));
        }
    }
}
