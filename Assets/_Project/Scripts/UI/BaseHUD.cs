using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// A védendő bázis (<see cref="PowerGenerator"/>) életerejét mutató HUD elem,
    /// jellemzően a képernyő tetején. A kitöltést DOTween-nel animálja, és a bázis
    /// elpusztulásakor piros villanással jelez. A panelt ilyenkor sem rejtjük el —
    /// a "0/400" kiírás mutatja, hogy a bázis elveszett.
    /// </summary>
    [DisallowMultipleComponent]
    public class BaseHUD : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("References")]
        [SerializeField] private PowerGenerator powerGenerator;

        [Tooltip("Filled / Horizontal típusú Image a HP sávhoz.")]
        [SerializeField] private Image fillImage;

        [Tooltip("Opcionális szöveg '400/400' formában.")]
        [SerializeField] private TMP_Text hpText;

        [Tooltip("Opcionális panel gyökér — csak akkor rejtjük el, ha nincs bekötve PowerGenerator.")]
        [SerializeField] private GameObject panelRoot;

        [Header("Animation")]
        [SerializeField] private float fadeDuration = 0.3f;

        [Tooltip("A bázis elpusztulásakor felvillanó szín.")]
        [SerializeField] private Color destroyedFlashColor = Color.red;

        // --- Belső állapot ---

        private Color originalFillColor;
        private bool hasCachedColor;

        // -------------------------------------------------------

        private void Awake()
        {
            // Az eredeti színt elmentjük, hogy a villanás után vissza tudjuk állítani
            if (fillImage != null)
            {
                originalFillColor = fillImage.color;
                hasCachedColor = true;
            }
        }

        private void OnEnable()
        {
            if (powerGenerator == null)
            {
                // Bázis nélküli jelenetben (pl. Planet_01) a panel egyszerűen rejtve marad
                if (panelRoot != null)
                    panelRoot.SetActive(false);

                return;
            }

            powerGenerator.OnHealthChanged += HandleHealthChanged;
            powerGenerator.OnDestroyed += HandleDestroyed;

            if (panelRoot != null)
                panelRoot.SetActive(true);

            // Kezdőérték azonnali kiírása (a PowerGenerator Awake-beli eseményét
            // lemaradhattuk volna, ezért olvassuk ki közvetlenül)
            HandleHealthChanged(powerGenerator.CurrentHealth, powerGenerator.MaxHealth);
        }

        private void OnDisable()
        {
            if (powerGenerator != null)
            {
                powerGenerator.OnHealthChanged -= HandleHealthChanged;
                powerGenerator.OnDestroyed -= HandleDestroyed;
            }

            // A futó tween-eket leállítjuk, hogy ne nyúljanak megsemmisült objektumhoz
            if (fillImage != null)
                fillImage.DOKill();
        }

        // -------------------------------------------------------

        // A PowerGenerator.OnHealthChanged eseményre feliratkozott callback
        private void HandleHealthChanged(int current, int max)
        {
            if (fillImage != null)
            {
                // Nulla max esetén nincs értelmes arány (osztás védelme)
                float ratio = max > 0 ? (float)current / max : 0f;

                // SetLink: ha a HUD megsemmisül, a tween is automatikusan meghal
                fillImage.DOFillAmount(ratio, fadeDuration).SetLink(fillImage.gameObject);
            }

            if (hpText != null)
                hpText.text = $"{current}/{max}";
        }

        // A PowerGenerator.OnDestroyed eseményre feliratkozott callback:
        // a sáv pirosat villan, de a panel látható marad a "0/max" kiírással
        private void HandleDestroyed()
        {
            if (fillImage == null || !hasCachedColor) return;

            fillImage.DOKill();
            fillImage.color = originalFillColor;

            // Oda-vissza villanás: piros, majd vissza az eredeti színre
            fillImage.DOColor(destroyedFlashColor, 0.15f)
                     .SetLoops(6, LoopType.Yoyo)
                     .SetLink(fillImage.gameObject)
                     .OnComplete(() => fillImage.color = originalFillColor);
        }
    }
}
