using UnityEngine;
using VoyagerUnit.Player;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Az ellenség mozgás- és viselkedés-logikája egy állapotgéppel:
    /// Patrol → Chase → Attack. Négy kulcsfeature teszi "okossá":
    ///  1) Line of Sight — csak akkor észlel, ha raycasttel tényleg látja a célt.
    ///  2) Wall Avoidance — előre néző whisker raycastekkel kikerüli a falakat.
    ///  3) Smooth Movement — SmoothDamp-pal simított sebesség (nincs rángatózás).
    ///  4) Waypoint Patrol — a spawn (home) körül rendezett járőr-pontokat jár be.
    /// A tényleges lövést az <see cref="EnemyWeapon"/> intézi az Attack állapot alapján.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAI : MonoBehaviour
    {
        /// <summary>Az ellenség lehetséges állapotai.</summary>
        public enum EnemyState { Patrol, Chase, Attack }

        [Header("Data")]
        [SerializeField] private EnemyData enemyData;   // a típust leíró asset

        [Header("Target")]
        [SerializeField] private Transform target;      // a drón Transform-ja (ha üres, tag alapján keressük)

        [Header("Perception & Avoidance")]
        [SerializeField] private LayerMask obstacleLayerMask;   // mely layer-eken vannak a falak/akadályok
        [SerializeField] private float wallCheckDistance = 2f;  // mennyire előre "néz" a whisker raycast

        [Header("Patrol")]
        [SerializeField] private float patrolRadius = 5f;       // a home körüli járőr sugár
        [SerializeField] private float patrolWaitTime = 1.5f;   // mennyit vár egy waypoint-nál (mp)

        [Header("Movement Smoothing")]
        [SerializeField] private float velocitySmoothTime = 0.2f; // SmoothDamp idő a sebesség simításához

        private EnemyState currentState = EnemyState.Patrol;
        private Rigidbody2D rb;
        private EnemyHealth health;

        private Vector2 homePosition;           // a spawn helye (a patrol középpontja)
        private Vector2 currentPatrolTarget;    // aktuális járőr-waypoint
        private float patrolWaitTimer;          // várakozás visszaszámláló a waypoint-nál

        private Vector2 currentVelocity;        // SmoothDamp belső segédváltozója
        private Vector2 desiredVelocity;        // az állapot által kívánt sebesség (ide simítunk)

        // Debug gizmókhoz: az utolsó frame LOS eredménye
        private bool lastCanSeeTarget;

        /// <summary>Az ellenség aktuális állapota — az EnemyWeapon ezt figyeli.</summary>
        public EnemyState CurrentState => currentState;

        /// <summary>A követett cél (jellemzően a játékos drón).</summary>
        public Transform Target => target;

        /// <summary>Az ellenség adat-assetje — a fegyver innen olvassa a paramétereket.</summary>
        public EnemyData EnemyData => enemyData;

        /// <summary>
        /// Futásidőben lecseréli az ellenség adat-assetjét. Így ugyanaz a prefab
        /// jelenetenként más paraméterekkel (HP, sebesség, sebzés) spawn-olható —
        /// lásd <see cref="WaveManager"/> overrideEnemyData mezőjét.
        /// Null értéket figyelmen kívül hagy, hogy a meglévő adat ne veszhessen el.
        /// </summary>
        /// <param name="newData">Az új EnemyData asset.</param>
        public void SetEnemyData(EnemyData newData)
        {
            if (newData == null) return;
            enemyData = newData;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f; // 2D space — nincs gravitáció

            health = GetComponent<EnemyHealth>();

            // A spawn pozíció lesz a járőrözés középpontja
            homePosition = transform.position;
            PickNewPatrolTarget();
        }

        private void Start()
        {
            // Ha nincs kézzel beállított cél, tag alapján keressük a játékost
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    target = player.transform;
            }
        }

        private void Update()
        {
            // Halott ellenség megáll és nem cselekszik
            if (health != null && !health.IsAlive)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            // Cél nélkül nincs mit tenni
            if (target == null)
                return;

            // Adat nélkül nem tudjuk a távolság-küszöböket
            if (enemyData == null)
                return;

            float distToTarget = Vector2.Distance(transform.position, target.position);
            bool canSeeTarget = HasLineOfSight();
            lastCanSeeTarget = canSeeTarget;

            // --- Állapotváltások: csak akkor üldöz/támad, ha LÁTJA a célt ---
            if (canSeeTarget && distToTarget <= enemyData.AttackRange)
                currentState = EnemyState.Attack;
            else if (canSeeTarget && distToTarget <= enemyData.DetectRange)
                currentState = EnemyState.Chase;
            else
                currentState = EnemyState.Patrol;

            // --- Az aktuális állapot beállítja a desiredVelocity-t ---
            switch (currentState)
            {
                case EnemyState.Patrol:
                    DoPatrol();
                    break;
                case EnemyState.Chase:
                    DoChase();
                    break;
                case EnemyState.Attack:
                    DoAttack();
                    break;
            }

            // --- Simított sebesség alkalmazása (nincs hirtelen rángatózás) ---
            rb.linearVelocity = Vector2.SmoothDamp(rb.linearVelocity, desiredVelocity,
                ref currentVelocity, velocitySmoothTime);
        }

        /// <summary>
        /// Van-e akadálytalan rálátás a célra? Raycast a cél felé az akadály-layer-eken;
        /// ha bármi közbeesik, nincs látás.
        /// </summary>
        /// <returns>Igaz, ha nincs akadály az ellenség és a cél között.</returns>
        private bool HasLineOfSight()
        {
            if (target == null)
                return false;

            Vector2 origin = transform.position;
            Vector2 dir = ((Vector2)target.position - origin).normalized;
            float dist = Vector2.Distance(origin, target.position);

            RaycastHit2D hit = Physics2D.Raycast(origin, dir, dist, obstacleLayerMask);
            return hit.collider == null; // nincs akadály közte → lát
        }

        // Járőrözés: a home körüli waypoint felé megy, ott vár, majd új pontot választ
        private void DoPatrol()
        {
            float distToWaypoint = Vector2.Distance(transform.position, currentPatrolTarget);

            if (distToWaypoint < 0.5f)
            {
                // Megérkezett — várakozás, majd új waypoint
                desiredVelocity = Vector2.zero;
                patrolWaitTimer += Time.deltaTime;
                if (patrolWaitTimer >= patrolWaitTime)
                {
                    PickNewPatrolTarget();
                    patrolWaitTimer = 0f;
                }
            }
            else
            {
                Vector2 dir = (currentPatrolTarget - (Vector2)transform.position).normalized;
                dir = ApplyWallAvoidance(dir);
                desiredVelocity = dir * enemyData.PatrolSpeed;
                RotateTowards(dir);
            }
        }

        // Üldözés: a cél felé, akadálykerüléssel, teljes sebességgel
        private void DoChase()
        {
            Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
            dir = ApplyWallAvoidance(dir);
            desiredVelocity = dir * enemyData.MoveSpeed;
            RotateTowards(dir);
        }

        // Támadás: megáll, a célra fordul (az EnemyWeapon lő)
        private void DoAttack()
        {
            desiredVelocity = Vector2.zero; // megáll támadáskor
            Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
            RotateTowards(dir);
        }

        /// <summary>
        /// Whisker-alapú akadálykerülés: 3 raycast (bal +30°, közép, jobb -30°) a kívánt
        /// irányban. Ha a közép szabad, marad az eredeti irány; különben a szabad oldal
        /// felé fordul; ha minden blokkolt, visszafordul.
        /// </summary>
        /// <param name="desiredDir">Az eredetileg kívánt (normalizált) mozgásirány.</param>
        /// <returns>A módosított, akadálymentes mozgásirány.</returns>
        private Vector2 ApplyWallAvoidance(Vector2 desiredDir)
        {
            float baseAngle = Mathf.Atan2(desiredDir.y, desiredDir.x) * Mathf.Rad2Deg;
            float leftAngle = baseAngle + 30f;
            float rightAngle = baseAngle - 30f;

            Vector2 leftDir = new Vector2(Mathf.Cos(leftAngle * Mathf.Deg2Rad), Mathf.Sin(leftAngle * Mathf.Deg2Rad));
            Vector2 rightDir = new Vector2(Mathf.Cos(rightAngle * Mathf.Deg2Rad), Mathf.Sin(rightAngle * Mathf.Deg2Rad));

            bool centerBlocked = Physics2D.Raycast(transform.position, desiredDir, wallCheckDistance, obstacleLayerMask).collider != null;
            bool leftBlocked = Physics2D.Raycast(transform.position, leftDir, wallCheckDistance, obstacleLayerMask).collider != null;
            bool rightBlocked = Physics2D.Raycast(transform.position, rightDir, wallCheckDistance, obstacleLayerMask).collider != null;

            // Szabad az út előre
            if (!centerBlocked)
                return desiredDir;

            // Közép blokkolva → fordulj a szabad oldal felé
            if (!leftBlocked)
                return leftDir;
            if (!rightBlocked)
                return rightDir;

            // Minden blokkolva → fordulj visszafelé
            return -desiredDir;
        }

        // Új járőr-waypoint választása a home körüli gyűrűből (fél-sugár és teljes sugár között)
        private void PickNewPatrolTarget()
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(patrolRadius * 0.5f, patrolRadius);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
            currentPatrolTarget = homePosition + offset;
        }

        // Fokozatos elfordítás a kívánt irányba (a sprite "felfelé" néz, ezért -90°)
        private void RotateTowards(Vector2 direction)
        {
            if (direction.magnitude < 0.01f)
                return;

            float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            float currentAngle = rb.rotation;
            float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, enemyData.RotationSpeed * Time.deltaTime);
            rb.MoveRotation(newAngle);
        }

        // --- Debug vizualizáció a Scene nézetben (csak kijelölve) ---
        private void OnDrawGizmosSelected()
        {
            // Detect range — sárga
            if (enemyData != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, enemyData.DetectRange);

                // Attack range — piros
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, enemyData.AttackRange);
            }

            // Aktuális patrol waypoint — kék pont (csak play mode-ban értelmes)
            if (Application.isPlaying)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawSphere(currentPatrolTarget, 0.2f);

                // Vonal a cél felé: zöld ha lát, piros ha nem
                if (target != null)
                {
                    Gizmos.color = lastCanSeeTarget ? Color.green : Color.red;
                    Gizmos.DrawLine(transform.position, target.position);
                }
            }
        }
    }
}
