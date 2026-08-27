using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VoyagerUnit.Player;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Név bevitel popup a főmenüben: a "START GAME" gomb ezt nyitja meg, és csak az
    /// "INDÍTÁS" után töltjük be a Planet_01-et. A megadott nevet a
    /// <see cref="ScoreboardManager"/> tárolja, a futás végén ezzel kerül a ranglistára.
    ///
    /// A komponens szándékosan NEM a panel gyökerére kerül, hanem a Canvas-ra: a panel
    /// csukott állapotban inaktív, ott a listenerek és a tween-ek nem futnának.
    /// </summary>
    [DisallowMultipleComponent]
    public class NameInputPanel : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Root")]
        [Tooltip("A popup gyökere — a jelenetben alapból INAKTÍV legyen.")]
        [SerializeField] private GameObject panelRoot;

        [Tooltip("A fade animációhoz. Ha üres, a panelRoot CanvasGroup-ját használjuk.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Input")]
        [SerializeField] private TMP_InputField nameInputField;

        [Header("Buttons")]
        [Tooltip("Az 'INDÍTÁS' gomb — ez tölti be a játék-jelenetet.")]
        [SerializeField] private Button startButton;

        [Tooltip("A 'MÉGSE' gomb — csak bezárja a panelt.")]
        [SerializeField] private Button cancelButton;

        [Header("Animation")]
        [SerializeField] private float fadeDuration = 0.3f;

        [Header("Scene")]
        [SerializeField] private string planet01SceneName = "Planet_01";

        // --- Belső állapot ---

        private bool listenersBound;

        // Igaz, amíg a jelenetbetöltés fade-outja fut — hogy dupla kattintásra
        // ne induljon el kétszer a LoadScene
        private bool isStarting;

        /// <summary>Igaz, ha a popup éppen nyitva van.</summary>
        public bool IsOpen { get; private set; }

        // -------------------------------------------------------

        private void Awake()
        {
            Initialize();
        }

        private void OnDestroy()
        {
            UnbindListeners();

            if (canvasGroup != null)
                canvasGroup.DOKill();
        }

        // -------------------------------------------------------

        /// <summary>
        /// Kódból való bekötés (a procedurálisan felépített főmenühöz). Inspector-os
        /// használatnál nem kell hívni — ott az <see cref="Awake"/> mindent elintéz.
        /// </summary>
        public void Configure(GameObject root, CanvasGroup group, TMP_InputField input,
            Button start, Button cancel, string sceneName)
        {
            UnbindListeners();

            panelRoot = root;
            canvasGroup = group;
            nameInputField = input;
            startButton = start;
            cancelButton = cancel;

            if (!string.IsNullOrEmpty(sceneName))
                planet01SceneName = sceneName;

            Initialize();
        }

        // -------------------------------------------------------

        /// <summary>Megnyitja a név bevitel panelt (fade-in).</summary>
        public void Show()
        {
            if (panelRoot == null || canvasGroup == null)
            {
                Debug.LogWarning("[NameInputPanel] Nincs bekötve panelRoot vagy CanvasGroup — " +
                                 "a panel nem nyitható.");
                return;
            }

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            panelRoot.SetActive(true);
            IsOpen = true;

            // Az előző futás nevével töltjük fel, hogy ne kelljen újra begépelni
            if (nameInputField != null)
            {
                string saved = ScoreboardManager.GetPlayerName();
                nameInputField.text = saved == ScoreboardManager.DEFAULT_PLAYER_NAME ? string.Empty : saved;

                // Fókusz a mezőre, hogy azonnal lehessen gépelni
                nameInputField.Select();
                nameInputField.ActivateInputField();
            }

            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;

            canvasGroup.DOFade(1f, fadeDuration).SetLink(panelRoot);
        }

        /// <summary>Bezárja a panelt (fade-out, majd a gyökér deaktiválása).</summary>
        public void Hide()
        {
            if (panelRoot == null || canvasGroup == null) return;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            IsOpen = false;

            if (nameInputField != null)
                nameInputField.DeactivateInputField();

            canvasGroup.DOKill();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            // Lokális referencia: az OnComplete akkor is a helyes objektumot kapja,
            // ha közben a mező megváltozna
            GameObject root = panelRoot;
            canvasGroup.DOFade(0f, fadeDuration)
                       .OnComplete(() => root.SetActive(false))
                       .SetLink(root);
        }

        // -------------------------------------------------------

        // Alaphelyzet: referenciák pótlása, gombok bekötése, panel bezárása.
        // Idempotens — a Configure újrahívhatja duplázás nélkül.
        private void Initialize()
        {
            if (canvasGroup == null && panelRoot != null)
                canvasGroup = panelRoot.GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                canvasGroup.DOKill();
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }

            if (panelRoot != null)
                panelRoot.SetActive(false);

            IsOpen = false;
            isStarting = false;

            if (startButton != null)
                startButton.onClick.AddListener(OnStartClicked);

            if (cancelButton != null)
                cancelButton.onClick.AddListener(Hide);

            // Enter is indítson — a mezőben gépelés után kézenfekvő
            if (nameInputField != null)
                nameInputField.onSubmit.AddListener(HandleSubmit);

            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!listenersBound) return;

            if (startButton != null)
                startButton.onClick.RemoveListener(OnStartClicked);

            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(Hide);

            if (nameInputField != null)
                nameInputField.onSubmit.RemoveListener(HandleSubmit);

            listenersBound = false;
        }

        // A TMP_InputField.onSubmit string paramétert ad — csak továbbhívunk
        private void HandleSubmit(string _)
        {
            OnStartClicked();
        }

        // -------------------------------------------------------

        /// <summary>
        /// "INDÍTÁS": elmenti a nevet, nullázza a futás-szintű perzisztens állapotot,
        /// majd betölti a játék-jelenetet.
        /// </summary>
        public void OnStartClicked()
        {
            if (isStarting) return;   // a fade-out alatt ne induljon másodszor
            isStarting = true;

            string playerName = nameInputField != null ? nameInputField.text : string.Empty;
            if (string.IsNullOrWhiteSpace(playerName))
                playerName = ScoreboardManager.DEFAULT_PLAYER_NAME;
            else
                playerName = playerName.Trim();

            ScoreboardManager.SetPlayerName(playerName);
            Debug.Log($"[NameInputPanel] Játékosnév: {playerName} — indul a(z) {planet01SceneName}.");

            // Új játék: az előző futásból ne maradjon aktív pajzs, se kill/idő adat
            PlayerShield.ResetPersistentState();
            GameStatsTracker.ResetPersistentState();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            if (nameInputField != null)
                nameInputField.DeactivateInputField();

            // Fade-out, majd jelenetbetöltés (ha nincs group, azonnal töltünk)
            if (canvasGroup != null)
            {
                canvasGroup.DOKill();
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                canvasGroup.DOFade(0f, fadeDuration)
                           .OnComplete(LoadGameScene)
                           .SetLink(canvasGroup.gameObject);
            }
            else
            {
                LoadGameScene();
            }
        }

        private void LoadGameScene()
        {
            SceneManager.LoadScene(planet01SceneName);
        }
    }
}
