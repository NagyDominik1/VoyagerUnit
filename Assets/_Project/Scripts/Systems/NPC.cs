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

        [Header("Következő jelenet (bolygó-lánc)")]
        // Ha üres, a final dialog után a régi útvonal fut: a popup után a főmenübe
        // térünk vissza. Ha van értéke (pl. "Planet_02"), a popup utáni gombnyomás
        // ezt a jelenetet tölti be — így fűzhetők láncba a bolygók.
        [Tooltip("Üresen hagyva a final dialog a főmenübe visz (régi viselkedés). " +
                 "Kitöltve (pl. 'Planet_02') ezt a jelenetet tölti be helyette.")]
        [SerializeField] private string nextSceneName = "";

        // Ha igaz, nincs popup és gombnyomás: a final dialog után automatikusan
        // átvált a nextSceneName jelenetre. Csak kitöltött nextSceneName mellett hat.
        [Tooltip("Ha be van pipálva, a következő jelenet magától betöltődik " +
                 "(gombnyomás nélkül), autoLoadDelay másodperc múlva.")]
        [SerializeField] private bool autoLoadNextScene = false;

        [Tooltip("Az automatikus jelenetváltás késleltetése másodpercben.")]
        [SerializeField] private float autoLoadDelay = 2f;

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

        // Fegyver-upgrade jutalom. Ha be van állítva, a final dialog után a játékos
        // PlayerWeapon komponense erre a fegyverre vált. Üresen hagyva (null) nem
        // nyúlunk a fegyverhez — így a Planet_01 viselkedése változatlan.
        [Tooltip("Opcionális fegyver-jutalom a final dialog után (pl. BigBullet). " +
                 "Üresen hagyva a játékos fegyvere nem változik.")]
        [SerializeField] private WeaponData weaponReward;

        // A "GAME COMPLETE" popup panel, ami a final dialog után jelenik meg.
        // Nullable: ha nincs beállítva, csak Debug.Log jelzi az M gomb várakozást.
        [SerializeField] private GameObject finalCompletePopup;

        [Header("Stats lezárás (opcionális)")]
        // Ha be van kötve, a final dialog után a statisztika-panel jelenik meg a
        // sima "GAME COMPLETE" popup HELYETT. Null esetén a régi útvonal fut.
        [Tooltip("Ha be van kötve, a záró dialog után ez a statisztika-panel jelenik meg " +
                 "a finalCompletePopup helyett. Üresen hagyva a régi popup fut.")]
        [SerializeField] private StatsResultPanel statsResultPanel;

        // A statisztikák forrása. Csak a mérés leállításához kell itt — az adatokat
        // maga a StatsResultPanel olvassa ki. Null esetén nem történik semmi.
        [SerializeField] private GameStatsTracker gameStatsTracker;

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

        // Igaz attól a pillanattól, hogy elindítottunk egy dialogot, addig amíg az
        // véget nem ér. A DialogBox.IsOpen erre NEM elég: az csak a belépő animáció
        // VÉGÉN vált true-ra, így addig egy újabb F lenyomás átcsúszna a guardon,
        // és másodszor is feliratkoznánk az OnDialogFinished eseményre.
        private bool isDialogActive;

        // Diagnosztika: hányszor futott le a HandleDialogFinished. Egy beszélgetés
        // egy futást jelent; ha egy záráskor többször ugrik, dupla feliratkozás van.
        private int dialogFinishedCallCount;

        // --- Public állapot ---

        /// <summary>Az NPC megjelenítési neve.</summary>
        public string NpcName => npcName;

        /// <summary>
        /// Igaz, miután a játékos LEGALÁBB EGYSZER végigbeszélt egy dialogot ezzel az
        /// NPC-vel. Csak olvasható kívülről — a <see cref="VoyagerUnit.UI.NPCPointer"/>
        /// ezt figyeli, hogy mikor tüntesse el az irányjelző nyilat.
        /// </summary>
        public bool HasBeenTalkedTo { get; private set; }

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
            // A final dialog után az M gomb lép tovább (nincs auto-timer, hogy legyen
            // idő a pajzs / arany kristály HUD tesztelésére). Ha van beállítva következő
            // bolygó, oda megyünk — különben a régi útvonalon a főmenübe.
            if (waitingForFinalInput)
            {
                Keyboard kbFinal = Keyboard.current;
                if (kbFinal != null && kbFinal.mKey.wasPressedThisFrame)
                {
                    if (!string.IsNullOrEmpty(nextSceneName))
                        LoadNextScene();
                    else
                        LoadMainMenu();
                }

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

            // Már fut egy beszélgetés → ne indítsunk másodikat. Ez fogja el a belépő
            // animáció alatti ismételt F lenyomásokat is (ott a DialogBox.IsOpen még false).
            if (isDialogActive)
            {
                Debug.Log("[NPC] StartDialog figyelmen kívül hagyva — már fut egy dialog " +
                          "(a belépő animáció alatti ismételt gombnyomás).", this);
                return;
            }

            interactionPrompt?.Hide();

            DialogData toShow = SelectDialog();
            if (toShow == null) return;

            isDialogActive = true;

            // Biztonsági leiratkozás a feliratkozás előtt: a C# multicast delegate
            // megengedi ugyanannak a metódusnak a többszöri felvételét, és akkor a
            // HandleDialogFinished annyiszor futna le, ahányszor feliratkoztunk.
            dialogBox.OnDialogFinished -= HandleDialogFinished;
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
            // DEBUG: melyik dialog ért véget, melyik fázisban, és hányadszor fut le
            // UGYANARRA a befejezésre (1-nél nagyobb szám = dupla feliratkozás!)
            dialogFinishedCallCount++;
            Debug.Log($"[NPC] Dialog finished: {dialog?.name}, currentDialogStage: {currentDialogStage}, " +
                      $"handler-futás #{dialogFinishedCallCount} (ha ugyanarra a dialogra >1, " +
                      "akkor duplán vagyunk feliratkozva)", this);

            // Leiratkozás, hogy ne kapjunk dupla hívást más NPC dialogjainál sem
            dialogBox.OnDialogFinished -= HandleDialogFinished;

            // A beszélgetés lezárult → indítható új dialog
            isDialogActive = false;

            // Az első befejezett beszélgetés után az irányjelző nyílra már nincs szükség.
            // Csak jelzőbit — a dialog-lánc működését nem befolyásolja.
            HasBeenTalkedTo = true;

            // Dialoghoz kötött fegyver-jutalom: BÁRMELYIK dialog végén adható, nem
            // csak a záró beszélgetésnél. A régi DialogData assetekben ez a mező null,
            // így Planet_01-en semmi sem történik.
            GrantDialogWeaponReward(dialog);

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

                // 4. Fegyver-upgrade jutalom (opcionális — null esetén kimarad)
                if (weaponReward != null)
                {
                    PlayerWeapon weapon = FindPlayerWeapon();
                    if (weapon != null)
                        weapon.SetCurrentWeapon(weaponReward);
                }

                // 5. Lezárás. Négy lehetséges útvonal:
                //    a) automatikus jelenetváltás (autoLoadNextScene + nextSceneName)
                //    b) statisztika-panel + M gomb (Planet_02)
                //    c) popup + M gomb → a következő bolygó (nextSceneName)
                //    d) popup + M gomb → főmenü (RÉGI, Planet_01 útvonal)
                bool hasNextScene = !string.IsNullOrEmpty(nextSceneName);

                if (hasNextScene && autoLoadNextScene)
                {
                    Invoke(nameof(LoadNextScene), autoLoadDelay);
                    return;
                }

                // Statisztika-panel: ha be van kötve, a sima popup HELYETT ez jelenik meg.
                // A mérés leállítását maga a panel végzi (Show → gameStats.StopTracking).
                if (statsResultPanel != null)
                {
                    statsResultPanel.Show();
                    waitingForFinalInput = true;
                    return;
                }

                // Ha nincs panel, de van tracker, itt fagyasztjuk be az időt
                if (gameStatsTracker != null)
                    gameStatsTracker.StopTracking();

                // Popup + gombnyomás várakozás (nincs auto-timer), hogy legyen idő
                // megnézni a pajzs / arany kristály / fegyver HUD-ot.
                if (hasNextScene || (returnToMainMenuAfterFinal && !string.IsNullOrEmpty(mainMenuSceneName)))
                {
                    if (finalCompletePopup != null)
                        finalCompletePopup.SetActive(true);
                    else
                        Debug.Log(hasNextScene
                            ? $"[NPC] Press M to continue to {nextSceneName}"
                            : "[NPC] Press M to return to Main Menu");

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

        // Ha a most befejezett dialoghoz tartozik fegyver-jutalom, átadja a játékosnak.
        // Null jutalom esetén (minden régi DialogData asset) nem történik semmi.
        private void GrantDialogWeaponReward(DialogData dialog)
        {
            if (dialog == null || dialog.WeaponReward == null) return;

            PlayerWeapon weapon = FindPlayerWeapon();
            if (weapon == null)
            {
                Debug.LogWarning("[NPC] A dialoghoz fegyver-jutalom tartozik, de nem található " +
                                 "PlayerWeapon a 'Player' taggel jelölt objektumon.");
                return;
            }

            weapon.SetCurrentWeapon(dialog.WeaponReward);
        }

        // Megkeresi a játékos PlayerWeapon komponensét a "Player" tag alapján
        private PlayerWeapon FindPlayerWeapon()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player.GetComponent<PlayerWeapon>() : null;
        }

        // Betölti a főmenü jelenetet (a final dialog utáni M gombra)
        private void LoadMainMenu()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneName);
        }

        // Betölti a következő bolygó jelenetét (nextSceneName)
        private void LoadNextScene()
        {
            if (string.IsNullOrEmpty(nextSceneName)) return;

            // FONTOS: itt SZÁNDÉKOSAN nem nullázzuk a GameStatsTracker-t. A statisztika
            // a teljes futásra vonatkozik (Planet_01 + Planet_02), ezért a bolygó-átmenet
            // átviszi a kill-számlálót és az órát is. Reset csak két helyen történik:
            // a főmenü "Start Game" gombján és a játékos halála utáni újraindításkor.
            Debug.Log($"[NPC] Loading next scene: {nextSceneName}");
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
    }
}
