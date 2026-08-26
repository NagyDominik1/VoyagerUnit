using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Irányítás-útmutató popup a főmenühöz: a "CONTROLS" gombra egy táblázatos
    /// panel nyílik (bal oszlop = művelet, jobb oszlop = billentyű), ami a
    /// <see cref="closeKey"/> (alapból ESC) vagy a bezárás gomb hatására eltűnik.
    /// A sorokat a <see cref="controlEntries"/> lista alapján futásidőben klónozza
    /// a megadott sablon-szövegekből, így új billentyű felvételéhez elég egy új
    /// elem az Inspectorban.
    ///
    /// Teljesen opcionális kiegészítés: ha az <see cref="openButton"/> nincs
    /// bekötve, a menü a régi módon viselkedik — semmi nem tör el.
    /// </summary>
    [DisallowMultipleComponent]
    public class ControlsPanel : MonoBehaviour
    {
        /// <summary>Egy sor az irányítás-táblázatban: művelet + a hozzá tartozó billentyű.</summary>
        [Serializable]
        public class ControlEntry
        {
            public string action;   // pl. "Mozgás"
            public string key;      // pl. "W A S D"
        }

        // --- Inspector mezők ---

        [Header("Root")]
        [Tooltip("A popup gyökere — a jelenetben alapból INAKTÍV legyen.")]
        [SerializeField] private GameObject panelRoot;

        [Tooltip("A fade animációhoz. Ha üres, a panelRoot CanvasGroup-ját használjuk.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Buttons")]
        [Tooltip("A MainMenu 'CONTROLS' gombja. Ha üres, a panel csak kódból nyitható.")]
        [SerializeField] private Button openButton;

        [Tooltip("A panelen lévő 'BEZÁRÁS' gomb.")]
        [SerializeField] private Button closeButton;

        [Header("Entries")]
        [Tooltip("VerticalLayoutGroup-os konténer — ide kerülnek a legenerált sorok.")]
        [SerializeField] private Transform entriesContainer;

        [Tooltip("Sablon a bal oszlop (művelet) szövegéhez — alapból INAKTÍV.")]
        [SerializeField] private TMP_Text entryLabelTemplate;

        [Tooltip("Sablon a jobb oszlop (billentyű) szövegéhez — alapból INAKTÍV.")]
        [SerializeField] private TMP_Text entryKeyTemplate;

        [Tooltip("A megjelenítendő billentyű-lista.")]
        [SerializeField] private ControlEntry[] controlEntries = new ControlEntry[0];

        [Header("Animation")]
        [SerializeField] private float fadeDuration = 0.3f;

        [Header("Input")]
        [Tooltip("Ezzel a gombbal is bezárható a panel.")]
        [SerializeField] private Key closeKey = Key.Escape;

        // --- Belső állapot ---

        private readonly List<GameObject> spawnedRows = new List<GameObject>();
        private bool isOpen;          // igaz, amíg a panel látszik (ESC ilyenkor figyel)
        private bool listenersBound;  // hogy a Configure utáni újrainit ne duplázza a listenereket

        /// <summary>Igaz, ha a popup éppen nyitva van (a fade-out már hamisra állítja).</summary>
        public bool IsOpen => isOpen;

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

        private void Update()
        {
            if (!isOpen) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb[closeKey].wasPressedThisFrame)
                ClosePanel();
        }

        // -------------------------------------------------------

        /// <summary>
        /// Kódból való bekötés (a procedurálisan felépített főmenühöz): beállítja a
        /// hivatkozásokat, majd újrainicializálja a panelt. Inspector-os használatnál
        /// nem kell hívni — ott az <see cref="Awake"/> mindent elintéz.
        /// </summary>
        public void Configure(GameObject root, CanvasGroup group, Button open, Button close,
            Transform container, TMP_Text labelTemplate, TMP_Text keyTemplate, ControlEntry[] entries)
        {
            // A korábbi (üres) inicializálás nyomainak eltakarítása
            UnbindListeners();

            panelRoot = root;
            canvasGroup = group;
            openButton = open;
            closeButton = close;
            entriesContainer = container;
            entryLabelTemplate = labelTemplate;
            entryKeyTemplate = keyTemplate;

            if (entries != null)
                controlEntries = entries;

            Initialize();
        }

        /// <summary>Megnyitja a popupot (fade-in).</summary>
        public void OpenPanel()
        {
            if (panelRoot == null || canvasGroup == null)
            {
                Debug.LogWarning("[ControlsPanel] Nincs bekötve panelRoot vagy CanvasGroup — a popup nem nyitható.");
                return;
            }

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            panelRoot.SetActive(true);
            isOpen = true;

            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;   // innentől fogja a kattintásokat
            canvasGroup.interactable = true;

            canvasGroup.DOFade(1f, fadeDuration).SetLink(panelRoot);
        }

        /// <summary>Bezárja a popupot (fade-out, majd a gyökér deaktiválása).</summary>
        public void ClosePanel()
        {
            if (panelRoot == null || canvasGroup == null) return;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayButtonClick();

            isOpen = false;

            canvasGroup.DOKill();
            canvasGroup.blocksRaycasts = false;  // a fade alatt már ne lehessen kattintani
            canvasGroup.interactable = false;

            // A lokális változóba mentett referencia miatt az OnComplete akkor is
            // helyes objektumot kap, ha közben a mező megváltozna.
            GameObject root = panelRoot;
            canvasGroup.DOFade(0f, fadeDuration)
                       .OnComplete(() => root.SetActive(false))
                       .SetLink(root);
        }

        // -------------------------------------------------------

        // Alaphelyzetbe állítás: referenciák pótlása, gombok bekötése, sorok generálása.
        // Idempotens — a Configure újrahívhatja anélkül, hogy duplázna bármit.
        private void Initialize()
        {
            // Ha nincs kézzel beállítva, a panel saját CanvasGroup-ját használjuk
            if (canvasGroup == null && panelRoot != null)
                canvasGroup = panelRoot.GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                canvasGroup.DOKill();
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }

            BuildEntries();

            // A sorok generálása után zárjuk be a panelt — az Instantiate inaktív
            // szülő alatt is működik, de így a layout egyszer biztosan lefut.
            if (panelRoot != null)
                panelRoot.SetActive(false);

            isOpen = false;

            if (openButton != null)
                openButton.onClick.AddListener(OpenPanel);

            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePanel);

            listenersBound = true;
        }

        // A bekötött onClick listenerek leszedése (újrainicializálás / megsemmisülés előtt)
        private void UnbindListeners()
        {
            if (!listenersBound) return;

            if (openButton != null)
                openButton.onClick.RemoveListener(OpenPanel);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(ClosePanel);

            listenersBound = false;
        }

        // -------------------------------------------------------

        /// <summary>
        /// Legenerálja a billentyű-táblázat sorait a <see cref="controlEntries"/> alapján.
        /// Minden sor a sablon-szövegek klónjából áll (művelet + billentyű).
        /// </summary>
        private void BuildEntries()
        {
            ClearEntries();

            if (controlEntries == null || controlEntries.Length == 0) return;

            if (entriesContainer == null || entryLabelTemplate == null || entryKeyTemplate == null)
            {
                Debug.LogWarning("[ControlsPanel] Hiányzik az entriesContainer vagy valamelyik " +
                                 "sablon-szöveg — a billentyű-lista üresen marad.");
                return;
            }

            // Ha a két sablon-szöveg közös szülő alatt van (a Unity setup szerinti
            // "Entry Template" GameObject), akkor azt az egész sort klónozzuk —
            // így a HorizontalLayoutGroup és a méretezés is öröklődik.
            Transform rowTemplate = ResolveRowTemplate();

            foreach (ControlEntry entry in controlEntries)
            {
                if (entry == null) continue;

                GameObject row = rowTemplate != null
                    ? InstantiateRowFromTemplate(rowTemplate, entry)
                    : InstantiateRowFromTexts(entry);

                if (row != null)
                    spawnedRows.Add(row);
            }
        }

        // A generált sorok eltakarítása (a sablonokhoz nem nyúlunk)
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

        // Megkeresi a közös sor-sablont: csak akkor van, ha mindkét szöveg ugyanannak
        // a szülőnek a gyereke, és az a szülő nem maga a konténer (különben magunkat
        // klónoznánk bele a listába).
        private Transform ResolveRowTemplate()
        {
            Transform labelParent = entryLabelTemplate.transform.parent;
            Transform keyParent = entryKeyTemplate.transform.parent;

            if (labelParent != null && labelParent == keyParent && labelParent != entriesContainer)
                return labelParent;

            return null;
        }

        // Egész sor klónozása a sablon GameObject-ből (az Instantiate csak a gyökér
        // nevéhez fűz "(Clone)"-t, a gyerekek neve marad — így név alapján találjuk meg őket).
        private GameObject InstantiateRowFromTemplate(Transform rowTemplate, ControlEntry entry)
        {
            GameObject row = Instantiate(rowTemplate.gameObject, entriesContainer);
            row.name = $"ControlRow_{entry.action}";
            row.SetActive(true);

            TMP_Text label = FindTextByName(row.transform, entryLabelTemplate.name);
            TMP_Text key = FindTextByName(row.transform, entryKeyTemplate.name);

            ApplyEntry(label, key, entry);
            return row;
        }

        // Fallback: ha nincs közös sor-sablon, magunk építünk egy sort a két szöveg klónjából
        private GameObject InstantiateRowFromTexts(ControlEntry entry)
        {
            GameObject row = new GameObject($"ControlRow_{entry.action}", typeof(RectTransform));
            row.transform.SetParent(entriesContainer, false);

            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 20f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            TMP_Text label = Instantiate(entryLabelTemplate, row.transform);
            label.gameObject.SetActive(true);

            TMP_Text key = Instantiate(entryKeyTemplate, row.transform);
            key.gameObject.SetActive(true);

            ApplyEntry(label, key, entry);
            return row;
        }

        // A sor két oszlopának feltöltése
        private void ApplyEntry(TMP_Text label, TMP_Text key, ControlEntry entry)
        {
            if (label != null)
            {
                label.text = entry.action;
                label.gameObject.SetActive(true);
            }

            if (key != null)
            {
                key.text = entry.key;
                key.gameObject.SetActive(true);
            }
        }

        // Név szerinti TMP_Text keresés a klónon belül (az inaktívakat is beleértve)
        private TMP_Text FindTextByName(Transform root, string targetName)
        {
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);

            foreach (TMP_Text text in texts)
            {
                if (text.name == targetName)
                    return text;
            }

            return null;
        }
    }
}
