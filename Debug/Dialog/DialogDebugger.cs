using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// ダイアログ機能の動作確認用スクリプト。実行時に操作パネルを生成する。
    /// パネルはダイアログより前面に置くため、表示中も操作できる。シーンに DialogStack と EventSystem が必要。
    /// </summary>
    [AddComponentMenu("UI Common Components/DialogDebugger")]
    public sealed class DialogDebugger : MonoBehaviour
    {
        private const int PanelSortingOrder = 2000;
        private const float ButtonWidth = 360f;
        private const float ButtonHeight = 80f;
        private const float ButtonFontSize = 30f;
        private const float GlobalDelaySeconds = 2f;

        [SerializeField] private MessageDialogView _messagePrefab;
        [SerializeField] private DialogDemoView _demoPrefab;
        [SerializeField] private ConfirmDialogView _confirmPrefab;

        private DialogStack _stack;
        private DialogBuilder<MessageDialogView> _messageBuilder;
        private DialogBuilder<DialogDemoView> _demoBuilder;
        private DialogBuilder<ConfirmDialogView> _confirmBuilder;
        private TMP_Text _statusText;
        private int _shownCount = -1;
        private int _messageNumber;
        private int _confirmNumber;

        private void Start()
        {
            var animation = new ScaleDialogAnimation();
            _stack = DialogStack.Instance;
            _messageBuilder = new DialogBuilder<MessageDialogView>(_messagePrefab, animation);
            _demoBuilder = new DialogBuilder<DialogDemoView>(_demoPrefab, animation);
            _confirmBuilder = new DialogBuilder<ConfirmDialogView>(_confirmPrefab, animation);
            BuildPanel();
        }

        private void Update()
        {
            if (_stack != null && _shownCount != _stack.Count)
            {
                _shownCount = _stack.Count;
                _statusText.SetText("Stack: {0}", _shownCount);
            }
        }

        private void OnDestroy()
        {
            _messageBuilder?.Dispose();
            _demoBuilder?.Dispose();
            _confirmBuilder?.Dispose();
        }

        private void ShowMessage(DialogScope scope)
        {
            _messageNumber++;
            var message = scope + " message " + _messageNumber;
            _messageBuilder.Build(scope, view => view.SetMessage(message));
        }

        private IEnumerator ShowGlobalLater()
        {
            yield return new WaitForSecondsRealtime(GlobalDelaySeconds);
            ShowMessage(DialogScope.Global);
        }

        private IEnumerator ShowAndWait()
        {
            var handle = _messageBuilder.Build(DialogScope.Scene, view => view.SetMessage("Waiting for close"));
            yield return handle;
            Log("Closed");
        }

        private void ShowItemList()
        {
            _demoBuilder.Build(DialogScope.Scene, list =>
            {
                list.SetContent("Item list", "Select item");
                list.ActionClicked += ShowItemCount;
            });
        }

        private void ShowItemCount()
        {
            // 個数選択と確認をまとめて閉じる
            var flow = new DisposableContainer();
            flow.Add(_demoBuilder.Build(DialogScope.Scene, count =>
            {
                count.SetContent("How many?", "Use");
                count.ActionClicked += () => flow.Add(ShowConfirm(flow));
            }));
        }

        private IDialogHandle ShowConfirm(DisposableContainer flow)
        {
            return _demoBuilder.Build(DialogScope.Scene, confirm =>
            {
                confirm.SetContent("Use the item?", "OK");
                confirm.ActionClicked += flow.Dispose;
            });
        }

        private void ShowConfirmDialog(Action onOk = null)
        {
            _confirmNumber++;
            var message = "Confirm " + _confirmNumber;
            var handle = _confirmBuilder.Build(DialogScope.Scene, view =>
            {
                view.SetContent(message, "OK " + _confirmNumber, "Cancel " + _confirmNumber);
                view.OkClicked += () => Log(message + ": OkClicked");
                view.CancelClicked += () => Log(message + ": CancelClicked");
                view.OkClicked += onOk;
            });
            handle.Closed += () => Log(message + ": Closed");
        }

        private void ShowEmptyConfirmDialog()
        {
            // 何も設定せずに開き、前回の文言やイベントが残っていないことを確認する
            var handle = _confirmBuilder.Build(DialogScope.Scene);
            handle.Closed += () => Log("Empty confirm: Closed");
        }

        private static void Log(string message)
        {
            UnityEngine.Debug.Log("[DialogDebugger] " + message);
        }

        private void BuildPanel()
        {
            var panel = new GameObject(
                "DialogDebugPanel",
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

            AddButton(panel.transform, "Scene message", () => ShowMessage(DialogScope.Scene));
            AddButton(panel.transform, "Global message", () => ShowMessage(DialogScope.Global));
            AddButton(panel.transform, "Global in 2s", () => StartCoroutine(ShowGlobalLater()));
            AddButton(panel.transform, "Item flow", ShowItemList);
            AddButton(panel.transform, "Confirm", () => ShowConfirmDialog());
            AddButton(panel.transform, "Confirm (OK: next)", () => ShowConfirmDialog(() => ShowConfirmDialog()));
            AddButton(panel.transform, "Confirm (no setup)", ShowEmptyConfirmDialog);
            AddButton(panel.transform, "Yield until closed", () => StartCoroutine(ShowAndWait()));
            AddButton(panel.transform, "CloseAll(Scene)", () => _stack.CloseAll(DialogScope.Scene));
            AddButton(panel.transform, "CloseAll", _stack.CloseAll);

            _statusText = CreateText(panel.transform, string.Empty);
            _statusText.rectTransform.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
        }

        private static void AddButton(Transform parent, string label, Action onClick)
        {
            var gameObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            gameObject.transform.SetParent(parent, false);
            ((RectTransform)gameObject.transform).sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            gameObject.GetComponent<Button>().onClick.AddListener(() => onClick());

            var text = CreateText(gameObject.transform, label);
            text.color = Color.black;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
        }

        private static TMP_Text CreateText(Transform parent, string content)
        {
            var gameObject = new GameObject("Text", typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);

            var text = gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = ButtonFontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
