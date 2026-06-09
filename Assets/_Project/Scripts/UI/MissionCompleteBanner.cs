using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Drámai fullscreen banner, ami küldetés teljesítésekor animálva megjelenik, majd eltűnik.
    /// A Canvas egyik gyerekére kerüljön, magas Sort Order-rel (hogy minden felett legyen).
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionCompleteBanner : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private MissionManager missionManager;

        // Az egész banner alfa-vezérléséhez
        [SerializeField] private CanvasGroup bannerRoot;

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;

        // A csúszó panel RectTransform-ja
        [SerializeField] private RectTransform bannerPanel;

        [SerializeField] private float showDuration = 3f;

        // Ennyit csúszik le belépéskor / ki kilépéskor (Y irányban)
        [SerializeField] private float slideDistance = 200f;

        // -------------------------------------------------------

        private void OnEnable()
        {
            if (missionManager != null)
                missionManager.OnMissionCompleted += HandleMissionCompleted;
        }

        private void OnDisable()
        {
            if (missionManager != null)
                missionManager.OnMissionCompleted -= HandleMissionCompleted;
        }

        private void Start()
        {
            if (bannerRoot != null)
            {
                bannerRoot.alpha = 0f;
                bannerRoot.gameObject.SetActive(false);
            }
        }

        // -------------------------------------------------------

        // MissionManager.OnMissionCompleted eventre feliratkozott callback
        private void HandleMissionCompleted(MissionData mission)
        {
            if (mission == null || bannerRoot == null || bannerPanel == null) return;

            if (subtitleText != null)
                subtitleText.text = mission.CompletionMessage;

            bannerRoot.gameObject.SetActive(true);
            bannerRoot.alpha = 0f;
            bannerPanel.anchoredPosition = new Vector2(0f, slideDistance);

            // Esetleges korábbi tween megszakítása
            DOTween.Kill(bannerRoot);

            Sequence seq = DOTween.Sequence();

            // Bejövetel: fade in + csúszik le + title scale-up
            seq.Join(bannerRoot.DOFade(1f, 0.5f));
            seq.Join(bannerPanel.DOAnchorPosY(0f, 0.5f).SetEase(Ease.OutBack));

            if (titleText != null)
                seq.Join(titleText.transform.DOScale(1.2f, 0.5f).From(0.5f).SetEase(Ease.OutBack));

            // Várakozás
            seq.AppendInterval(showDuration);

            // Kimenetel: fade out + csúszik fel
            seq.Append(bannerRoot.DOFade(0f, 0.5f));
            seq.Join(bannerPanel.DOAnchorPosY(slideDistance, 0.5f).SetEase(Ease.InBack));

            seq.OnComplete(() => bannerRoot.gameObject.SetActive(false));
        }
    }
}
