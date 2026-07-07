using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egy ellenség típust leíró ScriptableObject — data-driven design.
    /// Új ellenség = új asset (jobb klikk → Create → Voyager Unit → Enemy Data).
    /// Adat-only osztály: nincs benne viselkedés, csak paraméterek.
    /// </summary>
    [CreateAssetMenu(fileName = "NewEnemyData", menuName = "Voyager Unit/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string enemyName = "Fighter";   // ellenség megjelenített neve

        [Header("Health")]
        [SerializeField] private int maxHealth = 100;            // maximális életerő

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 3f;           // üldözési (chase) sebesség
        [SerializeField] private float patrolSpeed = 1.5f;       // járőr sebesség (lassabb mint chase)
        [SerializeField] private float rotationSpeed = 180f;     // fordulási sebesség (fok/mp)

        [Header("Perception & Combat")]
        [SerializeField] private float detectRange = 8f;         // észlelési távolság
        [SerializeField] private float attackRange = 5f;         // lőtávolság
        [SerializeField] private float attackCooldown = 1.0f;    // két lövés közötti idő (mp)
        [SerializeField] private WeaponData weapon;              // a használt fegyver

        [Header("Patrol")]
        [SerializeField] private float patrolChangeDirTime = 3f; // hány mp-nként vált irányt patrol-ban

        /// <summary>Az ellenség megjelenített neve.</summary>
        public string EnemyName => enemyName;

        /// <summary>Maximális életerő.</summary>
        public int MaxHealth => maxHealth;

        /// <summary>Üldözési (chase) mozgási sebesség.</summary>
        public float MoveSpeed => moveSpeed;

        /// <summary>Járőr (patrol) mozgási sebesség — jellemzően lassabb mint a chase.</summary>
        public float PatrolSpeed => patrolSpeed;

        /// <summary>Fordulási sebesség fok/mp-ben — milyen gyorsan fordul a célra.</summary>
        public float RotationSpeed => rotationSpeed;

        /// <summary>Észlelési távolság — ezen belül üldözőbe vesz.</summary>
        public float DetectRange => detectRange;

        /// <summary>Lőtávolság — ezen belül megáll és tüzel.</summary>
        public float AttackRange => attackRange;

        /// <summary>Két lövés közötti minimális idő másodpercben.</summary>
        public float AttackCooldown => attackCooldown;

        /// <summary>Az ellenség által használt fegyver.</summary>
        public WeaponData Weapon => weapon;

        /// <summary>Járőr közben ennyi mp-nként választ új irányt.</summary>
        public float PatrolChangeDirTime => patrolChangeDirTime;
    }
}
