using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Egyetlen erőforrás-típus aktuális darabszámát kijelző HUD elem.
    /// Minden követett erőforráshoz külön InventoryHUD példányt kell elhelyezni a Canvas-on.
    /// </summary>
    [DisallowMultipleComponent]
    public class InventoryHUD : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private Inventory inventory;

        // Melyik erőforrást jelenítjük meg ezen a HUD elemen
        [SerializeField] private ResourceData trackedResource;

        // TMP szöveg a darabszámnak
        [SerializeField] private TMP_Text countText;

        // Opcionális ikon Image — ha nincs beállítva, egyszerűen nem frissítjük
        [SerializeField] private Image iconImage;

        // Opcionális pulse animáció a darabszám szövegre — null esetén nincs animáció
        [SerializeField] private HUDPulse hudPulse;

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
            // Ikon beállítása egyszer, ha minden referencia megvan
            if (iconImage != null && trackedResource != null && trackedResource.Icon != null)
                iconImage.sprite = trackedResource.Icon;

            // Induló érték megjelenítése (0, ha még semmi sincs gyűjtve)
            RefreshCount();
        }

        // -------------------------------------------------------

        /// <summary>
        /// Az Inventory.OnInventoryChanged eseményre feliratkozott callback.
        /// Csak a nyomon követett erőforrás változásakor frissít.
        /// </summary>
        /// <param name="resource">Megváltozott erőforrás.</param>
        /// <param name="newAmount">Új darabszám.</param>
        private void HandleInventoryChanged(ResourceData resource, int newAmount)
        {
            if (resource != trackedResource) return;

            if (countText != null)
                countText.text = newAmount.ToString();

            if (hudPulse != null)
                hudPulse.Pulse();
        }

        // Az aktuális inventory-ból olvassa ki és írja ki az értéket
        private void RefreshCount()
        {
            if (countText == null || inventory == null || trackedResource == null) return;

            countText.text = inventory.GetResourceCount(trackedResource).ToString();
        }
    }
}
