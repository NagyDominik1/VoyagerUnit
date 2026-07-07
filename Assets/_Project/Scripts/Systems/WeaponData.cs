using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egy fegyver típust leíró ScriptableObject — data-driven design.
    /// Új fegyver = új asset (jobb klikk → Create → Voyager Unit → Weapon Data).
    /// </summary>
    [CreateAssetMenu(fileName = "NewWeapon", menuName = "Voyager Unit/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string weaponName = "Alap Bullet"; // fegyver megjelenített neve

        [Header("Projectile")]
        [SerializeField] private GameObject projectilePrefab;       // a lövedék prefab
        [SerializeField] private float projectileSpeed = 12f;       // lövedék sebessége (egység/mp)
        [SerializeField] private float projectileLifetime = 3f;     // meddig él a lövedék (mp)

        [Header("Combat")]
        [SerializeField] private float cooldown = 0.3f;             // két lövés közötti idő (mp)
        [SerializeField] private int damage = 25;                   // egy találat sebzése

        /// <summary>A fegyver megjelenített neve.</summary>
        public string WeaponName => weaponName;

        /// <summary>A kilőtt lövedék prefab-ja.</summary>
        public GameObject ProjectilePrefab => projectilePrefab;

        /// <summary>Két lövés közötti minimális idő másodpercben.</summary>
        public float Cooldown => cooldown;

        /// <summary>A lövedék mozgási sebessége.</summary>
        public float ProjectileSpeed => projectileSpeed;

        /// <summary>A lövedék élettartama másodpercben (utána automatikusan megsemmisül).</summary>
        public float ProjectileLifetime => projectileLifetime;

        /// <summary>Egy találat sebzésértéke.</summary>
        public int Damage => damage;
    }
}
