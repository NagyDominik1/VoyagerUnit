using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoyagerUnit.Systems;

namespace VoyagerUnit.UI
{
    /// <summary>
    /// Átmeneti toast notification — új küldetés kiosztásakor vagy egyéb eseménynél jelenik meg.
    /// Tipikusan a képernyő sarkába/tetejébe pozicionált Canvas elem.
    /// </summary>
    [DisallowMultipleComponent]
    public class NotificationPopup : MonoBehaviour
    {
        // --- Inspector mezők ---

        [SerializeField] private MissionManager missionManager;

        [SerializeField] private CanvasGroup notificationRoot;
        [SerializeField] private TMP_Text notificationText;

        [SerializeField] private float displayDuration = 2.5f;

        // -------------------------------------------------------

        private void OnEnable()
        {
            if (missionManager != null)
                missionManager.OnMissionAssigned += HandleMissionAssigned;
        }

        private void OnDisable()
        {
            if (missionManager != null)
                missionManager.OnMissionAssigned -= HandleMissionAssigned;
        }

        private void Start()
        {
            if (notificationRoot != null)
            {
                notificationRoot.alpha = 0f;
                notificationRoot.gameObject.SetActive(false);
            }
        }

        // -------------------------------------------------------

        // MissionManager.OnMissionAssigned eventre feliratkozott callback
        private void HandleMissionAssigned(MissionData mission)
        {
            if (mission == null) return;

            if (notificationText != null)
                notificationText.text = $"Új küldetés: {mission.Title}";

            ShowNotification();
        }

        /// <summary>
        /// Megjelenít egy notification toast-ot a jelenlegi szöveggel.
        /// Ha már látható, újraindítja az animációt.
        /// </summary>
        public void ShowNotification()
        {
            if (notificationRoot == null) return;

            // Megszakítja az esetleges folyamatban lévő fade tween-t
            DOTween.Kill(notificationRoot);

            notificationRoot.gameObject.SetActive(true);
            notificationRoot.alpha = 0f;

            Sequence seq = DOTween.Sequence();
            seq.Append(notificationRoot.DOFade(1f, 0.3f));
            seq.AppendInterval(displayDuration);
            seq.Append(notificationRoot.DOFade(0f, 0.5f));
            seq.OnComplete(() => notificationRoot.gameObject.SetActive(false));
        }
    }
}
