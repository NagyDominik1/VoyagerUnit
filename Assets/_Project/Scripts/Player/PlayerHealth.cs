using System;
using UnityEngine;
using VoyagerUnit.Systems;

namespace VoyagerUnit.Player
{
    /// <summary>
    /// A drón HP rendszere. Kezeli a sebzést, gyógyítást és az "i-frame"
    /// (sebezhetetlenségi) időablakot. Eseményeken keresztül értesíti a UI-t
    /// és a játékmenet logikát (pl. Game Over).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private int maxHealth = 100;               // maximális életerő
        [SerializeField] private float invulnerabilityTime = 0.5f;  // sebzés utáni i-frame ideje (mp)

        private int currentHealth;       // aktuális életerő
        private bool isInvulnerable;     // épp sebezhetetlen-e
        private float invulnTimer;       // hátralévő i-frame idő
        private PlayerShield shield;     // opcionális pajzs (ha van a drónon)

        /// <summary>Akkor sül el, ha az életerő megváltozik. (current, max)</summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>Akkor sül el, ha a játékos meghal (HP 0-ra esik).</summary>
        public event Action OnPlayerDied;

        /// <summary>Aktuális életerő.</summary>
        public int CurrentHealth => currentHealth;

        /// <summary>Maximális életerő.</summary>
        public int MaxHealth => maxHealth;

        /// <summary>Igaz, amíg a játékos életben van (HP > 0).</summary>
        public bool IsAlive => currentHealth > 0;

        private void Awake()
        {
            // Induláskor teljes életerő
            currentHealth = maxHealth;

            // A pajzs komponens ugyanezen a GameObject-en lehet (opcionális)
            shield = GetComponent<PlayerShield>();
        }

        private void Update()
        {
            // I-frame visszaszámlálás
            if (isInvulnerable)
            {
                invulnTimer -= Time.deltaTime;
                if (invulnTimer <= 0f)
                    isInvulnerable = false;
            }
        }

        /// <summary>
        /// Sebzést okoz a játékosnak. Halott vagy sebezhetetlen állapotban nincs hatása.
        /// </summary>
        /// <param name="amount">A levonandó életerő mennyisége.</param>
        public void TakeDamage(int amount)
        {
            // Halottat vagy sebezhetetlen célt nem sebzünk
            if (!IsAlive || isInvulnerable)
                return;

            int remainingDamage = amount;

            // Először a pajzs fogja el a sebzést (ha aktív), és csak a maradék jut a HP-re
            if (shield != null && shield.IsActive)
                remainingDamage = shield.AbsorbDamage(amount);

            // Ha a pajzs mindent elnyelt, a HP nem sérül (nincs i-frame sem)
            if (remainingDamage <= 0)
                return;

            currentHealth = Mathf.Max(0, currentHealth - remainingDamage);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0)
            {
                // Halál
                OnPlayerDied?.Invoke();

                // Game Over hang
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayGameOver();
            }
            else
            {
                // Túlélt találat → i-frame indítása
                isInvulnerable = true;
                invulnTimer = invulnerabilityTime;
            }
        }

        /// <summary>
        /// Gyógyítja a játékost, de a maxHealth fölé nem. Halott állapotban nincs hatása.
        /// </summary>
        /// <param name="amount">A hozzáadandó életerő mennyisége.</param>
        public void Heal(int amount)
        {
            if (!IsAlive)
                return;

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
    }
}
