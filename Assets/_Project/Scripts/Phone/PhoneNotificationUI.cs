using UnityEngine;
using UnityEngine.UI;
using DoNumberi.Core;

namespace DoNumberi.Phone
{
    /// <summary>
    /// Compact bottom-right toast banner for incoming ChatKaro / Dilli News alerts
    /// without forcing the full phone open (exact GTA 5 notification feel).
    /// </summary>
    public class PhoneNotificationUI : MonoBehaviour
    {
        public static PhoneNotificationUI Instance { get; private set; }

        [SerializeField] private RectTransform toastPanel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private float displayDuration = 3.8f;

        private Vector2 _shownPos = new Vector2(-34f, 28f);
        private Vector2 _hiddenPos = new Vector2(-34f, -120f);
        private float _timer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (toastPanel != null)
            {
                toastPanel.anchoredPosition = _hiddenPos;
                toastPanel.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            GameEvents.OnCalendarEventStarted += OnCalendarEvent;
        }

        private void OnDisable()
        {
            GameEvents.OnCalendarEventStarted -= OnCalendarEvent;
        }

        private void OnCalendarEvent(int day, string eventId)
        {
            Show("Dilli News", $"Day {day}: {eventId}");
        }

        public void SetReferences(RectTransform panel, Text title, Text body)
        {
            toastPanel = panel;
            titleText = title;
            bodyText = body;
        }

        public void Show(string title, string message)
        {
            if (toastPanel == null) return;
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = message;

            toastPanel.gameObject.SetActive(true);
            _timer = displayDuration;
        }

        private void Update()
        {
            if (toastPanel == null || !toastPanel.gameObject.activeSelf) return;

            bool show = _timer > 0f;
            if (show) _timer -= Time.unscaledDeltaTime;

            Vector2 target = show ? _shownPos : _hiddenPos;
            toastPanel.anchoredPosition = Vector2.Lerp(toastPanel.anchoredPosition, target, Time.unscaledDeltaTime * 10f);

            if (!show && Vector2.Distance(toastPanel.anchoredPosition, _hiddenPos) < 2f)
            {
                toastPanel.gameObject.SetActive(false);
            }
        }
    }
}
