using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using VoyagerUnit.Player;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Kis pajzs (shield) sáv a HP bar mellett/felett. Feliratkozik a
    /// <see cref="PlayerShield"/> eseményeire, DOTween-nel animálja a fill
    /// amount-ot, és elrejti a panelt, amikor nincs aktív pajzs.
    /// </summary>
    [DisallowMultipleComponent]
    public class ShieldHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerShield playerShield;   // a megfigyelt pajzs komponens
        [SerializeField] private Image shieldFillImage;       // Filled típusú Image
        [SerializeField] private TMP_Text shieldText;         // "50/50" — opcionális

        // Ha nincs aktív pajzs, ezt a gyökér objektumot elrejtjük. Opcionális.
        [SerializeField] private GameObject panelRoot;

        [Header("Feedback")]
        [SerializeField] private Color breakFlashColor = Color.white; // villanás színe töréskor

        private Color originalFillColor; // a fill eredeti színe (villanás után visszaáll)
        private Tween flashTween;        // épp futó villanás animáció

        private void Awake()
        {
            // Eredeti szín eltárolása a törés-villanáshoz
            if (shieldFillImage != null)
                originalFillColor = shieldFillImage.color;
        }

        private void OnEnable()
        {
            if (playerShield != null)
            {
                playerShield.OnShieldChanged += HandleShieldChanged;
                playerShield.OnShieldBroken += HandleShieldBroken;
            }
        }

        private void OnDisable()
        {
            if (playerShield != null)
            {
                playerShield.OnShieldChanged -= HandleShieldChanged;
                playerShield.OnShieldBroken -= HandleShieldBroken;
            }
        }

        private void Start()
        {
            // Kezdeti állapot megjelenítése
            if (playerShield != null)
                HandleShieldChanged(playerShield.CurrentShield, playerShield.MaxShield);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Frissíti a pajzs sávot az új értékre, animálva. A panelt csak akkor
        /// mutatja, ha van aktív pajzs.
        /// </summary>
        /// <param name="current">Aktuális pajzs-életerő.</param>
        /// <param name="max">Maximális pajzs-életerő.</param>
        private void HandleShieldChanged(int current, int max)
        {
            float ratio = max > 0 ? (float)current / max : 0f;

            if (shieldFillImage != null)
                shieldFillImage.DOFillAmount(ratio, 0.3f);

            if (shieldText != null)
                shieldText.text = $"{current}/{max}";

            // A pajzs sáv csak akkor látszik, ha van benne életerő
            if (panelRoot != null)
                panelRoot.SetActive(current > 0);
        }

        /// <summary>
        /// A pajzs megtörésekor lejátszott vizuális visszajelzés: egy rövid
        /// szín-villanás, majd a panel elrejtése.
        /// </summary>
        private void HandleShieldBroken()
        {
            // Törés-villanás: gyorsan a flash színre, majd vissza az eredetire
            if (shieldFillImage != null)
            {
                flashTween?.Kill();
                shieldFillImage.color = originalFillColor;
                flashTween = shieldFillImage
                    .DOColor(breakFlashColor, 0.1f)
                    .SetLoops(2, LoopType.Yoyo)
                    .OnComplete(() => shieldFillImage.color = originalFillColor);
            }

            if (panelRoot != null)
                panelRoot.SetActive(false);
        }
    }
}
