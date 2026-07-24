using System;
using UnityEngine;

namespace VoyagerUnit.Player
{
    /// <summary>
    /// Perzisztens pajzs (shield) rendszer a drónhoz. Amíg a pajzs aktív, a
    /// beérkező sebzést előbb a pajzs nyeli el, és csak a maradék jut át a HP-re.
    /// A pajzs NEM regenerálódik automatikusan, és scene-váltáskor MEGMARAD
    /// (statikus mezőben tároljuk az állapotot). Akkor tűnik el, ha 0 HP-re fogy.
    /// A drón GameObject-re kerül, a <see cref="PlayerHealth"/> mellé.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerShield : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Shield")]
        [SerializeField] private int maxShieldHealth = 50; // maximális pajzs-életerő

        // A pajzs vizuális child sprite renderer-e (körkörös energiamező).
        // Nullable: ha nincs beállítva, a vizuális frissítés kimarad.
        [SerializeField] private SpriteRenderer shieldSpriteRenderer;

        // --- Események ---

        /// <summary>Akkor sül el, ha a pajzs értéke megváltozik. (current, max)</summary>
        public event Action<int, int> OnShieldChanged;

        /// <summary>Akkor sül el, amikor a pajzs 0-ra fogy (megtörik).</summary>
        public event Action OnShieldBroken;

        // --- Public property-k ---

        /// <summary>Aktuális pajzs-életerő.</summary>
        public int CurrentShield => currentShieldHealth;

        /// <summary>Maximális pajzs-életerő.</summary>
        public int MaxShield => maxShieldHealth;

        /// <summary>Igaz, amíg a pajzs aktív (van benne életerő).</summary>
        public bool IsActive => currentShieldHealth > 0;

        // --- STATIKUS PERZISZTENS ÁLLAPOT (túléli a scene-váltást) ---

        // A pajzs életereje két jelenet között. hasEverBeenActivated == false
        // esetén még soha nem kapott pajzsot a játékos.
        private static int persistentShieldHealth = 0;
        private static bool hasEverBeenActivated = false;

        // --- Belső állapot (jelenetenként) ---

        private int currentShieldHealth;

        // -------------------------------------------------------

        private void Awake()
        {
            // Ha a játékos korábban (másik jelenetben) már aktiválta a pajzsot,
            // visszatöltjük a perzisztens állapotot; egyébként pajzs nélkül indul.
            if (hasEverBeenActivated)
                currentShieldHealth = persistentShieldHealth;
            else
                currentShieldHealth = 0;

            UpdateShieldVisual();

            // Értesítjük a HUD-ot, hogy az új jelenetben is a helyes értéket mutassa
            OnShieldChanged?.Invoke(currentShieldHealth, maxShieldHealth);
        }

        // -------------------------------------------------------

        /// <summary>Aktiválja a pajzsot teljes (max) életerőre.</summary>
        public void ActivateShield()
        {
            currentShieldHealth = maxShieldHealth;
            persistentShieldHealth = currentShieldHealth;
            hasEverBeenActivated = true;

            UpdateShieldVisual();
            OnShieldChanged?.Invoke(currentShieldHealth, maxShieldHealth);
        }

        /// <summary>
        /// Sebzi a pajzsot. A pajzs annyit nyel el, amennyi belefér; a maradékot
        /// visszaadja, hogy azt már a HP viselje. Ha a pajzs 0-ra fogy, elsül az
        /// <see cref="OnShieldBroken"/> esemény.
        /// </summary>
        /// <param name="incomingDamage">A beérkező sebzés mennyisége.</param>
        /// <returns>A HP-re átjutó (el nem nyelt) sebzés (0, ha a pajzs mindent elfogott).</returns>
        public int AbsorbDamage(int incomingDamage)
        {
            // Ha nincs aktív pajzs, a teljes sebzés átmegy a HP-re
            if (currentShieldHealth <= 0) return incomingDamage;

            // Csak annyit nyelünk el, amennyi a pajzsban van
            int absorbed = Mathf.Min(currentShieldHealth, incomingDamage);
            currentShieldHealth -= absorbed;
            persistentShieldHealth = currentShieldHealth;

            OnShieldChanged?.Invoke(currentShieldHealth, maxShieldHealth);
            UpdateShieldVisual();

            // A pajzs éppen most tört meg
            if (currentShieldHealth <= 0)
                OnShieldBroken?.Invoke();

            // A maradék sebzés a HP-re megy
            return incomingDamage - absorbed;
        }

        /// <summary>
        /// Reseteli a perzisztens pajzs-állapotot. Pl. a Main Menu-ből indított új
        /// játék előtt hívandó, hogy a következő futás megint pajzs nélkül induljon.
        /// </summary>
        public static void ResetPersistentState()
        {
            persistentShieldHealth = 0;
            hasEverBeenActivated = false;
        }

        // -------------------------------------------------------

        // A pajzs sprite láthatóságát és átlátszóságát frissíti az aktuális HP alapján
        private void UpdateShieldVisual()
        {
            if (shieldSpriteRenderer == null) return;

            // Csak akkor látszik, ha van benne életerő
            shieldSpriteRenderer.enabled = currentShieldHealth > 0;

            // Opcionális: minél kevesebb a pajzs HP, annál halványabb a mező
            Color c = shieldSpriteRenderer.color;
            c.a = maxShieldHealth > 0
                ? Mathf.Lerp(0.3f, 1f, (float)currentShieldHealth / maxShieldHealth)
                : 0f;
            shieldSpriteRenderer.color = c;
        }
    }
}
