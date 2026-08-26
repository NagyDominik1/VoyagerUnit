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

            // Az átjutott bomber NEM megölés: célba ért, nem a játékos lőtte le.
            // Ezért néma eltávolítást kérünk, hogy az AnyEnemyDied esemény ne süljön el,
            // és ne növelje a GameStatsTracker kill-számlálóját.
            // Szándékosan csak a gyökéren keresünk EnemyHealth-t: a DespawnSilently a
            // SAJÁT GameObject-jét semmisíti meg, így egy child-on ülő komponens csak a
            // hitboxot vinné el a teljes bomber helyett.
            EnemyHealth enemyHealth = toDestroy.GetComponent<EnemyHealth>();

            if (enemyHealth != null)
                enemyHealth.DespawnSilently();
            else
                Destroy(toDestroy);   // fallback: EnemyHealth nélküli entitás (régi viselkedés)
        }
    }
}
