using System;
using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// A védendő bázis (energiagenerátor) közös életereje a tower defense pályán.
    /// Jelenetenként egy példány. Akkor sérül, amikor egy bomber átjut a
    /// <see cref="BaseEntrance"/> triggerén. A <see cref="VoyagerUnit.UI.BaseHUD"/>
    /// az eseményeire iratkozik fel.
    /// </summary>
    [DisallowMultipleComponent]
    public class PowerGenerator : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Health")]
        [SerializeField] private int maxHealth = 400;

        // --- Események ---

        /// <summary>Akkor sül el, ha a bázis életereje megváltozik. (current, max)</summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>Akkor sül el, amikor a bázis életereje 0-ra fogy.</summary>
        public event Action OnDestroyed;

        // --- Belső állapot ---

        private int currentHealth;

        // --- Public állapot ---

        /// <summary>A bázis aktuális életereje.</summary>
        public int CurrentHealth => currentHealth;

        /// <summary>A bázis maximális életereje.</summary>
        public int MaxHealth => maxHealth;

        /// <summary>Igaz, amíg a bázis áll (életerő > 0).</summary>
        public bool IsAlive => currentHealth > 0;

        // -------------------------------------------------------

        private void Awake()
        {
            currentHealth = maxHealth;

            // A HUD Awake-ben még nem biztosan iratkozott fel; a BaseHUD ezért
            // OnEnable-ben magától is beolvassa a kezdőértéket. Ez a hívás azoknak
            // a feliratkozóknak szól, akik már korábban csatlakoztak.
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Sebzi a bázist. Elpusztult bázison nincs hatása. Az életerő 0-ra
        /// csökkenésekor elsül az <see cref="OnDestroyed"/> esemény.
        /// </summary>
        /// <param name="amount">A levonandó életerő mennyisége.</param>
        public void TakeDamage(int amount)
        {
            // Már elpusztult bázist nem sebzünk tovább
            if (!IsAlive) return;

            // Negatív "sebzés" ne gyógyítson
            if (amount <= 0) return;

            currentHealth = Mathf.Max(0, currentHealth - amount);

            Debug.Log($"[PowerGenerator] Base took {amount} damage. HP: {currentHealth}/{maxHealth}");

            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0)
            {
                Debug.Log("[PowerGenerator] Base destroyed!");
                OnDestroyed?.Invoke();
            }
        }
    }
}
