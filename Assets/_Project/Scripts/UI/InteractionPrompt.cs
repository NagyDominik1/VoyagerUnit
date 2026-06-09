using UnityEngine;
using TMPro;
using DG.Tweening;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Kis "[F] Beszélgetés" felirat, ami az NPC felett jelenik meg, ha a játékos közel van.
    /// Egy CanvasGroup-pal rendelkező objektumra kerüljön (pl. World Space Canvas az NPC felett).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class InteractionPrompt : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private TMP_Text promptText;

        [SerializeField] private float fadeDuration = 0.2f;

        // Finom fel-le lebegés amplitúdója (lokális egységben)
        [SerializeField] private float bobAmplitude = 0.1f;

        // A lebegés sebessége
        [SerializeField] private float bobSpeed = 2f;

        // --- Belső állapot ---

        private CanvasGroup canvasGroup;
        private float originalY;
        private Tween bobTween;

        // -------------------------------------------------------

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            originalY = transform.localPosition.y;
        }

        private void Start()
        {
            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }

        // -------------------------------------------------------

        /// <summary>
        /// Megjeleníti a promptot a megadott szöveggel, és elindítja a lebegést.
        /// </summary>
        /// <param name="text">A megjelenítendő felirat.</param>
        public void Show(string text = "[F] Beszélgetés")
        {
            if (promptText != null)
                promptText.text = text;

            if (canvasGroup != null)
                canvasGroup.DOFade(1f, fadeDuration);

            StartBobbing();
        }

        /// <summary>
        /// Elhalványítja a promptot és leállítja a lebegést.
        /// </summary>
        public void Hide()
        {
            if (canvasGroup != null)
                canvasGroup.DOFade(0f, fadeDuration);

            bobTween?.Kill();
        }

        // -------------------------------------------------------

        // Végtelen, oda-vissza lebegő animációt indít az eredeti pozíció körül
        private void StartBobbing()
        {
            bobTween?.Kill();

            bobTween = transform.DOLocalMoveY(originalY + bobAmplitude, 1f / Mathf.Max(0.01f, bobSpeed))
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }
    }
}
