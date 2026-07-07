using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using VoyagerUnit.Player;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// HP bar UI. Feliratkozik a <see cref="PlayerHealth"/> életerő-eseményére,
    /// és DOTween-nel animálja a fill amount-ot, valamint sebzéskor egy rövid
    /// szín-villanást (pulse) játszik le.
    /// </summary>
    [DisallowMultipleComponent]
    public class HealthHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerHealth playerHealth;     // a megfigyelt HP komponens
        [SerializeField] private Image healthFillImage;         // Filled típusú Image (Horizontal fill)
        [SerializeField] private TMP_Text healthText;           // "100/100" — opcionális

        [Header("Feedback")]
        [SerializeField] private Color damagePulseColor = Color.red; // villanás színe sebzéskor

        private Color originalFillColor; // a fill eredeti színe (pulse után visszaáll)
        private Tween pulseTween;        // épp futó pulse animáció

        private void Awake()
        {
            // Eredeti szín eltárolása, hogy a pulse után vissza tudjunk állni
            if (healthFillImage != null)
                originalFillColor = healthFillImage.color;
        }

        private void OnEnable()
        {
            if (playerHealth != null)
                playerHealth.OnHealthChanged += HandleHealthChanged;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
                playerHealth.OnHealthChanged -= HandleHealthChanged;
        }

        private void Start()
        {
            // Kezdeti állapot megjelenítése
            if (playerHealth != null && healthFillImage != null && healthText != null)
                HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        /// <summary>
        /// Frissíti a HP bart az új értékre, animálva, és lejátszik egy szín-villanást.
        /// </summary>
        /// <param name="current">Aktuális életerő.</param>
        /// <param name="max">Maximális életerő.</param>
        private void HandleHealthChanged(int current, int max)
        {
            float ratio = max > 0 ? (float)current / max : 0f;

            // Fill animálása az új arányra
            if (healthFillImage != null)
            {
                healthFillImage.DOFillAmount(ratio, 0.3f);

                // Sebzés-villanás: gyorsan a pulse színre, majd vissza az eredetire
                pulseTween?.Kill();
                healthFillImage.color = originalFillColor;
                pulseTween = healthFillImage
                    .DOColor(damagePulseColor, 0.1f)
                    .SetLoops(2, LoopType.Yoyo)
                    .OnComplete(() => healthFillImage.color = originalFillColor);
            }

            // Szöveges kijelzés frissítése
            if (healthText != null)
                healthText.text = $"{current}/{max}";
        }
    }
}
