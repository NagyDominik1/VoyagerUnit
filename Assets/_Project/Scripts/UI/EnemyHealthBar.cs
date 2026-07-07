using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Mini HP sáv az ellenség FELETT (World Space Canvas child).
    /// A fillImage-et a HP arányához igazítja (DOTween-nel simán), halálkor
    /// pedig kifadeli a CanvasGroup-ot.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHealthBar : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyHealth enemyHealth;   // a figyelt HP komponens
        [SerializeField] private Image fillImage;           // Filled / Horizontal típusú Image

        [Header("Fade")]
        [SerializeField] private float fadeDuration = 0.3f; // halálkori elhalványulás ideje (mp)
        [SerializeField] private CanvasGroup canvasGroup;   // a health bar CanvasGroup-ja (opcionális, a fade-hez)

        private void OnEnable()
        {
            if (enemyHealth != null)
            {
                enemyHealth.OnHealthChanged += HandleHealthChanged;
                enemyHealth.OnEnemyDied += HandleEnemyDied;
            }
        }

        private void OnDisable()
        {
            if (enemyHealth != null)
            {
                enemyHealth.OnHealthChanged -= HandleHealthChanged;
                enemyHealth.OnEnemyDied -= HandleEnemyDied;
            }

            // A folyamatban lévő tween-eket leállítjuk, hogy ne érjenek hozzá
            // egy már megsemmisült objektumhoz (null reference védelem)
            if (canvasGroup != null) canvasGroup.DOKill();
            if (fillImage != null) fillImage.DOKill();
        }

        private void Start()
        {
            // Alapból teljes HP-val indulunk → látható és tele a sáv
            if (canvasGroup != null)
                canvasGroup.alpha = 1f;

            if (fillImage != null)
                fillImage.fillAmount = 1f;
        }

        // HP változáskor: a sáv kitöltését az arányra animáljuk
        private void HandleHealthChanged(int current, int max)
        {
            // Nulla max esetén nincs értelmes arány (osztás védelme)
            float ratio = max > 0 ? (float)current / max : 0f;

            // SetLink: ha a fillImage GameObject megsemmisül, a tween is meghal
            if (fillImage != null)
                fillImage.DOFillAmount(ratio, 0.3f).SetLink(fillImage.gameObject);

            // Ha sérült (de még él), biztosan legyen látható a sáv
            if (canvasGroup != null && ratio < 1f && ratio > 0f)
                canvasGroup.alpha = 1f;
        }

        // Halálkor: a sáv kifadel.
        // SetLink: a tween automatikusan megszűnik, ha a CanvasGroup GameObject-je
        // megsemmisül (az EnemyHealth Destroy(gameObject, 0.1f) miatt) → nincs null ref.
        private void HandleEnemyDied()
        {
            if (canvasGroup == null) return;
            canvasGroup.DOFade(0f, fadeDuration).SetLink(canvasGroup.gameObject);
        }
    }
}
