using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.InputSystem;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Animált dialog ablak, ami sorról sorra, typewriter effekttel mutatja a beszélgetést.
    /// A Canvas egyik gyerekére kerüljön. Egy globális példányt használjon minden NPC.
    /// </summary>
    [DisallowMultipleComponent]
    public class DialogBox : MonoBehaviour
    {
        // --- Inspector mezők ---

        // A teljes dialog root, ennek az alfáját fade-eljük
        [SerializeField] private CanvasGroup canvasGroup;

        // A panel, ami alulról becsúszik
        [SerializeField] private RectTransform dialogPanel;

        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text dialogText;

        // Kis "Press [Space] to continue" indicator (opcionális)
        [SerializeField] private GameObject continuePrompt;

        // Ennyit csúszik fel belépéskor (alulról jön be)
        [SerializeField] private float slideDistance = 100f;

        [SerializeField] private float fadeDuration = 0.3f;

        // Karakter / másodperc a typewriter effekthez
        [SerializeField] private float typewriterSpeed = 30f;

        // --- Események ---

        /// <summary>Lefut, amikor a dialog teljesen bezárult. Paraméter: a lejátszott dialog.</summary>
        public event Action<DialogData> OnDialogFinished;

        // --- Belső állapot ---

        private DialogData currentDialog;
        private int currentLineIndex;
        private bool isTyping;     // éppen fut a typewriter effekt
        private bool isOpen;
        private Tween typewriterTween;

        private float lastBlipTime;                      // mikor szólt utoljára a dialog blip
        private int lastDisplayedCharCount;              // hány karaktert írtunk ki eddig (csak új karakternél blip)
        [SerializeField] private float minBlipInterval = 0.5f;      // minimum idő két blip között (mp) → max ~2/mp

        // --- Public állapot ---

        /// <summary>True, ha a dialog ablak épp nyitva van.</summary>
        public bool IsOpen => isOpen;

        // -------------------------------------------------------

        private void Start()
        {
            if (canvasGroup != null)
                canvasGroup.alpha = 0f;

            gameObject.SetActive(false);
            isOpen = false;
        }

        private void Update()
        {
            if (!isOpen) return;

            // Space / E / F valamelyikének lenyomása lépteti a dialogot
            if (WasContinuePressed())
            {
                if (isTyping)
                    CompleteTypewriter();   // azonnal kiírjuk a teljes sort
                else
                    NextLine();             // következő sor vagy bezárás
            }
        }

        // Megnézi, hogy ebben a frame-ben lenyomták-e a továbblépés gombok valamelyikét
        private bool WasContinuePressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;

            return kb.spaceKey.wasPressedThisFrame
                || kb.eKey.wasPressedThisFrame
                || kb.fKey.wasPressedThisFrame;
        }

        // -------------------------------------------------------

        /// <summary>
        /// Megnyit és animálva megjelenít egy beszélgetést az elejétől.
        /// </summary>
        /// <param name="dialog">A megjelenítendő dialog adatai.</param>
        public void ShowDialog(DialogData dialog)
        {
            if (dialog == null) return;

            currentDialog = dialog;
            currentLineIndex = 0;

            gameObject.SetActive(true);

            if (speakerNameText != null)
                speakerNameText.text = dialog.SpeakerName;

            if (dialogText != null)
                dialogText.text = "";

            if (continuePrompt != null)
                continuePrompt.SetActive(false);

            // Kiinduló pozíció és átlátszóság a belépő animációhoz
            if (dialogPanel != null)
                dialogPanel.anchoredPosition = new Vector2(0f, -slideDistance);

            if (canvasGroup != null)
                canvasGroup.alpha = 0f;

            // Belépő animáció: fade in + felcsúszás párhuzamosan
            Sequence seq = DOTween.Sequence();

            if (canvasGroup != null)
                seq.Join(canvasGroup.DOFade(1f, fadeDuration));

            if (dialogPanel != null)
                seq.Join(dialogPanel.DOAnchorPosY(0f, fadeDuration).SetEase(Ease.OutBack));

            seq.OnComplete(() =>
            {
                isOpen = true;
                ShowCurrentLine();
            });
        }

        // -------------------------------------------------------

        // Megjeleníti az aktuális sort, vagy bezár, ha elfogytak a sorok
        private void ShowCurrentLine()
        {
            if (currentDialog == null || currentDialog.DialogLines == null
                || currentLineIndex >= currentDialog.DialogLines.Length)
            {
                CloseDialog();
                return;
            }

            if (continuePrompt != null)
                continuePrompt.SetActive(false);

            TypewriterEffect(currentDialog.DialogLines[currentLineIndex]);
        }

        // Karakterenként kiírja a megadott szöveget egy tween segítségével
        private void TypewriterEffect(string fullText)
        {
            isTyping = true;

            if (dialogText != null)
                dialogText.text = "";

            typewriterTween?.Kill();

            // Új sor kezdődik → a karakterszámláló nullázása
            lastDisplayedCharCount = 0;

            float duration = fullText.Length / Mathf.Max(1f, typewriterSpeed);

            typewriterTween = DOTween.To(() => 0, x =>
            {
                int currentChars = Mathf.RoundToInt(x);
                if (dialogText != null)
                    dialogText.text = fullText.Substring(0, Mathf.Min(currentChars, fullText.Length));

                // Blip csak akkor szól, ha ÚJ karakter jelent meg (a text még nem ért végig)
                // ÉS eltelt legalább minBlipInterval a legutolsó blip óta.
                // Így a szöveg befejeztével nem "beep-el" tovább.
                if (currentChars > lastDisplayedCharCount
                    && Time.time - lastBlipTime >= minBlipInterval
                    && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayDialogBlip();
                    lastBlipTime = Time.time;
                }
                lastDisplayedCharCount = currentChars;
            }, fullText.Length, duration)
            .OnComplete(() =>
            {
                isTyping = false;
                if (dialogText != null)
                    dialogText.text = fullText;
                if (continuePrompt != null)
                    continuePrompt.SetActive(true);
            });
        }

        // Azonnal befejezi a typewriter effektet és kiírja a teljes aktuális sort
        private void CompleteTypewriter()
        {
            typewriterTween?.Kill();

            if (dialogText != null && currentDialog != null
                && currentLineIndex < currentDialog.DialogLines.Length)
            {
                dialogText.text = currentDialog.DialogLines[currentLineIndex];
            }

            isTyping = false;

            if (continuePrompt != null)
                continuePrompt.SetActive(true);
        }

        // Lépés a következő sorra, vagy bezárás, ha nincs több
        private void NextLine()
        {
            currentLineIndex++;

            if (currentDialog == null || currentLineIndex >= currentDialog.DialogLines.Length)
                CloseDialog();
            else
                ShowCurrentLine();
        }

        // -------------------------------------------------------

        // Animálva bezárja a dialogot és kiküldi az OnDialogFinished eseményt
        private void CloseDialog()
        {
            isOpen = false;
            typewriterTween?.Kill();

            if (continuePrompt != null)
                continuePrompt.SetActive(false);

            // A dialogot egy lokális változóba mentjük, mert az OnComplete-ben már null lehet
            DialogData finished = currentDialog;

            Sequence seq = DOTween.Sequence();

            if (canvasGroup != null)
                seq.Join(canvasGroup.DOFade(0f, fadeDuration));

            if (dialogPanel != null)
                seq.Join(dialogPanel.DOAnchorPosY(-slideDistance, fadeDuration).SetEase(Ease.InBack));

            seq.OnComplete(() =>
            {
                gameObject.SetActive(false);
                OnDialogFinished?.Invoke(finished);
                currentDialog = null;
            });
        }
    }
}
