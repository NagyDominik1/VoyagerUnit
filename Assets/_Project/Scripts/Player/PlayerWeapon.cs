using UnityEngine;
using UnityEngine.InputSystem;
using VoyagerUnit.Systems;

namespace VoyagerUnit.Player
{
    /// <summary>
    /// A drón lőfegyvere. Space lenyomására cooldown-nal lövedéket spawnol
    /// a firePoint-ból, a drón orientációja (transform.up) irányába.
    /// Az aktív fegyvert egy <see cref="WeaponData"/> asset írja le.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerWeapon : MonoBehaviour
    {
        [Header("Weapon")]
        [SerializeField] private WeaponData currentWeapon;  // az aktív fegyver adatai
        [SerializeField] private Transform firePoint;       // honnan jön ki a lövedék (drón orra)

        private float cooldownTimer; // hátralévő cooldown idő

        /// <summary>Az aktuálisan felszerelt fegyver adatai (null, ha nincs fegyver).</summary>
        public WeaponData CurrentWeapon => currentWeapon;

        /// <summary>
        /// Futásidőben lecseréli az aktív fegyvert — pl. küldetés-jutalomként kapott
        /// upgrade esetén (lásd <see cref="VoyagerUnit.Systems.NPC"/> weaponReward mezőjét).
        /// Null értéket figyelmen kívül hagy, hogy a játékos ne maradhasson fegyver nélkül.
        /// </summary>
        /// <param name="newWeapon">Az új fegyver adat-assetje.</param>
        public void SetCurrentWeapon(WeaponData newWeapon)
        {
            if (newWeapon == null) return;

            currentWeapon = newWeapon;
            cooldownTimer = 0f; // az új fegyverrel azonnal lehet lőni

            Debug.Log($"[PlayerWeapon] Weapon changed to '{newWeapon.WeaponName}'.");
        }

        private void Update()
        {
            // Cooldown visszaszámlálás
            if (cooldownTimer > 0f)
                cooldownTimer -= Time.deltaTime;

            // Fegyver nélkül nincs mit tennünk
            if (currentWeapon == null)
                return;

            // Új Input System: billentyűzet hiányában kilépünk
            if (Keyboard.current == null)
                return;

            // Space tartva + lejárt cooldown → lövés
            if (Keyboard.current.spaceKey.isPressed && cooldownTimer <= 0f)
            {
                Fire();
                cooldownTimer = currentWeapon.Cooldown;
            }
        }

        /// <summary>
        /// Egy lövedék kilövése a firePoint pozíciójából, a drón felfelé irányába.
        /// </summary>
        private void Fire()
        {
            // Lövés hang (event-driven — nem kell saját AudioSource)
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayShootPlayer();

            if (currentWeapon.ProjectilePrefab == null)
                return;

            // FirePoint hiányában a drón saját pozíciójából lövünk
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            Quaternion spawnRot = transform.rotation;

            GameObject proj = Instantiate(currentWeapon.ProjectilePrefab, spawnPos, spawnRot);

            Projectile p = proj.GetComponent<Projectile>();
            if (p != null)
            {
                // A drón "felfelé" iránya a lövés iránya (2D-ben az orr)
                p.Initialize(
                    transform.up,
                    currentWeapon.ProjectileSpeed,
                    currentWeapon.Damage,
                    currentWeapon.ProjectileLifetime,
                    gameObject);
            }
        }
    }
}
