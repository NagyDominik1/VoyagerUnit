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
        [SerializeField] private string controlsButtonText = "CONTROLS";
        [SerializeField] private string exitButtonText = "EXIT";
        [SerializeField] private string versionText = "Diplomamunka 2026 - v0.9";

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

            // 5) Start gomb
            CreateButton(canvasTransform, startButtonText, new Vector2(0f, -80f),
                new Vector2(400f, 80f), OnStartClicked);

            // 6) Controls gomb (opcionális) — a Start alatt, az Exit-et lejjebb tolja
            Button controlsButton = null;
            if (showControlsButton)
            {
                controlsButton = CreateButton(canvasTransform, controlsButtonText, new Vector2(0f, -190f),
                    new Vector2(400f, 80f), null);
            }

            // 7) Exit gomb — a Controls gomb megléte szabja meg a helyét
            float exitY = showControlsButton ? -300f : -190f;
            CreateButton(canvasTransform, exitButtonText, new Vector2(0f, exitY),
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

            // 9) Controls popup — utolsó gyerekként jön létre, így a gombok fölött rajzolódik
            if (showControlsButton)
                BuildControlsPanel(canvasGO, controlsButton);

            // 10) Fade-in animáció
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
        // Gomb callback-ek
        // ------------------------------------------------------------

        /// <summary>Start gomb: kattanás hang, fade-out, majd a játék-jelenet betöltése.</summary>
        public void OnStartClicked()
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
