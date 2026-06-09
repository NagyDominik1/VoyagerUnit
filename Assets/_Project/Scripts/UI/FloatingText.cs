using DG.Tweening;
using TMPro;
using UnityEngine;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Világ-térben megjelenő "+1" felirat, ami felfelé úszik és fade-elve eltűnik.
    /// World Space TextMeshPro komponenst igényel (nem UI változat).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class FloatingText : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private float floatDistance = 1.5f;
        [SerializeField] private float duration = 1.2f;

        // --- Belső referencia ---

        private TMP_Text label;

        // -------------------------------------------------------

        private void Awake()
        {
            label = GetComponent<TMP_Text>();
        }

        // -------------------------------------------------------

        /// <summary>
        /// Megjelenteti és animálja a szöveget, majd megsemmisíti a GameObject-et.
        /// </summary>
        /// <param name="text">Megjelenítendő szöveg (pl. "+1 Kristály").</param>
        /// <param name="color">A szöveg színe (az erőforrás ResourceColor-ja).</param>
        public void Show(string text, Color color)
        {
            if (label == null) return;

            label.text = text;
            label.color = color;

            // Cél: teljesen átlátszó szín (alpha 0)
            Color fadeTarget = new Color(color.r, color.g, color.b, 0f);

            Sequence seq = DOTween.Sequence();

            // Párhuzamosan: felfelé úszik + alpha 1 → 0
            seq.Join(transform.DOMoveY(transform.position.y + floatDistance, duration)
                              .SetEase(Ease.OutCubic));
            seq.Join(DOTween.To(() => label.color, c => label.color = c, fadeTarget, duration));

            seq.OnComplete(() => Destroy(gameObject));
        }
    }
}
