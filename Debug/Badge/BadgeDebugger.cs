using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// <see cref="BadgeView"/> と <see cref="CountBadgeView"/> の動作確認用スクリプト。実行時に操作パネルを生成する。
    /// シーンに EventSystem が必要。
    /// </summary>
    [AddComponentMenu("UI Common Components/BadgeDebugger")]
    public sealed class BadgeDebugger : MonoBehaviour
    {
        private const int PanelSortingOrder = 2000;
        private const float ButtonWidth = 360f;
        private const float ButtonHeight = 80f;
        private const float ButtonFontSize = 30f;

        [SerializeField] private BadgeView _badgeView;
        [SerializeField] private CountBadgeView _countBadgeView;

        [Tooltip("非アクティブで配置する。Awake より前の SetCount の確認用")]
        [SerializeField] private CountBadgeView _lateCountBadgeView;

        private TMP_Text _statusText;
        private int _count;

        private void Start()
        {
            BuildPanel();
        }

        private void SetCount(int count)
        {
            _count = Mathf.Max(0, count);
            _badgeView.SetCount(_count);
            _countBadgeView.SetCount(_count);
            _lateCountBadgeView.SetCount(_count);
            ShowStatus();
        }

        private void ActivateLateBadge()
        {
            _lateCountBadgeView.gameObject.SetActive(true);
        }

        private void ShowStatus()
        {
            _statusText.text = "SetCount: " + _count;
        }

        private void BuildPanel()
        {
            var panel = new GameObject(
                "BadgeDebugPanel",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(VerticalLayoutGroup));
            panel.transform.SetParent(transform, false);

            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = PanelSortingOrder;

            var scaler = panel.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.spacing = 8f;
            layout.padding = new RectOffset(16, 16, 16, 16);

            AddButton(panel.transform, "+1", () => SetCount(_count + 1));
            AddButton(panel.transform, "-1", () => SetCount(_count - 1));
            AddButton(panel.transform, "SetCount 0", () => SetCount(0));
            AddButton(panel.transform, "SetCount 99", () => SetCount(99));
            AddButton(panel.transform, "SetCount 100", () => SetCount(100));
            AddButton(panel.transform, "BadgeView.Show", () => _badgeView.Show());
            AddButton(panel.transform, "BadgeView.Hide", () => _badgeView.Hide());
            AddButton(panel.transform, "Activate late badge", ActivateLateBadge);

            _statusText = AddText(panel.transform, string.Empty, Color.white);
            _statusText.rectTransform.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            ShowStatus();
        }

        private static void AddButton(Transform parent, string label, Action onClick)
        {
            var buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            ((RectTransform)buttonObject.transform).sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            buttonObject.GetComponent<Button>().onClick.AddListener(() => onClick());

            var text = AddText(buttonObject.transform, label, Color.black);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
        }

        private static TMP_Text AddText(Transform parent, string value, Color color)
        {
            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(parent, false);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = ButtonFontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
