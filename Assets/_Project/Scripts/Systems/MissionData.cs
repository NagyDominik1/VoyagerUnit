using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// ScriptableObject, ami egy küldetés összes statikus adatát tárolja.
    /// Új küldetéshez hozz létre példányt: Create → Voyager Unit → Mission Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMission", menuName = "Voyager Unit/Mission Data")]
    public class MissionData : ScriptableObject
    {
        // --- Inspector mezők ---

        [SerializeField] private string title = "Első küldetés";

        [TextArea]
        [SerializeField] private string description = "Gyűjts 5 kristályt a bolygó felszínéről.";

        // Milyen erőforrást kell összegyűjteni
        [SerializeField] private ResourceData requiredResource;

        [SerializeField] private int requiredAmount = 5;

        [TextArea]
        [SerializeField] private string completionMessage = "Küldetés teljesítve! Térj vissza a bázisra.";

        // --- Property getterek ---

        /// <summary>A küldetés megjelenítési neve.</summary>
        public string Title => title;

        /// <summary>Rövid leírás a HUD-on és a mission log-ban.</summary>
        public string Description => description;

        /// <summary>Az összegyűjtendő erőforrás típusa.</summary>
        public ResourceData RequiredResource => requiredResource;

        /// <summary>A teljesítéshez szükséges erőforrás-mennyiség.</summary>
        public int RequiredAmount => requiredAmount;

        /// <summary>A teljesítés után megjelenő üzenet.</summary>
        public string CompletionMessage => completionMessage;
    }
}
