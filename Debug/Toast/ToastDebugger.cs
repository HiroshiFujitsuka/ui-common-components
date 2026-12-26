using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// トースト機能の動作確認用スクリプト。実行時に操作パネルを生成する。
    /// シーンにシーン用と常駐用の ToastManager、EventSystem が必要。
    /// </summary>
    [AddComponentMenu("UI Common Components/ToastDebugger")]
    public sealed class ToastDebugger : MonoBehaviour
    {
        private const int PanelSortingOrder = 2000;
        private const float ButtonWidth = 360f;
        private const float ButtonHeight = 80f;
        private const float ButtonFontSize = 30f;
        private const int BurstCount = 3;

        [SerializeField] private ToastManager _sceneManager;
        [SerializeField] private ToastManager _persistentManager;
        [SerializeField] private AnimationToastView _toastPrefab;

        private int _messageNumber;

        private void Start()
        {
            BuildPanel();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void ShowScene(int count)
        {
            if (_sceneManager == null)
            {
                UnityEngine.Debug.Log("[ToastDebugger] ToastManager は破棄されています");
                return;
            }

            for (var i = 0; i < count; i++)
            {
                _messageNumber++;
                var message = "Scene toast " + _messageNumber;
                _sceneManager.Show(_toastPrefab, view => view.Initialize(message));
            }
        }

        private void ShowPersistent()
        {
            _messageNumber++;
            var message = "Persistent toast " + _messageNumber;
            _persistentManager.Show(_toastPrefab, view => view.Initialize(message));
        }

        private void ShowFailing()
        {
            // 例外のログが出た後、次のトーストが表示されることを確認する
            if (_sceneManager != null)
            {
                _sceneManager.Show(_toastPrefab, _ => throw new InvalidOperationException("ToastDebugger の確認用の例外です。"));
            }

            // 破棄されている場合のログは ShowScene が出す
            ShowScene(1);
        }

        private void DestroySceneManager()
        {
            if (_sceneManager != null)
            {
                Destroy(_sceneManager.gameObject);
            }
        }

        private void BuildPanel()
        {
            var panel = new GameObject(
                "ToastDebugPanel",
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

            AddButton(panel.transform, "Scene toast", () => ShowScene(1));
            AddButton(panel.transform, "Scene toast x" + BurstCount, () => ShowScene(BurstCount));
            AddButton(panel.transform, "Persistent toast", ShowPersistent);
            AddButton(panel.transform, "Failing setup", ShowFailing);
            AddButton(panel.transform, "Toggle timeScale 0", () => Time.timeScale = Time.timeScale > 0f ? 0f : 1f);
            AddButton(panel.transform, "Destroy ToastManager", DestroySceneManager);
        }

        private static void AddButton(Transform parent, string label, Action onClick)
        {
            var buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            ((RectTransform)buttonObject.transform).sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            buttonObject.GetComponent<Button>().onClick.AddListener(() => onClick());

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(buttonObject.transform, false);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = ButtonFontSize;
            text.color = Color.black;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
        }
    }
}
