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
        [SerializeField] private string exitButtonText = "EXIT";
        [SerializeField] private string versionText = "Diplomamunka 2026 - v0.9";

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

            // 6) Exit gomb
            CreateButton(canvasTransform, exitButtonText, new Vector2(0f, -190f),
                new Vector2(400f, 80f), OnExitClicked);

            // 7) Verzió felirat — alul középen, halvány
            TMP_Text version = CreateText(canvasTransform, versionText, new Vector2(0f, 30f),
                new Vector2(600f, 40f), 20, new Color(180f / 255f, 180f / 255f, 180f / 255f, 150f / 255f));
            // Alsó-középre horgonyozzuk, hogy tényleg a képernyő aljához tapadjon
            RectTransform versionRt = version.rectTransform;
            versionRt.anchorMin = new Vector2(0.5f, 0f);
            versionRt.anchorMax = new Vector2(0.5f, 0f);
            versionRt.pivot = new Vector2(0.5f, 0f);
            versionRt.anchoredPosition = new Vector2(0f, 30f);
            version.alignment = TextAlignmentOptions.Bottom;

            // 8) Fade-in animáció
            menuCanvasGroup.DOFade(1f, fadeInDuration);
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
        /// <returns>A létrehozott TMP_Text komponens.</returns>
        private TMP_Text CreateText(Transform parent, string content, Vector2 pos,
            Vector2 size, int fontSize, Color color, bool bold = false)
        {
            GameObject go = new GameObject(content);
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
        /// <param name="callback">Kattintáskor meghívandó művelet.</param>
        /// <returns>A létrehozott Button komponens.</returns>
        private Button CreateButton(Transform parent, string text, Vector2 pos,
            Vector2 size, System.Action callback)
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
            CreateText(btnGO.transform, text, Vector2.zero, size, 36, Color.white, true);

            // OnClick bekötése (null-biztos)
            btn.onClick.AddListener(() => callback?.Invoke());

            return btn;
        }
    }
}
