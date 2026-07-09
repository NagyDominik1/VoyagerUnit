using UnityEngine;
using VoyagerUnit.Player;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egy lövedék. Egyenes vonalban mozog (Rigidbody2D velocity), és trigger
    /// ütközéskor sebzi a célt (ha van <see cref="PlayerHealth"/>-je), különben
    /// egyszerűen megsemmisül (pl. fal, tilemap akadály).
    /// A kilövőt nem sebzi.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        private Vector2 direction;   // normalizált mozgásirány
        private float speed;         // sebesség (egység/mp)
        private int damage;          // okozott sebzés
        private GameObject shooter;  // aki kilőtte (őt nem sebzi)
        private Rigidbody2D rb;      // a lövedék Rigidbody2D-je

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f; // 2D space — nincs gravitáció

            // A lövedék collider-e mindig trigger legyen
            GetComponent<Collider2D>().isTrigger = true;
        }

        /// <summary>
        /// Beállítja a lövedék paramétereit és azonnal mozgásba hozza.
        /// FONTOS: ezt az Instantiate után, a Start() előtt hívjuk meg.
        /// A rb komponens már él (Awake lefutott), ezért itt rögtön beállítjuk
        /// a sebességet — nem várunk Start()-ra.
        /// </summary>
        /// <param name="dir">Mozgásirány (nem kell normalizálni).</param>
        /// <param name="spd">Sebesség.</param>
        /// <param name="dmg">Sebzés.</param>
        /// <param name="lifetime">Élettartam mp-ben (utána megsemmisül).</param>
        /// <param name="sourceShooter">A kilövő GameObject.</param>
        public void Initialize(Vector2 dir, float spd, int dmg, float lifetime, GameObject sourceShooter)
        {
            direction = dir.normalized;
            speed = spd;
            damage = dmg;
            shooter = sourceShooter;

            // Biztonság kedvéért: ha valamiért még nincs rb referencia, szerezzük meg
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            // Azonnali sebesség beállítás — nem várunk a Start()-ra
            rb.linearVelocity = direction * speed;

            // Automatikus megsemmisülés az élettartam lejártakor
            Destroy(gameObject, lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 1) Önmagát (a kilövőt) nem sebzi
            if (other.gameObject == shooter)
                return;

            // 2) A kilövő child-jait sem (pl. fegyver, hitbox a drónon)
            if (shooter != null && other.transform.IsChildOf(shooter.transform))
                return;

            // 3a) Játékost sebez? (a Health a szülőn is lehet)
            PlayerHealth ph = other.GetComponentInParent<PlayerHealth>();
            if (ph != null && ph.gameObject != shooter)
            {
                // Becsapódás hang
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayImpact();

                ph.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            // 3b) Ellenséget sebez? (a Health a szülőn is lehet)
            EnemyHealth eh = other.GetComponentInParent<EnemyHealth>();
            if (eh != null && eh.gameObject != shooter)
            {
                // Becsapódás hang
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayImpact();

                eh.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            // 4) A lövedék CSAK nem-trigger collider-re semmisül meg
            //    (fal, tilemap akadály, solid collider)
            if (!other.isTrigger)
            {
                Destroy(gameObject);
                return;
            }

            // 5) Bármi más trigger (Crystal, NPC, CameraBounds, WorldBounds)
            //    — figyelmen kívül hagyjuk, a lövedék megy tovább
        }
    }
}
