using UnityEngine;
using UnityEngine.InputSystem;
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

        // Első beszélgetés, ami jellemzően átad egy küldetést
        [SerializeField] private DialogData initialDialog;

        // Köszönet dialog, amikor a küldetés teljesítve lett (opcionális)
        [SerializeField] private DialogData missionCompleteDialog;

        // Dialog, ha a küldetés már át lett véve / lezárult (opcionális)
        [SerializeField] private DialogData postMissionDialog;

        // Az interakciós gomb az új Input System Key enumából
        [SerializeField] private Key interactKey = Key.F;

        // --- Belső állapot ---

        private bool isPlayerInRange;
        private bool hasInitialDialogPlayed;
        private bool hasCompletionDialogPlayed;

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

            bool taggedPlayer = other.CompareTag("Player") || other.CompareTag("Drone");
            bool hasInventory = other.GetComponentInParent<Inventory>() != null;

            return taggedPlayer || hasInventory;
        }

        // -------------------------------------------------------

        private void Update()
        {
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

        // Az állapot alapján eldönti, melyik dialogot kell most lejátszani
        private DialogData SelectDialog()
        {
            // 1) Ha van köszönet-dialog, a küldetés kész és még nem köszöntük meg
            if (missionCompleteDialog != null
                && missionManager != null
                && missionManager.IsMissionCompleted
                && !hasCompletionDialogPlayed)
            {
                return missionCompleteDialog;
            }

            // 2) Ha az első dialog már lement és van utólagos dialog
            if (hasInitialDialogPlayed && postMissionDialog != null)
                return postMissionDialog;

            // 3) Ha az első dialog még nem ment le
            if (!hasInitialDialogPlayed)
                return initialDialog;

            // 4) Tartalék: utólagos vagy újra az első
            return postMissionDialog ?? initialDialog;
        }

        // A DialogBox.OnDialogFinished eseményre feliratkozott callback
        private void HandleDialogFinished(DialogData dialog)
        {
            // Leiratkozás, hogy ne kapjunk dupla hívást más NPC dialogjainál sem
            dialogBox.OnDialogFinished -= HandleDialogFinished;

            // Az első dialog végén: jelölés + esetleges küldetés átadás
            if (dialog == initialDialog)
            {
                hasInitialDialogPlayed = true;

                if (dialog.MissionToGive != null && missionManager != null)
                    missionManager.AssignMission(dialog.MissionToGive);
            }

            // A köszönet-dialog lejátszva
            if (dialog == missionCompleteDialog)
                hasCompletionDialogPlayed = true;

            // Ha a játékos még a zónában van, mutassuk újra a promptot
            if (isPlayerInRange)
                interactionPrompt?.Show();
        }
    }
}
