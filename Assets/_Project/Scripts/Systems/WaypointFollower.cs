using System;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egy objektumot (jellemzően Bomber ellenséget) waypoint-lista mentén mozgat,
    /// menet közben a haladási irányba forgatja. Az utolsó waypoint elérésekor megáll
    /// és elsüti az <see cref="OnFinalWaypointReached"/> eseményt — a tower defense
    /// pályán ez jelenti, hogy a bomber elérte a bázist.
    /// A waypoint-lista futásidőben is beállítható (<see cref="SetWaypoints"/>), így a
    /// <see cref="WaveManager"/> spawn pontonként más útvonalat adhat ugyanannak a prefabnak.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class WaypointFollower : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Path")]
        [Tooltip("Az útvonal pontjai sorrendben. Futásidőben felülírható a SetWaypoints() hívással.")]
        [SerializeField] private Transform[] waypoints;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.5f;         // haladási sebesség (egység/mp)
        [SerializeField] private float rotationSpeed = 180f;     // fordulási sebesség (fok/mp)

        [Tooltip("Ennél közelebb érve a waypoint teljesítettnek számít.")]
        [SerializeField] private float arrivalThreshold = 0.2f;

        // --- Események ---

        /// <summary>Az utolsó waypoint elérésekor sül el (a bomber célba ért).</summary>
        public event Action OnFinalWaypointReached;

        // --- Belső állapot ---

        private Rigidbody2D rb;
        private int currentIndex;
        private bool isFinished;

        // --- Public állapot ---

        /// <summary>A most célba vett waypoint indexe.</summary>
        public int CurrentWaypointIndex => currentIndex;

        /// <summary>Igaz, amíg van hátralévő waypoint (még úton van).</summary>
        public bool IsMoving => !isFinished && waypoints != null && waypoints.Length > 0;

        // -------------------------------------------------------

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;   // 2D space — nincs gravitáció
            currentIndex = 0;
        }

        private void Update()
        {
            // Célba ért — nincs több teendő
            if (isFinished) return;

            // Útvonal nélkül nem mozgunk (pl. ha a WaveManager nem kötött be waypointokat)
            if (waypoints == null || waypoints.Length == 0) return;

            // Kihagyjuk az esetleges üres (törölt vagy be nem kötött) pontokat
            while (currentIndex < waypoints.Length && waypoints[currentIndex] == null)
                currentIndex++;

            if (currentIndex >= waypoints.Length)
            {
                FinishPath();
                return;
            }

            Vector2 target = waypoints[currentIndex].position;
            Vector2 direction = (target - (Vector2)transform.position).normalized;

            rb.linearVelocity = direction * moveSpeed;
            RotateTowards(direction);

            // Megérkeztünk ehhez a ponthoz → lépünk a következőre
            if (Vector2.Distance(transform.position, target) < arrivalThreshold)
            {
                currentIndex++;

                if (currentIndex >= waypoints.Length)
                    FinishPath();
            }
        }

        // -------------------------------------------------------

        /// <summary>
        /// Új útvonalat állít be és újraindítja a követést az első ponttól.
        /// A <see cref="WaveManager"/> hívja közvetlenül a spawn után, hogy a
        /// spawn ponthoz tartozó útvonalat kapja meg a frissen létrehozott ellenség.
        /// </summary>
        /// <param name="newWaypoints">Az új útvonal pontjai sorrendben.</param>
        public void SetWaypoints(Transform[] newWaypoints)
        {
            waypoints = newWaypoints;
            currentIndex = 0;
            isFinished = false;
        }

        // -------------------------------------------------------

        // Az útvonal vége: megállunk és jelzünk a feliratkozóknak
        private void FinishPath()
        {
            isFinished = true;

            if (rb != null)
                rb.linearVelocity = Vector2.zero;

            OnFinalWaypointReached?.Invoke();
        }

        // Fokozatos elfordítás a haladási irányba (a sprite "felfelé" néz, ezért -90°)
        private void RotateTowards(Vector2 direction)
        {
            if (direction.magnitude < 0.01f)
                return;

            float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            float newAngle = Mathf.MoveTowardsAngle(rb.rotation, targetAngle, rotationSpeed * Time.deltaTime);
            rb.MoveRotation(newAngle);
        }

        // --- Debug vizualizáció a Scene nézetben (csak kijelölve) ---
        private void OnDrawGizmosSelected()
        {
            if (waypoints == null || waypoints.Length == 0) return;

            Gizmos.color = Color.cyan;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;

                Gizmos.DrawWireSphere(waypoints[i].position, 0.3f);

                // Vonal az előző ponttól (az útvonal iránya jól látszik a Scene-ben)
                if (i > 0 && waypoints[i - 1] != null)
                    Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
            }
        }
    }
}
