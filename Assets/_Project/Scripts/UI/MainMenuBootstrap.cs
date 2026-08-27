using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;
using DG.Tweening;
using VoyagerUnit.Player;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Procedurális főmenü: a teljes MainMenu UI-t kódból, futásidőben építi fel
    /// (Canvas, cím, subtitle, Start/Exit gombok, verzió felirat), így nem kell
    /// Unity-ben kézzel összerakni. Egy üres GameObject-re kerül; Awake-ben generál.
    /// A csillagos háttér külön van beállítva — ez a script nem nyúl hozzá.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenuBootstrap : MonoBehaviour
    {
        [Header("Texts")]
        [SerializeField] private string titleText = "VOYAGER UNIT";
        [SerializeField] private string subtitleText = "Sci-Fi Exploration";
        [SerializeField] private string startButtonText = "START GAME";
        [SerializeField] private string scoreboardButtonText = "SCOREBOARD";
        [SerializeField] private string controlsButtonText = "CONTROLS";
        [SerializeField] private string exitButtonText = "EXIT";
        [SerializeField] private string versionText = "Diplomamunka 2026 - v0.9";

        [Header("Name Input Panel")]
        [Tooltip("Ha ki van kapcsolva, a START GAME a régi módon azonnal betölti a pályát.")]
        [SerializeField] private bool showNameInput = true;

        [SerializeField] private string nameInputTitleText = "Add meg a neved:";
        [SerializeField] private string nameInputPlaceholderText = "Játékos neve...";
        [SerializeField] private string nameInputStartButtonText = "INDÍTÁS";
        [SerializeField] private string nameInputCancelButtonText = "MÉGSE";

        [Tooltip("A név maximális hossza karakterben.")]
        [SerializeField] private int nameInputCharacterLimit = 16;

        [Header("Scoreboard Panel")]
        [Tooltip("Ha ki van kapcsolva, a menü a régi módon épül fel (nincs SCOREBOARD gomb és popup).")]
        [SerializeField] private bool showScoreboardButton = true;

        [SerializeField] private string scoreboardTitleText = "REKORDOK";
        [SerializeField] private string scoreboardCloseButtonText = "BEZÁRÁS";
        [SerializeField] private string scoreboardResetButtonText = "REKORDOK TÖRLÉSE";
        [SerializeField] private string scoreboardEmptyText = "Még nincs rekord!";

        [Header("Controls Panel")]
        [Tooltip("Ha ki van kapcsolva, a menü a régi módon épül fel (nincs CONTROLS gomb és popup).")]
        [SerializeField] private bool showControlsButton = true;

        [SerializeField] private string controlsTitleText = "IRÁNYÍTÁS";
        [SerializeField] private string controlsCloseButtonText = "BEZÁRÁS";

        [Tooltip("A billentyű-lista sorai. Üresen hagyva az alapértelmezett lista generálódik.")]
        [SerializeField] private ControlsPanel.ControlEntry[] controlEntries = new ControlsPanel.ControlEntry[0];

        // A billentyű-oszlop kiemelő színe (sárga), hogy elváljon a művelet nevétől
        [SerializeField] private Color controlsKeyColor = new Color(255f / 255f, 210f / 255f, 80f / 255f, 1f);

        [Header("Scene")]
        [SerializeField] private string gameSceneName = "Planet_01"; // a betöltendő játék-jelenet

        [Header("Colors")]
        [SerializeField] private Color titleColor = new Color(100f / 255f, 200f / 255f, 255f / 255f, 1f);      // cián/kék
        [SerializeField] private Color buttonColor = new Color(30f / 255f, 50f / 255f, 80f / 255f, 220f / 255f); // sötét sci-fi
        [SerializeField] private Color buttonHoverColor = new Color(60f / 255f, 100f / 255f, 150f / 255f, 1f);   // hover világosabb

        [Header("Animation")]
        [SerializeField] private float fadeInDuration = 1f; // a menü fade-in ideje (mp)

        // A menü Canvas-ának CanvasGroup-ja — a fade in/out ezen keresztül megy.
        // Külön mezőben tároljuk, mert a Canvas nem ezen a GameObject-en van.
        private CanvasGroup menuCanvasGroup;

        // A név bevitel popup — a START GAME ezt nyitja meg. Null, ha a
        // showNameInput ki van kapcsolva (ilyenkor marad a régi, közvetlen indítás).
        private NameInputPanel nameInputPanel;

        // A gombok függőleges osztásköze, illetve az első gomb magassága
        private const float BUTTON_START_Y = -80f;
        private const float BUTTON_STEP_Y = 110f;

        private void Awake()
        {
            // EventSystem ellenőrzés — ha nincs a jelenetben, létrehoz egyet,
            // hogy a gombok kattinthatóak legyenek kézi beállítás nélkül.
            if (EventSystem.current == null)
            {
                GameObject eventSystemGO = new GameObject("EventSystem");
                eventSystemGO.AddComponent<EventSystem>();

                // A projekt az új Input System-et használja, ezért az
                // InputSystemUIInputModule kell (nem a régi StandaloneInputModule).
                eventSystemGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            BuildMenu();
        }

        // A teljes menü UI felépítése kódból
        private void BuildMenu()
        {
            // 1) Canvas (Screen Space - Overlay) + skálázás
            GameObject canvasGO = new GameObject("MenuCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // 2) CanvasGroup a fade-in-hez (0 alfáról indul)
            menuCanvasGroup = canvasGO.AddComponent<CanvasGroup>();
            menuCanvasGroup.alpha = 0f;

            Transform canvasTransform = canvasGO.transform;

            // 3) Cím — nagy, kék, bold
            CreateText(canvasTransform, titleText, new Vector2(0f, 200f),
                new Vector2(1200f, 180f), 140, titleColor, true);

            // 4) Subtitle — halvány szürke
            CreateText(canvasTransform, subtitleText, new Vector2(0f, 60f),
                new Vector2(800f, 60f), 40, new Color(200f / 255f, 200f / 255f, 200f / 255f, 200f / 255f));

            // 5-7) Gombok fentről lefelé: START → SCOREBOARD → CONTROLS → EXIT.
            // A nextButtonY futó érték miatt a kikapcsolt gombok helye nem marad üresen.
            float nextButtonY = BUTTON_START_Y;

            // 5) Start gomb
            CreateButton(canvasTransform, startButtonText, new Vector2(0f, nextButtonY),
                new Vector2(400f, 80f), OnStartClicked);
            nextButtonY -= BUTTON_STEP_Y;

            // 6) Scoreboard gomb (opcionális) — a callback-et a ScoreboardPanel köti be
            Button scoreboardButton = null;
            if (showScoreboardButton)
            {
                scoreboardButton = CreateButton(canvasTransform, scoreboardButtonText,
                    new Vector2(0f, nextButtonY), new Vector2(400f, 80f), null);
                nextButtonY -= BUTTON_STEP_Y;
            }

            // 7) Controls gomb (opcionális) — a callback-et a ControlsPanel köti be
            Button controlsButton = null;
            if (showControlsButton)
            {
                controlsButton = CreateButton(canvasTransform, controlsButtonText,
                    new Vector2(0f, nextButtonY), new Vector2(400f, 80f), null);
                nextButtonY -= BUTTON_STEP_Y;
            }

            // 8) Exit gomb — a fenti gombok után következő helyre
            CreateButton(canvasTransform, exitButtonText, new Vector2(0f, nextButtonY),
                new Vector2(400f, 80f), OnExitClicked);

            // 8) Verzió felirat — alul középen, halvány
            TMP_Text version = CreateText(canvasTransform, versionText, new Vector2(0f, 30f),
                new Vector2(600f, 40f), 20, new Color(180f / 255f, 180f / 255f, 180f / 255f, 150f / 255f));
            // Alsó-középre horgonyozzuk, hogy tényleg a képernyő aljához tapadjon
            RectTransform versionRt = version.rectTransform;
            versionRt.anchorMin = new Vector2(0.5f, 0f);
            versionRt.anchorMax = new Vector2(0.5f, 0f);
            versionRt.pivot = new Vector2(0.5f, 0f);
            versionRt.anchoredPosition = new Vector2(0f, 30f);
            version.alignment = TextAlignmentOptions.Bottom;

            // 10) Popupok — utolsó gyerekekként jönnek létre, így a gombok fölött rajzolódnak
            if (showControlsButton)
                BuildControlsPanel(canvasGO, controlsButton);

            if (showScoreboardButton)
                BuildScoreboardPanel(canvasGO, scoreboardButton);

            if (showNameInput)
                BuildNameInputPanel(canvasGO);

            // 11) Fade-in animáció
            menuCanvasGroup.DOFade(1f, fadeInDuration);
        }

        // ------------------------------------------------------------
        // Controls popup felépítése
        // ------------------------------------------------------------

        /// <summary>
        /// Felépíti az irányítás-útmutató popupot (háttér, cím, sor-sablon, bezárás gomb),
        /// majd bekötteti a <see cref="ControlsPanel"/> komponensbe. A komponens a Canvas-ra
        /// kerül, nem a panelre — a panel gyökere zárt állapotban inaktív, így ott az
        /// Update() (ESC figyelés) nem futna.
        /// </summary>
        /// <param name="canvasGO">A menü Canvas GameObject-je.</param>
        /// <param name="openButton">A popupot megnyitó "CONTROLS" gomb.</param>
        private void BuildControlsPanel(GameObject canvasGO, Button openButton)
        {
            Transform canvasTransform = canvasGO.transform;

            // --- Panel gyökér + sötét, félig átlátszó háttér ---
            GameObject panelGO = new GameObject("ControlsPanel", typeof(RectTransform));
            panelGO.transform.SetParent(canvasTransform, false);

            Image background = panelGO.AddComponent<Image>();
            background.color = new Color(10f / 255f, 20f / 255f, 35f / 255f, 240f / 255f);

            RectTransform panelRt = panelGO.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(700f, 600f);

            CanvasGroup panelGroup = panelGO.AddComponent<CanvasGroup>();
            panelGroup.alpha = 0f;

            // --- Cím ---
            CreateText(panelGO.transform, controlsTitleText, new Vector2(0f, 240f),
                new Vector2(600f, 70f), 48, titleColor, true, "Title");

            // --- Sorok konténere (VerticalLayoutGroup) ---
            GameObject containerGO = new GameObject("EntriesContainer", typeof(RectTransform));
            containerGO.transform.SetParent(panelGO.transform, false);

            RectTransform containerRt = containerGO.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.5f, 0.5f);
            containerRt.anchorMax = new Vector2(0.5f, 0.5f);
            containerRt.pivot = new Vector2(0.5f, 0.5f);
            containerRt.anchoredPosition = new Vector2(0f, 10f);
            containerRt.sizeDelta = new Vector2(620f, 420f);

            VerticalLayoutGroup verticalLayout = containerGO.AddComponent<VerticalLayoutGroup>();
            verticalLayout.childAlignment = TextAnchor.MiddleCenter;
            verticalLayout.spacing = 15f;
            verticalLayout.childControlWidth = true;
            verticalLayout.childControlHeight = true;
            verticalLayout.childForceExpandWidth = true;
            verticalLayout.childForceExpandHeight = false;

            // --- Sor-sablon: HorizontalLayoutGroup + 2 szöveg (művelet | billentyű) ---
            // Inaktív marad, a ControlsPanel ezt klónozza minden bejegyzéshez.
            GameObject rowTemplate = new GameObject("EntryTemplate", typeof(RectTransform));
            rowTemplate.transform.SetParent(containerGO.transform, false);

            HorizontalLayoutGroup rowLayout = rowTemplate.AddComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.spacing = 20f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            LayoutElement rowSize = rowTemplate.AddComponent<LayoutElement>();
            rowSize.preferredHeight = 40f;
            rowSize.preferredWidth = 600f;

            // Bal oszlop: a művelet neve
            TMP_Text actionLabel = CreateText(rowTemplate.transform, "Mozgás", Vector2.zero,
                new Vector2(340f, 40f), 28, Color.white, false, "ActionLabel");
            actionLabel.alignment = TextAlignmentOptions.Left;
            AddLayoutWidth(actionLabel.gameObject, 340f);

            // Jobb oszlop: a billentyű — kiemelt színnel
            TMP_Text keyLabel = CreateText(rowTemplate.transform, "W A S D", Vector2.zero,
                new Vector2(240f, 40f), 28, controlsKeyColor, true, "KeyLabel");
            keyLabel.alignment = TextAlignmentOptions.Right;
            AddLayoutWidth(keyLabel.gameObject, 240f);

            rowTemplate.SetActive(false);

            // --- Bezárás gomb (a callback-et a ControlsPanel köti be) ---
            Button closeButton = CreateButton(panelGO.transform, controlsCloseButtonText,
                new Vector2(0f, -240f), new Vector2(260f, 60f), null, 28);

            // --- A komponens bekötése ---
            ControlsPanel controlsPanel = canvasGO.AddComponent<ControlsPanel>();
            controlsPanel.Configure(panelGO, panelGroup, openButton, closeButton,
                containerGO.transform, actionLabel, keyLabel, GetControlEntries());
        }

        /// <summary>
        /// A megjelenítendő billentyű-lista: az Inspectorban megadott sorok, vagy ha
        /// ott üresen maradt, a játék alapértelmezett irányítása.
        /// </summary>
        private ControlsPanel.ControlEntry[] GetControlEntries()
        {
            if (controlEntries != null && controlEntries.Length > 0)
                return controlEntries;

            return new[]
            {
                MakeEntry("Mozgás", "W A S D"),
                MakeEntry("Lövés", "Bal egér / Space"),
                MakeEntry("Beszélgetés", "F"),
                MakeEntry("Dialog folytatás", "F"),
                MakeEntry("Intro átugrás", "F"),
                MakeEntry("Következő pálya", "M"),
                MakeEntry("Főmenübe vissza", "M"),
                MakeEntry("Újraindítás (Game Over)", "R")
            };
        }

        private ControlsPanel.ControlEntry MakeEntry(string action, string key)
        {
            return new ControlsPanel.ControlEntry { action = action, key = key };
        }

        // Fix oszlopszélesség a HorizontalLayoutGroup-on belül (különben a két
        // szöveg a tartalmához igazodna, és nem állna egy vonalban a sorok között)
        private void AddLayoutWidth(GameObject target, float width)
        {
            LayoutElement element = target.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = 40f;
        }

        // ------------------------------------------------------------
        // Név bevitel popup felépítése
        // ------------------------------------------------------------

        /// <summary>
        /// Felépíti a név bevitel popupot (háttér, cím, beviteli mező, INDÍTÁS/MÉGSE gomb),
        /// majd bekötteti a <see cref="NameInputPanel"/> komponensbe. A komponens — a
        /// ControlsPanel-hez hasonlóan — a Canvas-ra kerül, nem a panelre.
        /// </summary>
        /// <param name="canvasGO">A menü Canvas GameObject-je.</param>
        private void BuildNameInputPanel(GameObject canvasGO)
        {
            GameObject panelGO = CreatePanelRoot(canvasGO.transform, "NameInputPanel",
                new Vector2(600f, 350f), out CanvasGroup panelGroup);

            // --- Cím ---
            CreateText(panelGO.transform, nameInputTitleText, new Vector2(0f, 110f),
                new Vector2(520f, 60f), 40, titleColor, true, "Title");

            // --- Beviteli mező ---
            TMP_InputField inputField = CreateInputField(panelGO.transform, nameInputPlaceholderText,
                new Vector2(0f, 20f), new Vector2(480f, 70f), 32);

            // --- Gombok: INDÍTÁS | MÉGSE (a callback-eket a NameInputPanel köti be) ---
            Button startButton = CreateButton(panelGO.transform, nameInputStartButtonText,
                new Vector2(-125f, -110f), new Vector2(220f, 60f), null, 28);

            Button cancelButton = CreateButton(panelGO.transform, nameInputCancelButtonText,
                new Vector2(125f, -110f), new Vector2(220f, 60f), null, 28);

            // --- A komponens bekötése ---
            nameInputPanel = canvasGO.AddComponent<NameInputPanel>();
            nameInputPanel.Configure(panelGO, panelGroup, inputField, startButton, cancelButton, gameSceneName);
        }

        // ------------------------------------------------------------
        // Ranglista popup felépítése
        // ------------------------------------------------------------

        /// <summary>
        /// Felépíti a ranglista popupot (háttér, cím, fejléc sor, görgethető lista,
        /// sor-sablon, törlés/bezárás gomb), majd bekötteti a
        /// <see cref="ScoreboardPanel"/> komponensbe.
        /// </summary>
        /// <param name="canvasGO">A menü Canvas GameObject-je.</param>
        /// <param name="openButton">A popupot megnyitó "SCOREBOARD" gomb.</param>
        private void BuildScoreboardPanel(GameObject canvasGO, Button openButton)
        {
            GameObject panelGO = CreatePanelRoot(canvasGO.transform, "ScoreboardPanel",
                new Vector2(900f, 700f), out CanvasGroup panelGroup);

            // --- Cím ---
            CreateText(panelGO.transform, scoreboardTitleText, new Vector2(0f, 290f),
                new Vector2(800f, 70f), 48, titleColor, true, "Title");

            // --- Fejléc sor (Rank | Név | Idő | Killek | Dátum) ---
            GameObject headerRow = CreateScoreRow(panelGO.transform, "HeaderRow",
                new[] { "#", "NÉV", "IDŐ", "KILLEK", "DÁTUM" }, 26, controlsKeyColor, true);

            RectTransform headerRt = headerRow.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0.5f, 0.5f);
            headerRt.anchorMax = new Vector2(0.5f, 0.5f);
            headerRt.pivot = new Vector2(0.5f, 0.5f);
            headerRt.anchoredPosition = new Vector2(0f, 220f);
            headerRt.sizeDelta = new Vector2(800f, 40f);

            // --- Görgethető lista (ScrollRect + viewport + content) ---
            Transform entriesContainer = CreateScrollList(panelGO.transform,
                new Vector2(0f, -10f), new Vector2(820f, 420f));

            // --- Sor-sablon: a fejléccel azonos felépítés, alapból inaktív ---
            GameObject rowTemplate = CreateScoreRow(entriesContainer, "EntryRowTemplate",
                new[] { "#1", "Player", "00:00", "0", "2026-01-01 00:00" }, 24, Color.white, false);
            rowTemplate.SetActive(false);

            // --- "Még nincs rekord!" felirat a lista helyén ---
            TMP_Text emptyText = CreateText(panelGO.transform, scoreboardEmptyText,
                new Vector2(0f, 0f), new Vector2(700f, 60f), 32,
                new Color(200f / 255f, 200f / 255f, 200f / 255f, 200f / 255f), false, "EmptyStateText");

            // --- Gombok: REKORDOK TÖRLÉSE | BEZÁRÁS (a callback-eket a panel köti be) ---
            Button resetButton = CreateButton(panelGO.transform, scoreboardResetButtonText,
                new Vector2(-220f, -290f), new Vector2(380f, 60f), null, 24);

            Button closeButton = CreateButton(panelGO.transform, scoreboardCloseButtonText,
                new Vector2(220f, -290f), new Vector2(260f, 60f), null, 28);

            // --- A komponens bekötése ---
            ScoreboardPanel scoreboardPanel = canvasGO.AddComponent<ScoreboardPanel>();
            scoreboardPanel.Configure(panelGO, panelGroup, openButton, closeButton, resetButton,
                entriesContainer, rowTemplate, emptyText);
        }

        // ------------------------------------------------------------
        // Popup-építő segédmetódusok
        // ------------------------------------------------------------

        /// <summary>
        /// Létrehoz egy popup gyökeret: sötét, félig átlátszó háttér + CanvasGroup.
        /// AZONNAL inaktívra állítja — így a benne létrehozott komponensek (pl. a
        /// TMP_InputField) OnEnable-je csak a teljes bekötés után, nyitáskor fut le.
        /// </summary>
        private GameObject CreatePanelRoot(Transform parent, string objectName, Vector2 size,
            out CanvasGroup panelGroup)
        {
            GameObject panelGO = new GameObject(objectName, typeof(RectTransform));
            panelGO.transform.SetParent(parent, false);

            Image background = panelGO.AddComponent<Image>();
            background.color = new Color(10f / 255f, 20f / 255f, 35f / 255f, 240f / 255f);

            RectTransform panelRt = panelGO.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = size;

            panelGroup = panelGO.AddComponent<CanvasGroup>();
            panelGroup.alpha = 0f;

            panelGO.SetActive(false);

            return panelGO;
        }

        /// <summary>
        /// Létrehoz egy TMP_InputField-et a szükséges gyerekekkel (TextArea + maszk,
        /// placeholder, tényleges szöveg). Egyben be is köti a hivatkozásokat, mert a
        /// TMP_InputField ezek nélkül nem működik.
        /// </summary>
        private TMP_InputField CreateInputField(Transform parent, string placeholder,
            Vector2 pos, Vector2 size, int fontSize)
        {
            GameObject fieldGO = new GameObject("NameInputField", typeof(RectTransform));
            fieldGO.transform.SetParent(parent, false);

            Image fieldBackground = fieldGO.AddComponent<Image>();
            fieldBackground.color = new Color(25f / 255f, 40f / 255f, 65f / 255f, 1f);

            RectTransform fieldRt = fieldGO.GetComponent<RectTransform>();
            fieldRt.anchorMin = new Vector2(0.5f, 0.5f);
            fieldRt.anchorMax = new Vector2(0.5f, 0.5f);
            fieldRt.pivot = new Vector2(0.5f, 0.5f);
            fieldRt.anchoredPosition = pos;
            fieldRt.sizeDelta = size;

            // A szöveg ezen a területen belül jelenik meg; a RectMask2D vágja a széleknél
            GameObject textAreaGO = new GameObject("TextArea", typeof(RectTransform));
            textAreaGO.transform.SetParent(fieldGO.transform, false);
            textAreaGO.AddComponent<RectMask2D>();

            RectTransform textAreaRt = textAreaGO.GetComponent<RectTransform>();
            StretchToParent(textAreaRt, 15f, 8f);

            TMP_Text placeholderText = CreateStretchedText(textAreaGO.transform, placeholder, fontSize,
                new Color(160f / 255f, 170f / 255f, 190f / 255f, 160f / 255f), "Placeholder");
            placeholderText.fontStyle = FontStyles.Italic;

            TMP_Text inputText = CreateStretchedText(textAreaGO.transform, string.Empty, fontSize,
                Color.white, "Text");

            // A komponenst a gyerekek után adjuk hozzá, hogy rögtön be tudjuk kötni őket
            TMP_InputField field = fieldGO.AddComponent<TMP_InputField>();
            field.targetGraphic = fieldBackground;
            field.textViewport = textAreaRt;
            field.textComponent = inputText;
            field.placeholder = placeholderText;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = Mathf.Max(1, nameInputCharacterLimit);
            field.onFocusSelectAll = true;
            field.text = string.Empty;

            return field;
        }

        /// <summary>
        /// Görgethető lista felépítése (ScrollRect + viewport + tartalom).
        /// A visszaadott Transform a VerticalLayoutGroup-os tartalom-konténer.
        /// </summary>
        private Transform CreateScrollList(Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject scrollGO = new GameObject("ScrollView", typeof(RectTransform));
            scrollGO.transform.SetParent(parent, false);

            RectTransform scrollRt = scrollGO.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.anchoredPosition = pos;
            scrollRt.sizeDelta = size;

            ScrollRect scrollRect = scrollGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;

            // Viewport — ez vágja le a kilógó sorokat
            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            viewportGO.AddComponent<RectMask2D>();

            RectTransform viewportRt = viewportGO.GetComponent<RectTransform>();
            StretchToParent(viewportRt, 0f, 0f);

            // Tartalom — felülről lefelé nő, a magasságát a ContentSizeFitter számolja
            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);

            RectTransform contentRt = contentGO.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup contentLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.spacing = 8f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewportRt;
            scrollRect.content = contentRt;

            return contentGO.transform;
        }

        /// <summary>
        /// Egy ranglista-sor felépítése 5 oszloppal. A gyerek-szövegek nevei
        /// (RankLabel, NameLabel, ...) a <see cref="ScoreboardPanel"/> keresési nevei.
        /// </summary>
        private GameObject CreateScoreRow(Transform parent, string objectName, string[] values,
            int fontSize, Color color, bool bold)
        {
            GameObject rowGO = new GameObject(objectName, typeof(RectTransform));
            rowGO.transform.SetParent(parent, false);

            HorizontalLayoutGroup rowLayout = rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.spacing = 10f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.preferredHeight = 38f;
            rowSize.preferredWidth = 800f;

            // Oszlopnevek és szélességek — a fejléc és a sorok így egy vonalba esnek
            string[] columnNames = { "RankLabel", "NameLabel", "TimeLabel", "KillsLabel", "DateLabel" };
            float[] columnWidths = { 70f, 240f, 120f, 110f, 220f };

            for (int i = 0; i < columnNames.Length; i++)
            {
                string content = values != null && i < values.Length ? values[i] : string.Empty;

                TMP_Text label = CreateText(rowGO.transform, content, Vector2.zero,
                    new Vector2(columnWidths[i], 38f), fontSize, color, bold, columnNames[i]);

                // A rang és a killek szám jobbra igazítva olvasható a legjobban
                label.alignment = i == 0 || i == 3
                    ? TextAlignmentOptions.Center
                    : TextAlignmentOptions.Left;

                LayoutElement columnSize = label.gameObject.AddComponent<LayoutElement>();
                columnSize.preferredWidth = columnWidths[i];
                columnSize.preferredHeight = 38f;
            }

            return rowGO;
        }

        // Kifeszíti a RectTransform-ot a szülőre a megadott vízszintes/függőleges margóval
        private void StretchToParent(RectTransform rt, float horizontalPadding, float verticalPadding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(horizontalPadding, verticalPadding);
            rt.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
        }

        // A szülőre kifeszített, balra igazított szöveg (a beviteli mező belsejéhez)
        private TMP_Text CreateStretchedText(Transform parent, string content, int fontSize,
            Color color, string objectName)
        {
            TMP_Text text = CreateText(parent, content, Vector2.zero, Vector2.zero,
                fontSize, color, false, objectName);

            text.alignment = TextAlignmentOptions.Left;
            StretchToParent(text.rectTransform, 0f, 0f);

            return text;
        }

        // ------------------------------------------------------------
        // Gomb callback-ek
        // ------------------------------------------------------------

        /// <summary>
        /// Start gomb: megnyitja a név bevitel panelt. A tényleges indítást (állapot-nullázás,
        /// jelenetbetöltés) onnan az "INDÍTÁS" gomb végzi.
        /// Ha nincs név-panel (kikapcsolt <see cref="showNameInput"/> vagy Inspector-os
        /// bekötés nélküli menü), a régi viselkedés marad: azonnali jelenetbetöltés.
        /// </summary>
        public void OnStartClicked()
        {
            if (nameInputPanel != null)
            {
                nameInputPanel.Show();
                return;
            }

            StartGameDirectly();
        }

        /// <summary>Régi (név bevitel nélküli) indítás: kattanás hang, fade-out, jelenetbetöltés.</summary>
        private void StartGameDirectly()
        {
            // Új játék indításakor a perzisztens pajzs-állapotot nullázzuk,
            // hogy az előző futásból ne maradjon aktív pajzs.
            PlayerShield.ResetPersistentState();

            // Ugyanígy a statisztikákat is: az új futás 0 killel és 0:00 idővel induljon.
            GameStatsTracker.ResetPersistentState();

            // AudioManager gomb kattanás (ha van a jelenetben)
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            // Fade-out, aztán scene betöltés (ha valamiért nincs group, azonnal töltünk)
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.DOFade(0f, 0.5f).OnComplete(() =>
                {
                    SceneManager.LoadScene(gameSceneName);
                });
            }
            else
            {
                SceneManager.LoadScene(gameSceneName);
            }
        }

        /// <summary>Exit gomb: kattanás hang, majd kilépés (editorban Play stop, buildben Quit).</summary>
        public void OnExitClicked()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            // Editor-ban a Play mód leállítása, build-ben tényleges kilépés
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------
        // UI-építő segédmetódusok
        // ------------------------------------------------------------

        /// <summary>
        /// Létrehoz egy TextMeshPro UI feliratot a megadott szülő alá, közép-horgonyzással.
        /// </summary>
        /// <param name="parent">A szülő Transform (jellemzően a Canvas).</param>
        /// <param name="content">A megjelenített szöveg.</param>
        /// <param name="pos">Pozíció a horgonyhoz képest (anchoredPosition).</param>
        /// <param name="size">A RectTransform mérete.</param>
        /// <param name="fontSize">Betűméret.</param>
        /// <param name="color">Szövegszín.</param>
        /// <param name="bold">Igaz esetén félkövér.</param>
        /// <param name="objectName">A GameObject neve; ha null, a szöveg lesz a név.</param>
        /// <returns>A létrehozott TMP_Text komponens.</returns>
        private TMP_Text CreateText(Transform parent, string content, Vector2 pos,
            Vector2 size, int fontSize, Color color, bool bold = false, string objectName = null)
        {
            GameObject go = new GameObject(string.IsNullOrEmpty(objectName) ? content : objectName);
            go.transform.SetParent(parent, false);

            TMP_Text txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = TextAlignmentOptions.Center;
            if (bold)
                txt.fontStyle = FontStyles.Bold;

            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            return txt;
        }

        /// <summary>
        /// Létrehoz egy interaktív gombot (Image + Button) középre horgonyozva,
        /// fehér félkövér gyerek-felirattal, hover/pressed színekkel.
        /// </summary>
        /// <param name="parent">A szülő Transform (jellemzően a Canvas).</param>
        /// <param name="text">A gomb felirata.</param>
        /// <param name="pos">Pozíció a horgonyhoz képest.</param>
        /// <param name="size">A gomb mérete.</param>
        /// <param name="callback">Kattintáskor meghívandó művelet (lehet null, ha máshol kötjük be).</param>
        /// <param name="fontSize">A felirat betűmérete.</param>
        /// <returns>A létrehozott Button komponens.</returns>
        private Button CreateButton(Transform parent, string text, Vector2 pos,
            Vector2 size, System.Action callback, int fontSize = 36)
        {
            GameObject btnGO = new GameObject($"Button_{text}");
            btnGO.transform.SetParent(parent, false);

            // Háttér grafika (egyben a Button targetGraphic-ja)
            Image img = btnGO.AddComponent<Image>();
            img.color = buttonColor;

            // Button + szín-átmenetek (normal/hover/pressed/selected)
            Button btn = btnGO.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = buttonColor;
            colors.highlightedColor = buttonHoverColor;
            colors.pressedColor = new Color(20f / 255f, 40f / 255f, 70f / 255f, 1f);
            colors.selectedColor = buttonHoverColor;
            btn.colors = colors;

            RectTransform rt = btnGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            // Gyerek felirat — kitölti a gombot, fehér, félkövér
            CreateText(btnGO.transform, text, Vector2.zero, size, fontSize, Color.white, true, "Label");

            // OnClick bekötése (null-biztos)
            btn.onClick.AddListener(() => callback?.Invoke());

            return btn;
        }
    }
}
