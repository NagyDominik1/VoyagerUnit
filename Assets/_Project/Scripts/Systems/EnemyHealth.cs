using System;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Az ellenség HP rendszere. Kezeli a sebzést és a halált.
    /// Szándékosan ugyanolyan interfészt kínál mint a PlayerHealth
    /// (TakeDamage, CurrentHealth, MaxHealth, IsAlive), hogy a Projectile
    /// mindkettőt sebezhesse. (Később közös IDamageable interface is jöhet.)
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHealth : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private EnemyData enemyData;   // a típust leíró asset (innen jön a maxHealth)

        private int currentHealth;                      // aktuális életerő

        /// <summary>Akkor sül el, ha az életerő megváltozik. (current, max)</summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>Akkor sül el, ha az ellenség meghal (HP 0-ra esik).</summary>
        public event Action OnEnemyDied;

        /// <summary>Aktuális életerő.</summary>
        public int CurrentHealth => currentHealth;

        /// <summary>Maximális életerő (az EnemyData-ból).</summary>
        public int MaxHealth => enemyData != null ? enemyData.MaxHealth : 0;

        /// <summary>Igaz, amíg az ellenség életben van (HP > 0).</summary>
        public bool IsAlive => currentHealth > 0;

        private void Awake()
        {
            // Induláskor teljes életerő az adat alapján
            if (enemyData != null)
                currentHealth = enemyData.MaxHealth;
        }

        /// <summary>
        /// Sebzést okoz az ellenségnek. Halott állapotban nincs hatása.
        /// HP 0-ra csökkenésekor eseményt küld és megsemmisül (rövid késleltetéssel,
        /// hogy a feliratkozott eventek még lefussanak).
        /// </summary>
        /// <param name="amount">A levonandó életerő mennyisége.</param>
        public void TakeDamage(int amount)
        {
            // Halottat nem sebzünk tovább
            if (!IsAlive)
                return;

            currentHealth = Mathf.Max(0, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, MaxHealth);

            if (currentHealth <= 0)
            {
                // Halál — értesítjük a feliratkozókat (pl. health bar fade-out)
                OnEnemyDied?.Invoke();

                // Rövid késleltetés, hogy az eventek (tween-ek) elinduljanak
                Destroy(gameObject, 0.1f);
            }
        }
    }
}
