using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// A bázis bejáratánál elhelyezett trigger zóna. Ha egy megfelelően tag-elt
    /// entitás (alapból "Bomber") átjut rajta, sebzi a <see cref="PowerGenerator"/>-t,
    /// és — ha kérjük — megsemmisíti magát a bombert.
    /// Trigger Collider2D-t igényel.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public class BaseEntrance : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Target")]
        [Tooltip("A sebzendő bázis. Inspectorban kell bekötni.")]
        [SerializeField] private PowerGenerator powerGenerator;

        [Header("Damage")]
        [SerializeField] private int damagePerHit = 100;

        [Tooltip("Ha be van pipálva, az átjutott entitás megsemmisül a becsapódás után.")]
        [SerializeField] private bool destroyEntity = true;

        [Tooltip("Csak az ezzel a taggel rendelkező objektumok sebzik a bázist.")]
        [SerializeField] private string entityTag = "Bomber";

        // -------------------------------------------------------

        private void Start()
        {
            // A collider triggerként kell működjön, különben az entitás nekiütközne
            Collider2D col = GetComponent<Collider2D>();
            if (col != null && !col.isTrigger)
                Debug.LogWarning($"[BaseEntrance] A '{name}' collidere nincs triggerre állítva — " +
                                 "a bomberek nekiütköznek ahelyett, hogy átjutnának rajta.");

            if (powerGenerator == null)
                Debug.LogWarning($"[BaseEntrance] A '{name}' objektumon nincs bekötve PowerGenerator — " +
                                 "az átjutó entitások nem fogják sebezni a bázist.");
        }

        // -------------------------------------------------------

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;

            // Csak a megadott taggel rendelkező entitás számít (a játékos lövedéke, a
            // drón vagy bármi más nem sebzi a bázist)
            if (!other.CompareTag(entityTag)) return;

            if (powerGenerator == null)
            {
                Debug.LogWarning("[BaseEntrance] Nincs bekötve PowerGenerator — a sebzés kimarad.");
                return;
            }

            powerGenerator.TakeDamage(damagePerHit);

            if (!destroyEntity) return;

            // A collider lehet child objektum (pl. külön hitbox), ezért a Rigidbody2D
            // gyökerét semmisítjük meg — így a teljes bomber eltűnik, nem csak a hitboxa.
            GameObject toDestroy = other.attachedRigidbody != null
                ? other.attachedRigidbody.gameObject
                : other.gameObject;

            Destroy(toDestroy);
        }
    }
}
