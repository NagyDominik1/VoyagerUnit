using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Ranglista popup a főmenüben: a "SCOREBOARD" gombra megnyílik a top 10 futás
    /// (# | Név | Idő | Killek | Dátum), idő szerint növekvő sorrendben. A sorokat a
    /// <see cref="entryRowTemplate"/> klónozásával építi fel a
    /// <see cref="ScoreboardManager"/> által betöltött adatokból.
    ///
    /// A komponens a Canvas-ra kerül, nem a panel gyökerére: a panel csukott állapotban
    /// inaktív, ott a gomb-listenerek és a tween-ek nem futnának.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScoreboardPanel : MonoBehaviour
    {
        // A sor-sablon gyerek-szövegeinek elvárt nevei. A klónon belül ezek alapján
        // keressük meg az oszlopokat; ha egyik sem talál, a gyerek-sorrend dönt.
        private const string RANK_LABEL_NAME  = "RankLabel";
        private const string NAME_LABEL_NAME  = "NameLabel";
        private const string TIME_LABEL_NAME  = "TimeLabel";
        private const string KILLS_LABEL_NAME = "KillsLabel";
        private const string DATE_LABEL_NAME  = "DateLabel";

        // --- Inspector mezők ---

        [Header("Root")]
        [Tooltip("A popup gyökere — a jelenetben alapból INAKTÍV legyen.")]
        [SerializeField] private GameObject panelRoot;

        [Tooltip("A fade animációhoz. Ha üres, a panelRoot CanvasGroup-ját használjuk.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Buttons")]
        [Tooltip("A MainMenu 'SCOREBOARD' gombja. Ha üres, a panel csak kódból nyitható.")]
        [SerializeField] private Button openButton;

        [Tooltip("A panelen lévő 'BEZÁRÁS' gomb.")]
        [SerializeField] private Button closeButton;

        [Tooltip("A 'REKORDOK TÖRLÉSE' gomb — két kattintás kell hozzá (megerősítés).")]
        [SerializeField] private Button resetButton;

        [Header("Entries")]
        [Tooltip("VerticalLayoutGroup-os konténer — ide kerülnek a legenerált sorok.")]
        [SerializeField] private Transform entriesContainer;

        [Tooltip("Egy sor sablonja (5 TMP_Text gyerekkel) — alapból INAKTÍV.")]
        [SerializeField] private GameObject entryRowTemplate;

        [Tooltip("Opcionális: üres ranglista esetén megjelenő felirat.")]
        [SerializeField] private TMP_Text emptyStateText;

        [Header("Content")]
        [SerializeField] private string emptyStateMessage = "Még nincs rekord!";
        [SerializeField] private string resetButtonLabel = "REKORDOK TÖRLÉSE";
        [SerializeField] private string resetConfirmLabel = "BIZTOS? KATTINTS ÚJRA";

        [Tooltip("Ennyi mp után áll vissza a törlés gomb alaphelyzetbe, ha nem erősítik meg.")]
        [SerializeField] private float resetConfirmTimeout = 3f;

        [Header("Animation")]
        [SerializeField] private float fadeDuration = 0.3f;

        // --- Belső állapot ---

        private readonly List<GameObject> spawnedRows = new List<GameObject>();

        private bool listenersBound;

        // A törlés gomb megerősítésre vár (első kattintás megtörtént)
        private bool resetConfirmPending;

        // A megerősítés visszaszámlálója — a Hide/újra megnyitás leállítja
        private Coroutine resetConfirmRoutine;

        // A reset gomb felirata, hogy a megerősítés szövegét oda tudjuk írni
        private TMP_Text resetButtonLabelText;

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
        public void Configure(GameObject root, CanvasGroup group, Button open, Button close,
            Button reset, Transform container, GameObject rowTemplate, TMP_Text emptyText)
        {
            UnbindListeners();

            panelRoot = root;
            canvasGroup = group;
            openButton = open;
            closeButton = close;
            resetButton = reset;
            entriesContainer = container;
            entryRowTemplate = rowTemplate;
            emptyStateText = emptyText;

            Initialize();
        }

        // -------------------------------------------------------

        /// <summary>Megnyitja a ranglistát és újraépíti a sorokat a mentett adatokból.</summary>
        public void OpenPanel()
        {
            if (panelRoot == null || canvasGroup == null)
            {
                Debug.LogWarning("[ScoreboardPanel] Nincs bekötve panelRoot vagy CanvasGroup — " +
                                 "a panel nem nyitható.");
                return;
            }

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            panelRoot.SetActive(true);
            IsOpen = true;

            // Minden nyitáskor friss adat — közben lehetett új futás vagy reset
            BuildEntries();
            CancelResetConfirm();

            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;

            canvasGroup.DOFade(1f, fadeDuration).SetLink(panelRoot);
        }

        /// <summary>Bezárja a ranglistát (fade-out, majd a gyökér deaktiválása).</summary>
        public void ClosePanel()
        {
            if (panelRoot == null || canvasGroup == null) return;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            IsOpen = false;
            CancelResetConfirm();

            canvasGroup.DOKill();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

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

            // A sablon soha nem látszik — csak klónozzuk
            if (entryRowTemplate != null)
                entryRowTemplate.SetActive(false);

            if (panelRoot != null)
                panelRoot.SetActive(false);

            IsOpen = false;

            // A reset gomb feliratát a megerősítéshez cserélgetjük — az eredeti szöveget
            // magáról a gombról vesszük át, hogy a visszaállítás bármilyen feliratnál jó legyen
            if (resetButton != null)
            {
                resetButtonLabelText = resetButton.GetComponentInChildren<TMP_Text>(true);

                if (resetButtonLabelText != null && !string.IsNullOrEmpty(resetButtonLabelText.text))
                    resetButtonLabel = resetButtonLabelText.text;
            }

            resetConfirmPending = false;

            if (openButton != null)
                openButton.onClick.AddListener(OpenPanel);

            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePanel);

            if (resetButton != null)
                resetButton.onClick.AddListener(OnResetClicked);

            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!listenersBound) return;

            if (openButton != null)
                openButton.onClick.RemoveListener(OpenPanel);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(ClosePanel);

            if (resetButton != null)
                resetButton.onClick.RemoveListener(OnResetClicked);

            listenersBound = false;
        }

        // -------------------------------------------------------

        /// <summary>
        /// Újraépíti a lista sorait a lemezről betöltött adatokból.
        /// Üres ranglistánál az <see cref="emptyStateText"/> jelenik meg helyettük.
        /// </summary>
        public void BuildEntries()
        {
            ClearEntries();

            ScoreboardData data = ScoreboardManager.Load();
            List<ScoreboardEntry> entries = data != null ? data.entries : null;

            if (entries == null || entries.Count == 0)
            {
                if (emptyStateText != null)
                {
                    emptyStateText.text = emptyStateMessage;
                    emptyStateText.gameObject.SetActive(true);
                }

                return;
            }

            if (emptyStateText != null)
                emptyStateText.gameObject.SetActive(false);

            if (entriesContainer == null || entryRowTemplate == null)
            {
                Debug.LogWarning("[ScoreboardPanel] Hiányzik az entriesContainer vagy az " +
                                 "entryRowTemplate — a lista üresen marad.");
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                ScoreboardEntry entry = entries[i];
                if (entry == null) continue;

                GameObject row = Instantiate(entryRowTemplate, entriesContainer);
                row.name = $"ScoreRow_{i + 1}";
                row.SetActive(true);

                ApplyEntry(row.transform, entry, i + 1);
                spawnedRows.Add(row);
            }
        }

        // Egy sor 5 oszlopának feltöltése
        private void ApplyEntry(Transform row, ScoreboardEntry entry, int rank)
        {
            TMP_Text[] labels = row.GetComponentsInChildren<TMP_Text>(true);

            SetLabel(labels, RANK_LABEL_NAME,  0, $"#{rank}");
            SetLabel(labels, NAME_LABEL_NAME,  1, entry.playerName);
            SetLabel(labels, TIME_LABEL_NAME,  2, entry.GetFormattedTime());
            SetLabel(labels, KILLS_LABEL_NAME, 3, entry.killedEnemies.ToString());
            SetLabel(labels, DATE_LABEL_NAME,  4, entry.dateIso);
        }

        // Először név szerint keressük az oszlopot; ha a sablon másképp van elnevezve,
        // a gyerek-sorrend (fallbackIndex) dönt — így kézzel épített sor is működik.
        private void SetLabel(TMP_Text[] labels, string targetName, int fallbackIndex, string value)
        {
            if (labels == null || labels.Length == 0) return;

            TMP_Text target = null;

            foreach (TMP_Text label in labels)
            {
                if (label != null && label.name == targetName)
                {
                    target = label;
                    break;
                }
            }

            if (target == null && fallbackIndex < labels.Length)
                target = labels[fallbackIndex];

            if (target == null) return;

            target.text = value ?? string.Empty;
            target.gameObject.SetActive(true);
        }

        // A generált sorok eltakarítása (a sablonhoz nem nyúlunk)
        private void ClearEntries()
        {
            foreach (GameObject row in spawnedRows)
            {
                if (row == null) continue;

                if (Application.isPlaying)
                    Destroy(row);
                else
                    DestroyImmediate(row);
            }

            spawnedRows.Clear();
        }

        // -------------------------------------------------------

        /// <summary>
        /// "REKORDOK TÖRLÉSE": az első kattintás csak megerősítést kér (a gomb felirata
        /// átvált), a másodikra törlődik a ranglista. Így nem kell külön dialog objektum.
        /// </summary>
        public void OnResetClicked()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            // Első kattintás: megerősítés kérése
            if (!resetConfirmPending)
            {
                resetConfirmPending = true;

                if (resetButtonLabelText != null)
                    resetButtonLabelText.text = resetConfirmLabel;

                if (resetConfirmRoutine != null)
                    StopCoroutine(resetConfirmRoutine);

                if (gameObject.activeInHierarchy)
                    resetConfirmRoutine = StartCoroutine(ResetConfirmTimeout());

                return;
            }

            // Második kattintás: tényleges törlés
            CancelResetConfirm();

            ScoreboardManager.ResetScoreboard();
            BuildEntries();

            Debug.Log("[ScoreboardPanel] A ranglista törölve.");
        }

        // Ha nem érkezik megerősítés, a gomb visszaáll az eredeti feliratra
        private System.Collections.IEnumerator ResetConfirmTimeout()
        {
            yield return new WaitForSecondsRealtime(resetConfirmTimeout);
            CancelResetConfirm();
        }

        // Megerősítés-várakozás megszakítása + a gomb felirat visszaállítása
        private void CancelResetConfirm()
        {
            if (resetConfirmRoutine != null)
            {
                StopCoroutine(resetConfirmRoutine);
                resetConfirmRoutine = null;
            }

            resetConfirmPending = false;

            if (resetButtonLabelText != null)
                resetButtonLabelText.text = resetButtonLabel;
        }
    }
}
