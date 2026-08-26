using System.Collections;
using UnityEngine;
using TMPro;
using DG.Tweening;
using UnityEngine.InputSystem;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Jelenet-indító intro: fekete panelen sorról sorra, typewriter effekttel kiírja
    /// az <see cref="introLines"/> szövegeit, majd az utolsó sor után fade-out-tal
    /// eltűnik, felfedve a pályát. Az interakciós gomb (F) az ÉPPEN futó sort ugorja
    /// át (nem az egész introt), így a játékos a saját tempójában olvashat.
    /// A <see cref="DialogBox"/> typewriter mintáját követi.
    /// </summary>
    [DisallowMultipleComponent]
    public class IntroSequence : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Content")]
        [Tooltip("Az egymás után megjelenő szövegsorok.")]
        [TextArea(2, 4)]
        [SerializeField] private string[] introLines;

        [Header("Timing")]
        [Tooltip("Karakter / másodperc a typewriter effekthez.")]
        [SerializeField] private float typewriterSpeed = 30f;

        [Tooltip("Mennyi ideig maradjon a képernyőn egy sor, miután végigírtuk (mp).")]
        [SerializeField] private float delayAfterEachLine = 1.5f;

        [Tooltip("Az utolsó sor után ennyit várunk, mielőtt indul a fade-out (mp).")]
        [SerializeField] private float fadeOutDelay = 1f;

        [Tooltip("A fekete panel eltűnésének hossza (mp).")]
        [SerializeField] private float fadeOutDuration = 2f;

        [Header("References")]
        [Tooltip("A fekete panel CanvasGroup-ja — ezt halványítjuk el a végén.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("A szöveget megjelenítő TMP_Text.")]
        [SerializeField] private TMP_Text textDisplay;

        [Tooltip("Az egész intro panel gyökere — a fade-out végén kikapcsoljuk.")]
        [SerializeField] private GameObject panelRoot;

        [Header("Audio (opcionális)")]
        [Tooltip("Az intro alatt szóló hang. Üresen hagyva nincs hang.")]
        [SerializeField] private AudioSource introAudioSource;

        [Tooltip("Ha be van pipálva, az intro indulásakor elindítja a fenti AudioSource-t.")]
        [SerializeField] private bool playAudioOnStart = false;

        [Header("Input")]
        [Tooltip("Ezzel a gombbal ugorható át az éppen futó sor.")]
        [SerializeField] private Key skipLineKey = Key.F;

        // --- Belső állapot ---

        private int currentLineIndex;     // hányadik sornál tartunk
        private bool isTyping;            // éppen fut a typewriter effekt
        private Tween typewriterTween;    // a futó tween, hogy skip-nél kill-elhető legyen
        private bool introFinished;       // igaz, ha a panel már eltűnt

        // --- Public állapot ---

        /// <summary>Igaz, miután az intro lefutott és a fekete panel eltűnt.</summary>
        public bool IsFinished => introFinished;

        /// <summary>A jelenleg megjelenített sor indexe (0-tól).</summary>
        public int CurrentLineIndex => currentLineIndex;

        // -------------------------------------------------------

        private void Awake()
        {
            // A panel már az első frame-en takarjon, hogy ne villanjon be a pálya
            if (panelRoot != null)
                panelRoot.SetActive(true);

            if (canvasGroup != null)
                canvasGroup.alpha = 1f;

            if (textDisplay != null)
                textDisplay.text = "";
        }

        private void Start()
        {
            if (introAudioSource != null && playAudioOnStart)
                introAudioSource.Play();

            StartCoroutine(RunIntroSequence());
        }

        private void OnDisable()
        {
            // A jelenetváltáskor ne maradjon élő tween egy megsemmisült szövegre
            typewriterTween?.Kill();
            typewriterTween = null;
        }

        // -------------------------------------------------------

        /// <summary>
        /// Végigjátssza az összes sort, majd elhalványítja a panelt.
        /// </summary>
        private IEnumerator RunIntroSequence()
        {
            // Nincs mit kiírni → azonnal fedjük fel a pályát (nem ragadunk fekete képernyőn)
            if (introLines == null || introLines.Length == 0)
            {
                Debug.LogWarning("[IntroSequence] Nincs megadva egyetlen intro sor sem — " +
                                 "a panel azonnal eltűnik.", this);
                FadeOutPanel();
                yield break;
            }

            for (int i = 0; i < introLines.Length; i++)
            {
                currentLineIndex = i;

                yield return TypewriteLine(introLines[i]);
                yield return new WaitForSeconds(delayAfterEachLine);
            }

            yield return new WaitForSeconds(fadeOutDelay);

            FadeOutPanel();
        }

        /// <summary>
        /// Karakterenként kiírja a megadott szöveget. A skip gomb lenyomására azonnal
        /// megjelenik a teljes sor, és a coroutine továbblép.
        /// </summary>
        /// <param name="fullText">A kiírandó teljes szöveg.</param>
        private IEnumerator TypewriteLine(string fullText)
        {
            if (textDisplay == null)
                yield break;

            // Üres sor esetén nincs mit animálni
            if (string.IsNullOrEmpty(fullText))
            {
                textDisplay.text = "";
                yield break;
            }

            isTyping = true;
            textDisplay.text = "";

            typewriterTween?.Kill();

            // A hossz a karakterszámból és a sebességből jön; a 0-osztás ellen Max(1f)
            float duration = fullText.Length / Mathf.Max(1f, typewriterSpeed);

            typewriterTween = DOTween.To(() => 0f, x =>
            {
                int currentChars = Mathf.Clamp(Mathf.RoundToInt(x), 0, fullText.Length);
                if (textDisplay != null)
                    textDisplay.text = fullText.Substring(0, currentChars);
            }, fullText.Length, duration)
            .SetEase(Ease.Linear)
            .OnComplete(() =>
            {
                isTyping = false;
                if (textDisplay != null)
                    textDisplay.text = fullText;
            });

            // Megvárjuk, amíg a tween végigfut VAGY a játékos átugorja a sort
            while (isTyping)
            {
                if (Keyboard.current != null && Keyboard.current[skipLineKey].wasPressedThisFrame)
                {
                    typewriterTween?.Kill();
                    typewriterTween = null;

                    textDisplay.text = fullText;
                    isTyping = false;
                    break;
                }

                yield return null;
            }
        }

        /// <summary>
        /// Elhalványítja a fekete panelt (és vele az opcionális intro hangot), majd
        /// kikapcsolja a panel gyökerét, hogy ne fogja el a kattintásokat.
        /// </summary>
        private void FadeOutPanel()
        {
            // Az intro hang a képpel együtt halkuljon el.
            // (Az AudioSource.DOFade a DOTween Audio moduljából jön — telepítve van.)
            if (introAudioSource != null && introAudioSource.isPlaying)
                introAudioSource.DOFade(0f, fadeOutDuration);

            if (canvasGroup == null)
            {
                // Nincs CanvasGroup → nem tudunk animálni, de a panelt akkor is
                // el kell tüntetni, különben fekete képernyőn ragadunk
                CompleteIntro();
                return;
            }

            canvasGroup.DOFade(0f, fadeOutDuration).OnComplete(CompleteIntro);
        }

        // A fade-out lezárása: panel ki, jelző beállítása
        private void CompleteIntro()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);

            introFinished = true;
        }
    }
}
