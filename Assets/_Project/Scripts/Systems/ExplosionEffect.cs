using UnityEngine;

namespace VoyagerUnit.Systems
{
    /// <summary>
    /// Egyszer lejátszódó robbanás-effekt. Az animációt egy Animator játssza le
    /// (9-frame sprite animáció, Loop Time kikapcsolva), ez a script csak a méretet,
    /// az opcionális hangot és az önmegsemmisítést intézi.
    /// A méret futásidőben állítható, így UGYANAZ a prefab használható kisebb
    /// (Fighter) és nagyobb (Bomber) robbanáshoz is — lásd
    /// <see cref="EnemyHealth"/> explosionScale mezőjét.
    /// </summary>
    [DisallowMultipleComponent]
    public class ExplosionEffect : MonoBehaviour
    {
        // --- Inspector mezők ---

        [Header("Lifetime")]
        [Tooltip("Ennyi másodperc után semmisül meg az objektum. Az animáció hosszához " +
                 "igazítsd, kis tartalékkal (9 frame * 0.1s ≈ 0.9s).")]
        [SerializeField] private float lifetimeSeconds = 0.9f;

        [Header("Size")]
        [Tooltip("Méret-szorzó. A spawnoló felülírhatja a SetScale() hívással.")]
        [SerializeField] private float explosionScale = 1f;

        [Header("Audio (opcionális)")]
        [Tooltip("A robbanás hangja. Üresen hagyva nincs hang.")]
        [SerializeField] private AudioSource audioSource;

        // -------------------------------------------------------

        private void Start()
        {
            // A SetScale() már felülírhatta az Inspector-értéket a spawn után,
            // ezért itt a MOST érvényes explosionScale-t alkalmazzuk
            ApplyScale();

            if (audioSource != null)
                audioSource.Play();

            Destroy(gameObject, lifetimeSeconds);
        }

        // -------------------------------------------------------

        /// <summary>
        /// Beállítja a robbanás méretét. A spawnoló hívja közvetlenül az
        /// Instantiate után, még a Start lefutása előtt.
        /// </summary>
        /// <param name="scale">A méret-szorzó (1 = a prefab eredeti mérete).</param>
        public void SetScale(float scale)
        {
            explosionScale = scale;
            ApplyScale();
        }

        // A mentett szorzót alkalmazza a transformra
        private void ApplyScale()
        {
            transform.localScale = Vector3.one * explosionScale;
        }
    }
}
