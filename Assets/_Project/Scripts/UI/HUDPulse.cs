using DG.Tweening;
using UnityEngine;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Scale-alapú "pulse" animáció UI elemekre — vizuális feedback értékváltozáskor.
    /// Bármely UI GameObject-re rátehető, aminek a scale-jét akarod animálni.
    /// </summary>
    [DisallowMultipleComponent]
    public class HUDPulse : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private float pulseScale = 1.3f;
        [SerializeField] private float pulseDuration = 0.3f;

        // --- Belső állapot ---

        private Vector3 originalScale;

        // -------------------------------------------------------

        private void Start()
        {
            originalScale = transform.localScale;
        }

        // -------------------------------------------------------

        /// <summary>
        /// Elindítja a pulse animációt. Ha már fut egy tween, előtte leállítja.
        /// </summary>
        public void Pulse()
        {
            // Megszakítja a folyamatban lévő tweeneket ezen a transformon
            DOTween.Kill(transform);

            float halfDuration = pulseDuration * 0.5f;

            Sequence seq = DOTween.Sequence();
            seq.Append(transform.DOScale(originalScale * pulseScale, halfDuration)
                                .SetEase(Ease.OutBack));
            seq.Append(transform.DOScale(originalScale, halfDuration)
                                .SetEase(Ease.InOutQuad));
        }
    }
}
