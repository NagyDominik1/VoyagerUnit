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

        [Header("Death FX (opcionális)")]
        [Tooltip("Halálkor példányosított robbanás-prefab. Üresen hagyva nincs effekt " +
                 "(régi viselkedés).")]
        [SerializeField] private GameObject explosionPrefab = null;

        [Tooltip("A robbanás méret-szorzója. Ugyanaz a prefab használható több " +
                 "ellenségtípushoz: Fighter ≈ 1, Bomber ≈ 2.")]
        [SerializeField] private float explosionScale = 1f;

        private int currentHealth;                      // aktuális életerő

        /// <summary>Akkor sül el, ha az életerő megváltozik. (current, max)</summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>Akkor sül el, ha az ellenség meghal (HP 0-ra esik).</summary>
        public event Action OnEnemyDied;

        /// <summary>
        /// Globális esemény: BÁRMELYIK ellenség halálakor elsül, a paramétere az
        /// elhunyt komponens. Statikus, ezért a futásidőben spawn-olt ellenségekre
        /// (hullámok, bomberek) is működik anélkül, hogy egyenként fel kellene
        /// iratkozni rájuk — a <see cref="GameStatsTracker"/> ezt használja.
        /// FONTOS: a feliratkozóknak OnDisable-ben le KELL iratkozniuk, különben a
        /// referenciájuk bennragad a jelenetváltás után.
        /// </summary>
        public static event Action<EnemyHealth> AnyEnemyDied;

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
        /// Futásidőben lecseréli az adat-assetet, és az új maxHealth-re tölti fel az
        /// életerőt. A <see cref="WaveManager"/> hívja közvetlenül a spawn után, hogy
        /// ugyanaz a prefab jelenetenként más keménységgel jöhessen létre.
        /// Null értéket figyelmen kívül hagy (a meglévő adat marad).
        /// </summary>
        /// <param name="newData">Az új EnemyData asset.</param>
        public void SetEnemyData(EnemyData newData)
        {
            if (newData == null) return;

            enemyData = newData;

            // Teljes életerő az új adat alapján (a spawn utáni azonnali híváskor ez
            // felülírja az Awake-ben beállított, prefab-alapú értéket)
            currentHealth = newData.MaxHealth;

            // A health bar így azonnal az új maximumhoz igazodik
            OnHealthChanged?.Invoke(currentHealth, MaxHealth);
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

                // Globális értesítés a statisztika-gyűjtőnek (és bármely más figyelőnek)
                AnyEnemyDied?.Invoke(this);

                // Robbanás-effekt a halál helyén (explosionPrefab == null → kimarad)
                SpawnExplosion();

                // Rövid késleltetés, hogy az eventek (tween-ek) elinduljanak
                Destroy(gameObject, 0.1f);
            }
        }

        /// <summary>
        /// Néma eltávolítás: az ellenség megsemmisül anélkül, hogy megölésnek
        /// számítana. NEM tüzeli az <see cref="OnEnemyDied"/> és az
        /// <see cref="AnyEnemyDied"/> eseményt, így nem kerül bele a
        /// <see cref="GameStatsTracker"/> kill-számlálójába, és robbanás-effekt
        /// sem jön létre.
        ///
        /// Akkor kell hívni, ha az ellenség nem a játékos érdeméből tűnik el —
        /// pl. a <see cref="BaseEntrance"/>-en átjutó bomber, ami "célba ért",
        /// nem pedig elpusztult.
        /// </summary>
        public void DespawnSilently()
        {
            // Az életerőt lenullázzuk, hogy a még úton lévő lövedékek ne tudják
            // "megölni" a megsemmisítés és a tényleges Destroy közötti pillanatban
            // (a TakeDamage az IsAlive guardon azonnal visszatér)
            currentHealth = 0;

            Destroy(gameObject);
        }

        // -------------------------------------------------------

        // Példányosítja a robbanás-effektet az ellenség pozíciójában, és ráállítja
        // az ellenségtípushoz tartozó méretet. Prefab nélkül nem csinál semmit.
        private void SpawnExplosion()
        {
            if (explosionPrefab == null) return;

            // FONTOS: a robbanás NEM az ellenség gyereke — az ellenség 0.1 mp múlva
            // megsemmisül, és magával vinné az effektet is
            GameObject explosion = Instantiate(explosionPrefab, transform.position, Quaternion.identity);

            ExplosionEffect fx = explosion.GetComponent<ExplosionEffect>();
            if (fx != null)
                fx.SetScale(explosionScale);
        }
    }
}
