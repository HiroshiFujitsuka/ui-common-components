using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// RecycleScrollView の動作確認用スクリプト。実行時に UGUI の操作パネルを自動生成し、
    /// データ増減・ジャンプ・再描画・複数選択を試せる。セルのクリックでも選択を切り替えられる。シーンに EventSystem が必要。
    /// </summary>
    public sealed class RecycleScrollViewDebugger : MonoBehaviour
    {
        private const float PanelWidth = 560f;
        private const float RowHeight = 90f;
        private const int FontSize = 40;

        [SerializeField] private RecycleScrollView _view;
        [SerializeField, Min(0)] private int _initialCount = 100;

        private readonly List<string> _dataList = new List<string>();
        private RecycleScrollDemoController _controller;
        private TMP_Text _statusText;
        private TMP_Text _indexText;
        private int _jumpIndex;
        private int _lastSnapped = -1;
        private int _shownCount = -1;
        private int _shownFirst = int.MinValue;
        private int _shownSnapped = int.MinValue;
        private int _shownSelected = -1;

        private void Start()
        {
            for (var i = 0; i < _initialCount; i++)
            {
                _dataList.Add("Item" + i);
            }

            _controller = new RecycleScrollDemoController(_view);
            _controller.OnSnapped += OnSnapped;

            // SetDataList が例外になっても操作パネルが残るように、先に生成する
            BuildMenu();
            _controller.SetDataList(_dataList);
            UpdateStatus();
        }

        private void Update()
        {
            if (_controller != null)
            {
                UpdateStatus();
            }
        }

        private void OnDestroy()
        {
            if (_controller != null)
            {
                _controller.OnSnapped -= OnSnapped;
            }
        }

        private void OnSnapped(int index)
        {
            _lastSnapped = index;
            UnityEngine.Debug.Log("[RecycleScrollViewDebugger] Snapped: " + index);
        }

        private void UpdateStatus()
        {
            var first = _controller.FirstVisibleIndex;
            var selected = _controller.SelectedCount;
            if (_shownCount == _dataList.Count && _shownFirst == first && _shownSnapped == _lastSnapped && _shownSelected == selected)
            {
                return;
            }

            _shownCount = _dataList.Count;
            _shownFirst = first;
            _shownSnapped = _lastSnapped;
            _shownSelected = selected;
            // GC Alloc を避けるため、書式引数を渡して TMP 内部のバッファで組み立てる
            _statusText.SetText("Count: {0}\nFirstVisible: {1}\nLastSnapped: {2}\nSelected: {3}", _shownCount, first, _lastSnapped, selected);
        }

        private void AddItems(int count)
        {
            var start = _dataList.Count;
            for (var i = 0; i < count; i++)
            {
                _dataList.Add("Item" + (start + i));
            }

            _controller.Refresh();
        }

        private void RemoveItems(int count)
        {
            var removeCount = Mathf.Min(count, _dataList.Count);
            _dataList.RemoveRange(_dataList.Count - removeCount, removeCount);
            _controller.TrimSelection(_dataList.Count);
            _controller.Refresh();
        }

        private void LogUpdatedCells(int count)
        {
            UnityEngine.Debug.Log("[RecycleScrollViewDebugger] Index " + _jumpIndex + " の更新セル数: " + count);
        }

        private void AddJumpIndex(int delta)
        {
            _jumpIndex = Mathf.Max(0, _jumpIndex + delta);
            _indexText.text = "Index: " + _jumpIndex;
        }

        // ------------------------------------------------------------------
        // UGUI メニュー生成
        // ------------------------------------------------------------------

        private void BuildMenu()
        {
            var canvasObject = new GameObject("DebugMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            panel.transform.SetParent(canvasObject.transform, false);
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(20f, -20f);
            panelRect.sizeDelta = new Vector2(PanelWidth, 0f);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _statusText = CreateText(panel.transform, string.Empty, RowHeight * 2.2f);

            Transform dataRow = CreateRow(panel.transform);
            CreateButton(dataRow, "+10", () => AddItems(10));
            CreateButton(dataRow, "-10", () => RemoveItems(10));
            CreateButton(dataRow, "Refresh", () => _controller.Refresh());

            _indexText = CreateText(panel.transform, "Index: 0", RowHeight);
            Transform stepRow = CreateRow(panel.transform);
            CreateButton(stepRow, "-10", () => AddJumpIndex(-10));
            CreateButton(stepRow, "-1", () => AddJumpIndex(-1));
            CreateButton(stepRow, "+1", () => AddJumpIndex(1));
            CreateButton(stepRow, "+10", () => AddJumpIndex(10));

            Transform jumpRow = CreateRow(panel.transform);
            CreateButton(jumpRow, "Jump", () => _controller.ScrollToIndex(_jumpIndex, false));
            CreateButton(jumpRow, "Animate", () => _controller.ScrollToIndex(_jumpIndex, true));

            Transform selectRow = CreateRow(panel.transform);
            CreateButton(selectRow, "SelIndex", () => LogUpdatedCells(_controller.ToggleSelection(_jumpIndex)));
            CreateButton(selectRow, "SelData", () => LogUpdatedCells(_controller.ToggleSelectionByData(_jumpIndex)));
            CreateButton(selectRow, "Clear", () => _controller.ClearSelection());
        }

        private static TMP_Text CreateText(Transform parent, string text, float height)
        {
            var textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            textObject.transform.SetParent(parent, false);
            var tmp = textObject.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = FontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            textObject.GetComponent<LayoutElement>().minHeight = height;
            return tmp;
        }

        private static Transform CreateRow(Transform parent)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            var group = row.GetComponent<HorizontalLayoutGroup>();
            group.spacing = 12f;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = true;
            row.GetComponent<LayoutElement>().minHeight = RowHeight;
            return row.transform;
        }

        private static void CreateButton(Transform parent, string label, UnityAction onClick)
        {
            var buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.25f, 0.45f, 0.85f, 1f);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var tmp = labelObject.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = FontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }
    }
}
