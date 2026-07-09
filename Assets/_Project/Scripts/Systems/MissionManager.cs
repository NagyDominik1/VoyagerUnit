using System;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egy időben egyetlen aktív küldetést kezel.
    /// A drón GameObject-re vagy egy dedikált GameManager objektumra kerüljön.
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionManager : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private Inventory inventory;

        // Az induláskor aktív küldetés; null marad, ha nincs kezdő küldetés
        [SerializeField] private MissionData currentMission;

        // --- Belső állapot ---

        private bool isCompleted;

        // --- Public állapot ---

        /// <summary>True, ha van aktív és még nem teljesített küldetés.</summary>
        public bool IsMissionActive => currentMission != null && !isCompleted;

        /// <summary>True, ha az aktuális küldetés teljesítve lett.</summary>
        public bool IsMissionCompleted => isCompleted;

        /// <summary>A szükséges erőforrásból jelenleg az inventoryban lévő mennyiség.</summary>
        public int CurrentProgress =>
            currentMission != null && inventory != null
                ? inventory.GetResourceCount(currentMission.RequiredResource)
                : 0;

        // --- Események ---

        /// <summary>
        /// Lefut, ha a küldetés előrehaladása megváltozik.
        /// Paraméterek: aktív küldetés, jelenlegi mennyiség, szükséges mennyiség.
        /// </summary>
        public event Action<MissionData, int, int> OnMissionProgressChanged;

        /// <summary>Lefut, ha a küldetés teljesítve lett.</summary>
        public event Action<MissionData> OnMissionCompleted;

        /// <summary>Lefut, ha új küldetést kapott a játékos.</summary>
        public event Action<MissionData> OnMissionAssigned;

        // -------------------------------------------------------

        private void OnEnable()
        {
            if (inventory != null)
                inventory.OnInventoryChanged += HandleInventoryChanged;
        }

        private void OnDisable()
        {
            if (inventory != null)
                inventory.OnInventoryChanged -= HandleInventoryChanged;
        }

        private void Start()
        {
            // Ha az Inspectorban be van állítva kezdő küldetés, hirdessük ki
            if (currentMission == null) return;

            isCompleted = false;
            OnMissionAssigned?.Invoke(currentMission);

            // Előző gyűjtés esetén helyes kezdőértéket számolunk
            int initial = inventory != null
                ? inventory.GetResourceCount(currentMission.RequiredResource)
                : 0;
            OnMissionProgressChanged?.Invoke(currentMission, initial, currentMission.RequiredAmount);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Új küldetést rendel hozzá a menedzserhez, felülírva az esetleges korábbiat.
        /// </summary>
        /// <param name="mission">Az aktiválandó küldetés adatai.</param>
        public void AssignMission(MissionData mission)
        {
            if (mission == null) return;

            currentMission = mission;
            isCompleted = false;

            OnMissionAssigned?.Invoke(currentMission);

            int initial = inventory != null
                ? inventory.GetResourceCount(currentMission.RequiredResource)
                : 0;
            OnMissionProgressChanged?.Invoke(currentMission, initial, currentMission.RequiredAmount);
        }

        // -------------------------------------------------------

        // Az Inventory.OnInventoryChanged eseményre feliratkozott callback
        private void HandleInventoryChanged(ResourceData changedResource, int newAmount)
        {
            if (!IsMissionActive) return;
            if (changedResource != currentMission.RequiredResource) return;

            int currentAmount = inventory.GetResourceCount(currentMission.RequiredResource);
            OnMissionProgressChanged?.Invoke(currentMission, currentAmount, currentMission.RequiredAmount);

            if (currentAmount >= currentMission.RequiredAmount)
            {
                isCompleted = true;
                OnMissionCompleted?.Invoke(currentMission);

                // Küldetés-teljesítés hang
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayMissionComplete();
            }
        }
    }
}
