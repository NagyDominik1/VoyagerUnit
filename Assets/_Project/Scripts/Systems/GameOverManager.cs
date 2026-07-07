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
    /// Game Over UI megjelenítése és Restart logika. Feliratkozik a
    /// <see cref="PlayerHealth.OnPlayerDied"/> eseményre, animálva felfedi a
    /// Game Over panelt, majd R lenyomására újratölti az aktív jelenetet.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameOverManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerHealth playerHealth;          // a megfigyelt HP komponens

        [Header("Game Over UI")]
        [SerializeField] private CanvasGroup gameOverCanvasGroup;    // a Game Over panel CanvasGroup-ja
        [SerializeField] private RectTransform gameOverPanel;        // a panel RectTransform-ja (skála animáció)
        [SerializeField] private TMP_Text gameOverTitleText;         // "GAME OVER" felirat
        [SerializeField] private TMP_Text restartHintText;           // "Press R to restart"

        private bool isGameOver; // épp Game Over állapotban vagyunk-e

        private void OnEnable()
        {
            if (playerHealth != null)
                playerHealth.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
                playerHealth.OnPlayerDied -= HandlePlayerDied;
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
            // Game Over közben R → jelenet újratöltése
            if (isGameOver && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        /// <summary>A játékos halálakor meghívott eseménykezelő.</summary>
        private void HandlePlayerDied()
        {
            isGameOver = true;
            ShowGameOver();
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
