using System;
using System.Collections.Generic;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// A játékos által összegyűjtött erőforrásokat nyilvántartó komponens.
    /// Egy objektumon csak egy példány lehet; a drón GameObject-re kerüljön.
    /// </summary>
    [DisallowMultipleComponent]
    public class Inventory : MonoBehaviour
    {
        /// <summary>
        /// Egy induló erőforrás-tétel: milyen típusból mennyit kapjon a játékos
        /// a jelenet indulásakor.
        /// </summary>
        [System.Serializable]
        public struct StartingResource
        {
            public ResourceData resource;
            public int amount;
        }

        // --- Inspector mezők ---

        [Header("Kezdő készlet (opcionális)")]
        // A jelenet indulásakor automatikusan hozzáadott erőforrások. Üresen hagyva
        // (alapértelmezés) üres inventoryval indul a játékos — ez a Planet_01 útvonala.
        // Használat: a második bolygón a Planet_01-en megszerzett arany kristállyal
        // érkezik a drón, mivel az Inventory nem éli túl a jelenetváltást.
        [Tooltip("A jelenet indulásakor kapott erőforrások (pl. Planet_02: 1 arany kristály). " +
                 "Üresen hagyva a játékos üres inventoryval indul.")]
        [SerializeField] private StartingResource[] startingResources;

        // --- Belső tároló ---

        // ResourceData-nként tároljuk a darabszámot
        private Dictionary<ResourceData, int> resources;

        // --- Események ---

        /// <summary>
        /// Lefut, ha valamelyik erőforrás mennyisége megváltozik.
        /// Paraméterek: az érintett ResourceData és az új darabszám.
        /// </summary>
        public event Action<ResourceData, int> OnInventoryChanged;

        // -------------------------------------------------------

        private void Awake()
        {
            resources = new Dictionary<ResourceData, int>();
        }

        private void Start()
        {
            // A kezdő készletet Start-ban adjuk hozzá, hogy a HUD-ok OnEnable-ben már
            // fel legyenek iratkozva az OnInventoryChanged eseményre.
            // Üres tömb esetén ez a ciklus nem fut le → változatlan (Planet_01) viselkedés.
            if (startingResources == null) return;

            foreach (StartingResource item in startingResources)
                AddResource(item.resource, item.amount);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Hozzáad az inventoryhoz egy adott típusú erőforrásból <paramref name="amount"/> darabot.
        /// </summary>
        /// <param name="resource">Az erőforrás típusa.</param>
        /// <param name="amount">Hozzáadandó mennyiség (alapértelmezett: 1).</param>
        public void AddResource(ResourceData resource, int amount = 1)
        {
            if (resource == null || amount <= 0) return;

            if (resources.ContainsKey(resource))
                resources[resource] += amount;
            else
                resources[resource] = amount;

            OnInventoryChanged?.Invoke(resource, resources[resource]);
        }

        /// <summary>
        /// Visszaadja az adott típusú erőforrás jelenlegi mennyiségét.
        /// Ha nincs ilyen erőforrás, 0-t ad.
        /// </summary>
        /// <param name="resource">A lekérdezett erőforrás típusa.</param>
        public int GetResourceCount(ResourceData resource)
        {
            if (resource == null) return 0;
            return resources.TryGetValue(resource, out int count) ? count : 0;
        }

        /// <summary>
        /// Megvizsgálja, hogy az inventoryban van-e legalább <paramref name="requiredAmount"/> darab
        /// a megadott erőforrásból.
        /// </summary>
        /// <param name="resource">Az erőforrás típusa.</param>
        /// <param name="requiredAmount">Minimálisan szükséges mennyiség.</param>
        public bool HasResource(ResourceData resource, int requiredAmount)
        {
            return GetResourceCount(resource) >= requiredAmount;
        }

        /// <summary>
        /// Megpróbál felhasználni (levonni) az inventoryból <paramref name="amount"/> darabot.
        /// Csak akkor vonja le, ha elegendő mennyiség áll rendelkezésre.
        /// </summary>
        /// <param name="resource">Az erőforrás típusa.</param>
        /// <param name="amount">Felhasználandó mennyiség.</param>
        /// <returns>True, ha sikerült a levonás; false, ha nincs elég.</returns>
        public bool TryConsumeResource(ResourceData resource, int amount)
        {
            if (resource == null || amount <= 0) return false;
            if (!HasResource(resource, amount)) return false;

            resources[resource] -= amount;
            OnInventoryChanged?.Invoke(resource, resources[resource]);
            return true;
        }
    }
}
