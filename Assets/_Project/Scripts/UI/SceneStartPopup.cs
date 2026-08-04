using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Jelenet-indító üzenet: a pálya betöltésekor bevillanó felirat, ami elmondja
    /// a játékosnak, mi a következő cél (pl. "Találd meg a bolygó tábornokát!").
    /// Fade-in → várakozás → fade-out, de a <see cref="dismissKey"/> (alapból F)
    /// bármikor azonnal elrejti. Teljesen önálló: nem függ semmilyen más rendszertől.
    /// </summary>
    [DisallowMultipleComponent]
    public class SceneStartPopup : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Content")]
        [Tooltip("A megjelenítendő üzenet. Csak akkor íródik ki, ha a messageText be van kötve.")]
        [SerializeField, TextArea(2, 4)] private string popupText = "Találd meg a bolygó tábornokát!";

        // Opcionális: ha nincs bekötve, a panelben lévő saját szöveg marad érvényben
        [SerializeField] private TMP_Text messageText;

        [Header("Root")]
        // A fadelendő panel. Ha üres, a saját GameObject CanvasGroup-ját használjuk.
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Timing")]
        [Tooltip("Mennyi ideig marad látható teljes átlátszatlansággal (mp).")]
        [SerializeField] private float displayDuration = 5f;

        [SerializeField] private float startDelay = 0.3f;     // késleltetés a jelenet indulása után
        [SerializeField] private float fadeInDuration = 0.4f;
        [SerializeField] private float fadeOutDuration = 0.5f;

        [Header("Input")]
        [Tooltip("Ezzel a gombbal zárható be azonnal a felirat.")]
        [SerializeField] private Key dismissKey = Key.F;

        // --- Belső állapot ---

        private Sequence sequence;      // a futó fade szekvencia
        private bool isVisible;         // igaz, amíg a felirat látszik (gombra zárható)

        // -------------------------------------------------------

        private void Awake()
        {
            // Ha nincs kézzel beállítva, a saját CanvasGroup-ot használjuk
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
        }

        private void Start()
        {
            Show();
        }

        private void OnDisable()
        {
            // A folyamatban lévő tween-t leállítjuk, hogy ne nyúljon megsemmisült objektumhoz
            sequence?.Kill();
            sequence = null;
            isVisible = false;
        }

        private void Update()
        {
            if (!isVisible) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb[dismissKey].wasPressedThisFrame)
                Dismiss();
        }

        // -------------------------------------------------------

        /// <summary>
        /// Megjeleníti a feliratot a beállított <see cref="popupText"/> tartalommal.
        /// Futó animáció esetén újraindítja.
        /// </summary>
        public void Show()
        {
            ShowMessage(popupText);
        }

        /// <summary>
        /// Megjelenít egy tetszőleges üzenetet (fade-in → várakozás → fade-out).
        /// </summary>
        /// <param name="message">A kiírandó szöveg.</param>
        public void ShowMessage(string message)
        {
            if (canvasGroup == null)
            {
                Debug.LogWarning("[SceneStartPopup] Nincs CanvasGroup beállítva — a felirat nem jelenik meg.");
                return;
            }

            // Egy esetleges korábbi animáció megszakítása
            sequence?.Kill();

            if (messageText != null)
                messageText.text = message;

            canvasGroup.gameObject.SetActive(true);
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;   // ne fogja el a kattintásokat
            canvasGroup.interactable = false;

            sequence = DOTween.Sequence();
            sequence.AppendInterval(startDelay);
            sequence.Append(canvasGroup.DOFade(1f, fadeInDuration));
            sequence.AppendCallback(() => isVisible = true);   // innentől zárható gombbal
            sequence.AppendInterval(displayDuration);
            sequence.AppendCallback(() => isVisible = false);
            sequence.Append(canvasGroup.DOFade(0f, fadeOutDuration));
            sequence.OnComplete(HandleHidden);

            // Ha a panel megsemmisül, a tween is automatikusan meghal (null ref védelem)
            sequence.SetLink(canvasGroup.gameObject);
        }

        /// <summary>
        /// Azonnal elindítja a felirat eltüntetését (a gombnyomás ezt hívja).
        /// </summary>
        public void Dismiss()
        {
            if (canvasGroup == null) return;

            isVisible = false;

            sequence?.Kill();
            sequence = DOTween.Sequence();
            sequence.Append(canvasGroup.DOFade(0f, fadeOutDuration));
            sequence.OnComplete(HandleHidden);
            sequence.SetLink(canvasGroup.gameObject);
        }

        // -------------------------------------------------------

        // A fade-out végén elrejtjük a panelt, hogy ne maradjon a hierarchiában aktívan
        private void HandleHidden()
        {
            sequence = null;
            isVisible = false;

            if (canvasGroup != null)
                canvasGroup.gameObject.SetActive(false);
        }
    }
}
