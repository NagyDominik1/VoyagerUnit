using System.Collections.Generic;
using UnityEngine;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Irányjelző nyíl a drón körül, ami dinamikusan váltja a célpontját.
    /// A drón gyerek-objektumára kerül. Prioritási sorrend:
    /// <list type="number">
    /// <item>Ha a játékos még nem beszélt az NPC-vel → az NPC felé mutat.</item>
    /// <item>Ha már beszélt és van élő ellenség a közelben → a LEGKÖZELEBBI ellenség felé.</item>
    /// <item>Ha nincs ellenség → vissza az NPC-re (jelzi, hogy vissza kell menni).</item>
    /// <item>Ha egyik sem érvényes → a nyíl elrejtőzik.</item>
    /// </list>
    /// A nyíl színe jelzi, mire mutat éppen.
    /// </summary>
    [DisallowMultipleComponent]
    public class NPCPointer : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Target")]
        [Tooltip("Az NPC, ami felé a nyíl mutat. A HasBeenTalkedTo állapota vezérli, " +
                 "hogy mikor vált át ellenség-követésre.")]
        [SerializeField] private NPC targetNpc;

        [Tooltip("Alternatív cél, ha nem NPC-re akarunk mutatni (pl. bázis, tereptárgy). " +
                 "Csak akkor használjuk, ha a Target Npc üres.")]
        [SerializeField] private Transform targetTransform;

        [Header("References")]
        [Tooltip("A nyíl sprite-ja. Ezt kapcsoljuk ki/be és színezzük.")]
        [SerializeField] private SpriteRenderer pointerSpriteRenderer;

        [Tooltip("A játékos (drón) transformja. Üresen hagyva az objektum szülőjét használjuk.")]
        [SerializeField] private Transform playerTransform;

        [Header("Placement")]
        [Tooltip("Milyen messze keringjen a nyíl a drón középpontjától.")]
        [SerializeField] private float distanceFromPlayer = 1.5f;

        [Tooltip("Ha a Drone sprite pivot nincs középen, ezzel korrigálhatod. " +
                 "Például X = 0.3 ha 0.3 unit-tal jobbra van a valódi közép. " +
                 "Az offset LOKÁLIS: a drón forgásával együtt fordul.")]
        [SerializeField] private Vector2 pivotOffset = Vector2.zero;

        [Header("Enemy Tracking")]
        [Tooltip("Ha be van pipálva, az első beszélgetés után a nyíl a legközelebbi " +
                 "élő ellenségre mutat. Kikapcsolva a régi viselkedés marad " +
                 "(beszélgetés után nincs ellenség-követés).")]
        [SerializeField] private bool trackEnemiesAfterNpc = true;

        [Tooltip("Ha nincs élő ellenség és a játékos már beszélt az NPC-vel, " +
                 "a nyíl visszamutat az NPC-re. Kikapcsolva ilyenkor elrejtőzik.")]
        [SerializeField] private bool returnToNpcWhenNoEnemies = true;

        [Tooltip("Csak ezen a sugáron belüli ellenségeket vesszük figyelembe. " +
                 "0 vagy kisebb érték → nincs távolsági korlát.")]
        [SerializeField] private float enemyDetectionRadius = 100f;

        [Tooltip("Milyen sűrűn keressük újra az ellenségeket a jelenetben (mp). " +
                 "A keresés drága, ezért nem minden frame-ben futtatjuk.")]
        [SerializeField] private float enemyRefreshInterval = 0.5f;

        [Header("Colors")]
        [Tooltip("A nyíl színe, amikor az NPC-re mutat.")]
        [SerializeField] private Color pointerColorTargetingNpc = Color.white;

        [Tooltip("A nyíl színe, amikor ellenségre mutat.")]
        [SerializeField] private Color pointerColorTargetingEnemy = Color.red;

        // --- Belső állapot ---

        // Az ellenség-keresés gyorsítótára; enemyRefreshInterval-onként frissül
        private readonly List<EnemyHealth> cachedEnemies = new List<EnemyHealth>();
        private float lastEnemyRefresh = float.NegativeInfinity;

        // Kézi elrejtés (MarkNpcTalkedTo) — felülír minden más állapotot
        private bool forceHidden;

        // --- Public állapot ---

        /// <summary>Igaz, ha a nyilat kézzel, véglegesen elrejtettük.</summary>
        public bool IsHidden => forceHidden;

        // -------------------------------------------------------

        private void Awake()
        {
            // A pointer a drón gyereke, így alapból a szülő a játékos.
            // Az Inspectorban felülírható, ha máshova kerül az objektum.
            if (playerTransform == null)
                playerTransform = transform.parent;

            // Ha nincs kézzel bekötve, a saját SpriteRenderer-ünket használjuk
            if (pointerSpriteRenderer == null)
                pointerSpriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            if (targetNpc == null && targetTransform == null)
            {
                Debug.LogWarning("[NPCPointer] Nincs cél beállítva (Target Npc / Target Transform) — " +
                                 "a nyíl csak ellenségre fog mutatni, ha van.", this);
            }

            if (playerTransform == null)
            {
                Debug.LogWarning("[NPCPointer] Nincs játékos transform (a szülő üres, és nincs " +
                                 "kézzel bekötve) — a nyíl rejtve marad.", this);
            }
        }

        private void Update()
        {
            if (playerTransform == null || pointerSpriteRenderer == null)
                return;

            Transform target = SelectTarget();

            if (target == null)
            {
                SetPointerVisible(false);
                return;
            }

            SetPointerVisible(true);
            UpdatePointerTransform(target);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Kiválasztja az aktuális célpontot a prioritási sorrend szerint, és
        /// beállítja hozzá a nyíl színét. Null visszatérés → a nyíl elrejtendő.
        /// </summary>
        private Transform SelectTarget()
        {
            // Kézi elrejtés mindent felülír
            if (forceHidden)
                return null;

            // Az NPC helyett használható a nyers Transform is (pl. bázis)
            Transform npcTarget = targetNpc != null ? targetNpc.transform : targetTransform;

            // NPC nélkül nincs "megszólítás" fogalom → úgy vesszük, mintha már beszéltünk volna,
            // így rögtön az ellenség-követés ága fut
            bool hasBeenTalkedTo = targetNpc == null || targetNpc.HasBeenTalkedTo;

            // ÁLLAPOT 1: még nem beszélt az NPC-vel → az NPC felé
            if (!hasBeenTalkedTo)
            {
                pointerSpriteRenderer.color = pointerColorTargetingNpc;
                return npcTarget;
            }

            // ÁLLAPOT 2: már beszélt és van élő ellenség → a legközelebbi felé
            if (trackEnemiesAfterNpc)
            {
                EnemyHealth nearestEnemy = FindNearestEnemy();
                if (nearestEnemy != null)
                {
                    pointerSpriteRenderer.color = pointerColorTargetingEnemy;
                    return nearestEnemy.transform;
                }
            }

            // ÁLLAPOT 3: nincs ellenség → vissza az NPC-re
            if (returnToNpcWhenNoEnemies && npcTarget != null)
            {
                pointerSpriteRenderer.color = pointerColorTargetingNpc;
                return npcTarget;
            }

            // ÁLLAPOT 4: nincs értelmes cél → elrejtés
            return null;
        }

        /// <summary>
        /// Megkeresi a legközelebbi ÉLŐ ellenséget a játékos körül. A jelenet-keresés
        /// drága, ezért az eredményt <see cref="enemyRefreshInterval"/> másodpercig
        /// gyorsítótárazzuk; a lista elemeit használat előtt egyenként ellenőrizzük.
        /// </summary>
        private EnemyHealth FindNearestEnemy()
        {
            // Cache frissítése, ha lejárt az intervallum
            if (Time.time - lastEnemyRefresh > enemyRefreshInterval)
            {
                cachedEnemies.Clear();
                cachedEnemies.AddRange(FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None));
                lastEnemyRefresh = Time.time;
            }

            EnemyHealth nearest = null;
            float nearestDist = float.MaxValue;
            Vector2 playerPos = playerTransform.position;

            foreach (EnemyHealth enemy in cachedEnemies)
            {
                // A cache két frissítés között elavulhat: közben meghalhatott vagy
                // megsemmisülhetett egy ellenség. Az IsAlive azért is kell, mert a
                // halál után az EnemyHealth 0.1 mp-ig még létezik (halál-animáció).
                if (enemy == null || !enemy.gameObject.activeInHierarchy || !enemy.IsAlive)
                    continue;

                float dist = Vector2.Distance(playerPos, enemy.transform.position);

                // 0 vagy kisebb sugár → nincs távolsági korlát
                if (enemyDetectionRadius > 0f && dist > enemyDetectionRadius)
                    continue;

                if (dist < nearestDist)
                {
                    nearest = enemy;
                    nearestDist = dist;
                }
            }

            return nearest;
        }

        // -------------------------------------------------------

        /// <summary>
        /// Végleg elrejti a nyilat, felülírva a célpont-választást. Akkor hívandó,
        /// ha külső logika dönti el, mikor teljesült a cél.
        /// </summary>
        public void MarkNpcTalkedTo()
        {
            if (forceHidden) return;

            forceHidden = true;
            SetPointerVisible(false);
        }

        // -------------------------------------------------------

        // A nyilat a drón köré pozicionálja és a megadott cél felé forgatja
        private void UpdatePointerTransform(Transform target)
        {
            // A keringés középpontja: a drón pozíciója a pivot-korrekcióval eltolva.
            // Az offset LOKÁLIS, vagyis a drón saját forgásához képest értendő —
            // TransformDirection forgatja át világkoordinátába, így pl. Y = 0.3
            // mindig "előre" mutat, bármerre is néz a drón.
            // pivotOffset (0,0) esetén ez pontosan a Transform.position (régi viselkedés).
            Vector3 worldOffset = playerTransform.TransformDirection(
                new Vector3(pivotOffset.x, pivotOffset.y, 0f));

            Vector2 pivotCenter = (Vector2)playerTransform.position + (Vector2)worldOffset;

            Vector2 direction = (Vector2)target.position - pivotCenter;

            // Ha a játékos pontosan a célon áll, nincs értelmes irány — hagyjuk, ahol van
            if (direction.sqrMagnitude < 0.0001f)
                return;

            direction.Normalize();

            // A nyíl a korrigált középpont körül, a cél irányában helyezkedik el.
            // FONTOS: VILÁGKOORDINÁTÁT állítunk, nem localPosition-t — a drón forog
            // (Rigidbody2D rotáció), és a localPosition a szülő elforgatott terében
            // értendő, így a nyíl együtt pörögne a drónnal a cél körül.
            // A Z-t a drónétól örököljük: a Vector2 → Vector3 implicit konverzió
            // 0-ra állítaná, ami elrontaná a rétegzést, ha a drón nem Z=0-n van.
            Vector2 placedPosition = pivotCenter + direction * distanceFromPlayer;
            transform.position = new Vector3(placedPosition.x, placedPosition.y,
                                             playerTransform.position.z);

            // A -90 fok azért kell, mert a nyíl sprite alapból FELFELÉ néz
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        // A sprite ki-/bekapcsolása (null-biztos)
        private void SetPointerVisible(bool visible)
        {
            if (pointerSpriteRenderer != null && pointerSpriteRenderer.enabled != visible)
                pointerSpriteRenderer.enabled = visible;
        }
    }
}
