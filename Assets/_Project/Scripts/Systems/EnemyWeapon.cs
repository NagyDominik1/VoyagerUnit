using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Az ellenség lőfegyvere. Csak akkor tüzel, ha az <see cref="EnemyAI"/>
    /// Attack állapotban van, és betartja a fegyver cooldown-ját.
    /// A lövedéket az EnemyData.Weapon (WeaponData) írja le.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyAI))]
    public class EnemyWeapon : MonoBehaviour
    {
        [Header("Fire")]
        [SerializeField] private Transform firePoint;   // ahonnan a lövedék indul (ha üres, a transform)

        private EnemyAI ai;                             // az AI, aminek az állapotát figyeljük
        private float cooldownTimer;                    // hátralévő idő a következő lövésig

        private void Awake()
        {
            ai = GetComponent<EnemyAI>();
        }

        private void Update()
        {
            // Cooldown visszaszámlálás
            if (cooldownTimer > 0f)
                cooldownTimer -= Time.deltaTime;

            // Csak támadó állapotban lövünk
            if (ai.CurrentState != EnemyAI.EnemyState.Attack)
                return;

            // Cél nélkül nincs mire lőni
            if (ai.Target == null)
                return;

            // Adat vagy fegyver hiányában nem lövünk
            if (ai.EnemyData == null || ai.EnemyData.Weapon == null)
                return;

            // Ha lejárt a cooldown, tüzelünk és újraindítjuk
            if (cooldownTimer <= 0f)
            {
                Fire();
                cooldownTimer = ai.EnemyData.AttackCooldown;
            }
        }

        // Kilő egy lövedéket a firePoint-ból (vagy a transform-ból) a "fel" irányba
        private void Fire()
        {
            // Ellenség lövés hang
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayShootEnemy();

            WeaponData weapon = ai.EnemyData.Weapon;
            if (weapon.ProjectilePrefab == null)
                return;

            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            Quaternion spawnRot = transform.rotation;

            GameObject proj = Instantiate(weapon.ProjectilePrefab, spawnPos, spawnRot);

            Projectile p = proj.GetComponent<Projectile>();
            if (p != null)
            {
                // transform.up = az ellenség aktuális "orra" (a RotateTowards a célra fordítja)
                p.Initialize(transform.up, weapon.ProjectileSpeed, weapon.Damage, weapon.ProjectileLifetime, gameObject);
            }
        }
    }
}
