using UnityEngine;
using UnityEngine.InputSystem;
using VoyagerUnit.Player;
using VoyagerUnit.UI;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// NPC karakter, ami közeledésre megmutat egy interakciós promptot,
    /// és az interakciós gombra (alapból F) elindít egy dialógust.
    /// Trigger Collider2D-t igényel a beszélgetési zónához.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public class NPC : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private string npcName = "NPC";

        // Az NPC felett lebegő "[F] Beszélgetés" prompt (child object)
        [SerializeField] private InteractionPrompt interactionPrompt;

        // A globális dialog UI
        [SerializeField] private DialogBox dialogBox;

        // Küldetés-menedzser referencia (a küldetés átadáshoz)
        [SerializeField] private MissionManager missionManager;

        [Header("Dialog fázisok")]
        // 0. fázis: legelső beszélgetés — átadja az 1. küldetést (kristálygyűjtés)
        [SerializeField] private DialogData initialDialog;

        // 1. fázis: az 1. küldetés után — átadja a 2. küldetést (wave / hullám)
        [SerializeField] private DialogData afterMission1Dialog;

        // 2. fázis: a 2. küldetés után — átadja a 3. küldetést (visszatérés)
        [SerializeField] private DialogData afterMission2Dialog;

        // 3. fázis: a 3. küldetés után — végső gratuláció, majd Main Menu
        [SerializeField] private DialogData finalDialog;

        [Header("Befejezés")]
        // Ha igaz, a finalDialog után visszatérünk a főmenübe
        [SerializeField] private bool returnToMainMenuAfterFinal = true;

        // A betöltendő főmenü-jelenet neve
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Final reward")]
        // A sárga (arany) kristály típus, amit jutalomként kap a játékos
        [SerializeField] private ResourceData goldenCrystalResource;

        // Hány arany kristályt kap a végén
        [SerializeField] private int goldenCrystalReward = 1;

        // A kék kristály típus (a Crystal asset), amit átad a végén
        [SerializeField] private ResourceData crystalToTradeIn;

        // Mennyi kék kristályt kell átadni
        [SerializeField] private int crystalsRequired = 5;

        // A final dialog után aktiváljuk-e a pajzsot
        [SerializeField] private bool activateShieldOnFinal = true;

        // A "GAME COMPLETE" popup panel, ami a final dialog után jelenik meg.
        // Nullable: ha nincs beállítva, csak Debug.Log jelzi az M gomb várakozást.
        [SerializeField] private GameObject finalCompletePopup;

        // Az interakciós gomb az új Input System Key enumából
        [SerializeField] private Key interactKey = Key.F;

        // --- Belső állapot ---

        private bool isPlayerInRange;

        // Melyik dialog fázisban vagyunk: 0 = initial, 1 = afterMission1,
        // 2 = afterMission2, 3 = final. A küldetések teljesülésekor lép feljebb.
        private int currentDialogStage;

        // Igaz, amikor a final dialog véget ért, és az M gomb lenyomására várunk
        // a főmenübe való visszatéréshez.
        private bool waitingForFinalInput;

        // --- Public állapot ---

        /// <summary>Az NPC megjelenítési neve.</summary>
        public string NpcName => npcName;

        // -------------------------------------------------------

        private void Awake()
        {
            // A collider triggerként működjön, hogy a belépést érzékeljük
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
                col.isTrigger = true;

            // Indításkor a prompt legyen elrejtve
            interactionPrompt?.Hide();
        }

        private void OnEnable()
        {
            // A küldetés teljesülését figyeljük, hogy léptethessük a dialog fázist
            if (missionManager != null)
                missionManager.OnMissionCompleted += HandleMissionCompleted;
        }

        private void OnDisable()
        {
            if (missionManager != null)
                missionManager.OnMissionCompleted -= HandleMissionCompleted;
        }

        // -------------------------------------------------------

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;

            isPlayerInRange = true;
            interactionPrompt?.Show("[F] Beszélgetés");
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;

            isPlayerInRange = false;
            interactionPrompt?.Hide();
        }

        // Eldönti, hogy a belépő collider a játékos drónja-e.
        // Biztonság: tag ellenőrzés VAGY Inventory komponens jelenléte.
        private bool IsPlayer(Collider2D other)
        {
            if (other == null) return false;

            bool taggedPlayer = other.CompareTag("Player");
            bool hasInventory = other.GetComponentInParent<Inventory>() != null;

            return taggedPlayer || hasInventory;
        }

        // -------------------------------------------------------

        private void Update()
        {
            // A final dialog után az M gomb visz vissza a főmenübe (nincs auto-timer,
            // hogy legyen idő a pajzs / arany kristály HUD tesztelésére)
            if (waitingForFinalInput)
            {
                Keyboard kbFinal = Keyboard.current;
                if (kbFinal != null && kbFinal.mKey.wasPressedThisFrame)
                    LoadMainMenu();

                return; // ilyenkor más NPC-interakciót nem kezelünk
            }

            if (!isPlayerInRange) return;

            // Ha már nyitva a dialog, ne indítsunk újat
            if (dialogBox != null && dialogBox.IsOpen) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb[interactKey].wasPressedThisFrame)
                StartDialog();
        }

        // -------------------------------------------------------

        // Kiválasztja és elindítja a megfelelő dialogot
        private void StartDialog()
        {
            if (dialogBox == null) return;

            interactionPrompt?.Hide();

            DialogData toShow = SelectDialog();
            if (toShow == null) return;

            dialogBox.OnDialogFinished += HandleDialogFinished;
            dialogBox.ShowDialog(toShow);
        }

        // A jelenlegi fázis alapján eldönti, melyik dialogot kell most lejátszani
        private DialogData SelectDialog()
        {
            switch (currentDialogStage)
            {
                case 0: return initialDialog;
                case 1: return afterMission1Dialog;
                case 2: return afterMission2Dialog;
                case 3: return finalDialog;
                default: return null;
            }
        }

        // A DialogBox.OnDialogFinished eseményre feliratkozott callback
        private void HandleDialogFinished(DialogData dialog)
        {
            // DEBUG: melyik dialog ért véget és melyik fázisban vagyunk
            Debug.Log($"[NPC] Dialog finished: {dialog?.name}, currentDialogStage: {currentDialogStage}");

            // Leiratkozás, hogy ne kapjunk dupla hívást más NPC dialogjainál sem
            dialogBox.OnDialogFinished -= HandleDialogFinished;

            if (dialog == initialDialog)
            {
                // 0. fázis vége: átadjuk az 1. küldetést (kristálygyűjtés).
                // A fázis a küldetés teljesülésekor lép 1-re (HandleMissionCompleted).
                AssignFromDialog(dialog);
            }
            else if (dialog == afterMission1Dialog)
            {
                // 1. fázis vége: átadjuk a 2. küldetést (wave). A hullám lezárultakor
                // a MissionManager OnMissionCompleted-et küld → fázis 2-re lép.
                AssignFromDialog(dialog);
            }
            else if (dialog == afterMission2Dialog)
            {
                // 2. fázis vége: átadjuk a 3. küldetést (visszatérés). Ez a küldetés
                // magával a visszatéréssel (újbóli beszélgetés) zárul, ezért itt
                // lépünk kézzel a 3. (végső) fázisra.
                AssignFromDialog(dialog);
                currentDialogStage = 3;
            }
            else if (dialog == finalDialog)
            {
                // 3. fázis vége: kristály-csere, jutalom, pajzs, majd főmenü.

                Inventory inv = FindInventory();

                // 1. Kék kristályok átadása (inventory csökkentés)
                if (crystalToTradeIn != null && inv != null)
                    inv.TryConsumeResource(crystalToTradeIn, crystalsRequired);

                // 2. Arany kristály hozzáadása jutalomként
                if (goldenCrystalResource != null && inv != null)
                    inv.AddResource(goldenCrystalResource, goldenCrystalReward);

                // 3. Pajzs aktiválása (perzisztens — túléli a scene-váltást)
                if (activateShieldOnFinal)
                {
                    PlayerShield shield = FindPlayerShield();
                    if (shield != null)
                        shield.ActivateShield();
                }

                // 4. "GAME COMPLETE" popup + M gomb várakozás (nincs auto-timer),
                //    hogy legyen idő megnézni a pajzs és arany kristály HUD-ot.
                if (returnToMainMenuAfterFinal && !string.IsNullOrEmpty(mainMenuSceneName))
                {
                    if (finalCompletePopup != null)
                        finalCompletePopup.SetActive(true);
                    else
                        Debug.Log("[NPC] Press M to return to Main Menu");

                    waitingForFinalInput = true;
                }

                return; // az M gombra várunk, nincs több teendő
            }

            // Ha a játékos még a zónában van, mutassuk újra a promptot
            if (isPlayerInRange)
                interactionPrompt?.Show();
        }

        // Ha a dialoghoz tartozik küldetés, átadja a MissionManager-nek
        private void AssignFromDialog(DialogData dialog)
        {
            if (dialog != null && dialog.MissionToGive != null && missionManager != null)
                missionManager.AssignMission(dialog.MissionToGive);
        }

        // A MissionManager.OnMissionCompleted eseményre feliratkozott callback:
        // egy küldetés teljesülésekor a következő dialog fázisra lépünk, hogy a
        // NPC legközelebb az új beszélgetést (és következő küldetést) adja.
        // A 3. (visszatérés) küldetést a HandleDialogFinished kezeli, ezért itt
        // csak a 3. fázisig léptetünk.
        private void HandleMissionCompleted(MissionData completedMission)
        {
            if (currentDialogStage < 3)
                currentDialogStage++;
        }

        // -------------------------------------------------------

        // Megkeresi a játékos Inventory komponensét a "Player" tag alapján
        private Inventory FindInventory()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player.GetComponentInParent<Inventory>() : null;
        }

        // Megkeresi a játékos PlayerShield komponensét a "Player" tag alapján
        private PlayerShield FindPlayerShield()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player.GetComponent<PlayerShield>() : null;
        }

        // Betölti a főmenü jelenetet (késleltetett Invoke hívja a final dialog után)
        private void LoadMainMenu()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
