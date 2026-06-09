using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// ScriptableObject, ami egy erőforrás-típus összes adatát tárolja.
    /// Minden új nyersanyaghoz létre kell hozni egy példányt (Create → Voyager Unit → Resource Data).
    /// </summary>
    [CreateAssetMenu(fileName = "NewResource", menuName = "Voyager Unit/Resource Data")]
    public class ResourceData : ScriptableObject
    {
        // --- Inspector mezők ---

        [SerializeField] private string resourceName = "Ismeretlen";

        [SerializeField] private Sprite icon;

        // Alapértelmezett fehér: jól látható, bármely téma fölé rakható
        [SerializeField] private Color color = Color.white;

        [TextArea]
        [SerializeField] private string description;

        // --- Property getterek ---

        /// <summary>Az erőforrás megjelenítési neve (pl. "Kristály", "Fémhulladék").</summary>
        public string ResourceName => resourceName;

        /// <summary>HUD ikonként használt sprite.</summary>
        public Sprite Icon => icon;

        /// <summary>Kiemelő szín a HUD-on vagy partikulaeffekteken.</summary>
        public Color ResourceColor => color;

        /// <summary>Rövid leírás jövőbeni scanner-panel vagy tooltip számára.</summary>
        public string Description => description;
    }
}
