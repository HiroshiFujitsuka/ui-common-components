using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UICommonComponents
{
    /// <summary>
    /// 必要最低限のセル数を再利用して大量データを表示する、セル再利用型スクロールコンポーネント。
    /// 同じ GameObject の <see cref="ScrollRect"/> と組み合わせて使用する。
    /// 操作は <see cref="RecycleScrollController{TData, TCell}"/> 経由で行う。
    /// </summary>
    /// <remarks>
    /// ScrollRect の Content にはレイアウトグループや ContentSizeFitter を付けないこと。
    /// Content のアンカー・ピボット・サイズ、およびセルのアンカー・ピボットはこのコンポーネントが上書きする。
    /// </remarks>
    [AddComponentMenu("UI Common Components/RecycleScrollView")]
    [RequireComponent(typeof(ScrollRect))]
    [DefaultExecutionOrder(100)]
    public sealed class RecycleScrollView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const int InvalidRow = int.MinValue;

        [Header("References")]
        [SerializeField] private ScrollRect _scrollRect;
        [Tooltip("セルのプレハブ。アンカーは点アンカー（ストレッチ不可）にし、サイズは RectTransform から取得する。")]
        [SerializeField] private RectTransform _cellPrefab;

        [Header("Layout")]
        [SerializeField] private RecycleScrollDirection _direction = RecycleScrollDirection.Vertical;
        [Tooltip("スクロールと直交する方向のセル数。1 ならリスト、2 以上でグリッド。")]
        [SerializeField, Min(1)] private int _columnCount = 1;
        [Tooltip("セル間のスペース。X は横方向、Y は縦方向。")]
        [SerializeField] private Vector2 _spacing = Vector2.zero;
        [Tooltip("スクロール領域の上下左右の余白。")]
        [SerializeField] private RectOffset _padding = new RectOffset();
        [Tooltip("画面外に保持する余分な行数（先頭側・末尾側それぞれ）。")]
        [SerializeField, Min(0)] private int _extraRows = 1;

        [Header("Scroll")]
        [SerializeField] private RecycleScrollLoopMode _loopMode = RecycleScrollLoopMode.Finite;
        [Tooltip("有限スクロール時の末端の挙動。")]
        [SerializeField] private RecycleScrollEdgeBehavior _edgeBehavior = RecycleScrollEdgeBehavior.Clamp;

        [Header("Snap / ScrollToIndex")]
        [SerializeField] private bool _snapEnabled;
        [Tooltip("スナップおよび ScrollToIndex で行を揃える位置。")]
        [SerializeField] private RecycleScrollAlignment _alignment = RecycleScrollAlignment.Top;
        [Tooltip("ScrollRect の慣性速度（px/秒）がこの値以下になったらスナップを開始する。")]
        [SerializeField, Min(0f)] private float _snapVelocityThreshold = 100f;
        [Tooltip("スナップ補間の所要時間（秒）。")]
        [SerializeField, Min(0f)] private float _snapDuration = 0.25f;
        [Tooltip("ScrollToIndex（アニメーションあり）の所要時間（秒）。")]
        [SerializeField, Min(0f)] private float _scrollToDuration = 0.4f;

        private RecycleScrollBinding _binding;
        private bool _hasBinding;
        private RectTransform _content;
        private RectTransform _viewport;
        private UnityAction<Vector2> _onValueChangedAction;
        private bool _ready;

        // セルプール
        private RectTransform[] _cellRects = new RectTransform[8];
        private int[] _cellRow = new int[8];
        private int _cellCount;
        private int _poolRows;
        private int _shownFirst = InvalidRow;
        private int _shownLast = InvalidRow;

        // レイアウトキャッシュ
        private bool _layoutValid;
        private bool _pendingRebuild;
        // ループモードは初期化時に確定し、実行中は変更しない
        private bool _isInfiniteMode;
        private bool _isVertical;
        private bool _isInfinite;
        private bool _canScroll;
        private Vector2 _cellSize;
        private int _cols;
        private int _dataCount;
        private int _rowCount;
        private float _rowSize;
        private float _rowStep;
        private float _crossStep;
        private float _padStart;
        private float _padEnd;
        private float _padCrossStart;
        private float _viewportLength;
        private float _maxScroll;
        private float _cycleLength;
        private int _baseCycles;

        // ドラッグ・補間・スナップ
        private bool _isDragging;
        private PointerEventData _lastDragEvent;
        private bool _isRepositioning;
        private bool _isUpdating;
        private bool _inBindPass;
        private bool _restartRequested;
        private bool _hasDeferredRefresh;
        private int _deferredDataCount;
        private bool _hasPendingScroll;
        private int _pendingScrollIndex;
        private bool _pendingScrollAnimated;
        private bool _velocityFixPending;
        private Vector2 _savedVelocity;
        private bool _snapPending;
        private bool _animActive;
        private bool _animIsSnap;
        private bool _savedInertia;
        private float _animFrom;
        private float _animTo;
        private float _animTime;
        private float _animDuration;
        private int _animRow;

        /// <summary>
        /// 現在表示されている先頭行の先頭データインデックス。表示できるものがない場合は -1。
        /// </summary>
        internal int FirstVisibleIndex
        {
            get
            {
                if (!_layoutValid || _dataCount <= 0 || _rowCount <= 0)
                {
                    return -1;
                }

                var scroll = GetScrollPosition();
                var row = Mathf.FloorToInt((scroll - _padStart - _rowSize) / _rowStep) + 1;
                if (!_isInfinite)
                {
                    row = Mathf.Clamp(row, 0, _rowCount - 1);
                }

                // ビューポートと交差する行が無い場合は -1
                var rowStart = _padStart + (row * _rowStep);
                if (rowStart >= scroll + _viewportLength || rowStart + _rowSize <= scroll)
                {
                    return -1;
                }

                return _isInfinite ? Mod(row, _rowCount) : row * _cols;
            }
        }

        /// <summary>
        /// セルのプレハブ。未設定の場合は null。
        /// </summary>
        internal RectTransform CellPrefab
        {
            get { return _cellPrefab; }
        }

        /// <summary>
        /// スナップ完了時に通知される。引数はスナップした行の先頭データインデックス。
        /// </summary>
        internal event Action<int> Snapped;

        /// <summary>
        /// バインディングを接続する。既に接続されているバインディングがある場合は、その OnDetached を呼んで解放する。
        /// </summary>
        internal void Attach(RecycleScrollBinding binding)
        {
            EnsureInitialized();
            DetachBinding();

            _binding = binding;
            _hasBinding = true;
            _dataCount = 0;
            for (var i = 0; i < _cellCount; i++)
            {
                _binding.OnCellCreated?.Invoke(i, _cellRects[i]);
            }

            HideAllCells();
        }

        /// <summary>
        /// データ件数を更新し、レイアウトを再計算して表示セルをすべて更新する。
        /// </summary>
        /// <param name="dataCount">データ件数。</param>
        internal void Refresh(int dataCount)
        {
            EnsureInitialized();
            if (_inBindPass)
            {
                // セル更新コールバック内からの呼び出しは、実行中のパスの後に反映する
                _deferredDataCount = Mathf.Max(0, dataCount);
                _hasDeferredRefresh = true;
                _restartRequested = true;
                return;
            }

            _dataCount = Mathf.Max(0, dataCount);
            RebuildLayout();
        }

        /// <summary>
        /// 指定した OnDetached を持つバインディングが現在接続されている場合のみ切り離す。
        /// </summary>
        internal void Detach(Action onDetachedToken)
        {
            if (_hasBinding && _binding.OnDetached == onDetachedToken)
            {
                DetachBinding();
            }
        }

        /// <summary>
        /// 指定したセルに現在割り当てられているデータインデックスを取得する。画面外に保持している予備のセルも対象になる。
        /// </summary>
        /// <param name="cellIndex">プール内のセルのインデックス。</param>
        /// <returns>データインデックス。cellIndex が範囲外、セルが未使用、またはデータ件数以上になる場合は -1。</returns>
        internal int GetDataIndex(int cellIndex)
        {
            if (cellIndex < 0 || cellIndex >= _cellCount || _dataCount <= 0)
            {
                return -1;
            }

            var row = _cellRow[cellIndex];
            if (row == InvalidRow)
            {
                return -1;
            }

            var dataIndex = ToDataIndex(row, cellIndex % _cols);
            return dataIndex < _dataCount ? dataIndex : -1;
        }

        private void DetachBinding()
        {
            if (!_hasBinding)
            {
                return;
            }

            // 古いバインディングのスナップ・補間・保留中のスクロール要求を破棄する
            CancelAnimation();
            _snapPending = false;
            _hasPendingScroll = false;

            var detached = _binding.OnDetached;
            _binding = default;
            _hasBinding = false;
            _dataCount = 0;
            if (detached != null)
            {
                detached();
            }
        }

        /// <summary>
        /// 指定したデータインデックスの行へスクロールする。
        /// </summary>
        internal void ScrollToIndex(int index, bool animated)
        {
            EnsureInitialized();
            if (!_layoutValid)
            {
                RebuildLayout();
            }

            if (!_layoutValid)
            {
                // ビューポートのレイアウト待ちの場合は、最新の要求を保持してレイアウト確定後に適用する
                if (_pendingRebuild)
                {
                    _hasPendingScroll = true;
                    _pendingScrollIndex = index;
                    _pendingScrollAnimated = animated;
                }

                return;
            }

            if (_dataCount <= 0 || !_canScroll)
            {
                return;
            }

            var currentScroll = GetScrollPosition();
            int row;
            float target;
            if (_isInfinite)
            {
                var wrapped = Mod(index, _rowCount);
                var currentRow = (currentScroll - GetAlignedScroll(0)) / _rowStep;
                var cycles = Mathf.RoundToInt((currentRow - wrapped) / _rowCount);
                row = wrapped + (cycles * _rowCount);
                target = GetAlignedScroll(row);
            }
            else
            {
                row = Mathf.Clamp(index, 0, _dataCount - 1) / _cols;
                target = Mathf.Clamp(GetAlignedScroll(row), 0f, _maxScroll);
            }

            CancelAnimation();
            _snapPending = false;
            _velocityFixPending = false;

            if (!animated || _scrollToDuration <= 0f)
            {
                _scrollRect.velocity = Vector2.zero;
                SetScrollPosition(target);
                if (_isInfinite)
                {
                    RewindIfNeeded();
                }

                UpdateVisibleCells(false);
                return;
            }

            StartAnimation(currentScroll, target, _scrollToDuration, false, row);
        }

        private void Reset()
        {
            _scrollRect = GetComponent<ScrollRect>();
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnDisable()
        {
            _isDragging = false;
            _lastDragEvent = null;
            CancelAnimation();
        }

        private void OnDestroy()
        {
            CancelAnimation();
            if (_scrollRect != null && _onValueChangedAction != null)
            {
                _scrollRect.onValueChanged.RemoveListener(_onValueChangedAction);
            }

            _onValueChangedAction = null;
            DetachBinding();
            Snapped = null;
        }

        private void OnValidate()
        {
            _columnCount = Mathf.Max(1, _columnCount);
            _extraRows = Mathf.Max(0, _extraRows);
            _snapVelocityThreshold = Mathf.Max(0f, _snapVelocityThreshold);
            _snapDuration = Mathf.Max(0f, _snapDuration);
            _scrollToDuration = Mathf.Max(0f, _scrollToDuration);
            _spacing = new Vector2(Mathf.Max(0f, _spacing.x), Mathf.Max(0f, _spacing.y));
            if (_padding == null)
            {
                _padding = new RectOffset();
            }

            if (_columnCount > 1 && _loopMode == RecycleScrollLoopMode.Infinite)
            {
                _loopMode = RecycleScrollLoopMode.Finite;
            }

            if (_cellPrefab != null && _cellPrefab.anchorMin != _cellPrefab.anchorMax)
            {
                UnityEngine.Debug.LogWarning(
                    "[RecycleScrollView] セルプレハブのアンカーがストレッチになっています。点アンカーにしてください（サイズ取得をスキップします）。",
                    this);
            }
        }

        private void LateUpdate()
        {
            if (!_ready)
            {
                return;
            }

            if (_velocityFixPending)
            {
                _scrollRect.velocity = _savedVelocity;
                _velocityFixPending = false;
            }

            if (_pendingRebuild || (_layoutValid && Mathf.Abs(GetViewportLength() - _viewportLength) > 0.5f))
            {
                RebuildLayout();
            }

            if (!_layoutValid)
            {
                return;
            }

            if (_animActive)
            {
                AdvanceAnimation();
            }
            else if (_snapPending)
            {
                TryStartSnap();
            }

            if (_isInfinite)
            {
                RewindIfNeeded();
            }

            UpdateVisibleCells(false);
        }

        /// <summary>
        /// ドラッグ開始時に呼ばれる。実行中の補間アニメーションとスナップ待ちを取り消す。
        /// </summary>
        /// <param name="eventData">ポインターイベント。</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            _isDragging = true;
            _lastDragEvent = eventData;
            _snapPending = false;
            CancelAnimation();
        }

        /// <summary>
        /// ドラッグ中に呼ばれる。無限スクロールの巻き戻し時にドラッグ基準位置を補正するため、最新のイベントを記録する。
        /// </summary>
        /// <param name="eventData">ポインターイベント。</param>
        public void OnDrag(PointerEventData eventData)
        {
            _lastDragEvent = eventData;
        }

        /// <summary>
        /// ドラッグ終了時に呼ばれる。慣性速度がしきい値以下になったときのスナップを予約する。
        /// </summary>
        /// <param name="eventData">ポインターイベント。</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            _lastDragEvent = null;
            _snapPending = true;
        }

        private void EnsureInitialized()
        {
            if (_ready)
            {
                return;
            }

            if (_scrollRect == null)
            {
                _scrollRect = GetComponent<ScrollRect>();
            }

            if (_scrollRect == null || _scrollRect.content == null)
            {
                throw new InvalidOperationException("[RecycleScrollView] ScrollRect または Content が設定されていません。");
            }

            _content = _scrollRect.content;
            _viewport = _scrollRect.viewport != null ? _scrollRect.viewport : _scrollRect.transform as RectTransform;
            _isVertical = _direction == RecycleScrollDirection.Vertical;
            _isInfiniteMode = _loopMode == RecycleScrollLoopMode.Infinite;

            if (_isVertical)
            {
                _content.anchorMin = new Vector2(0f, 1f);
                _content.anchorMax = new Vector2(1f, 1f);
            }
            else
            {
                _content.anchorMin = new Vector2(0f, 0f);
                _content.anchorMax = new Vector2(0f, 1f);
            }

            _content.pivot = new Vector2(0f, 1f);
            _content.sizeDelta = Vector2.zero;
            _content.anchoredPosition = Vector2.zero;

            _onValueChangedAction = OnScrollValueChanged;
            _scrollRect.onValueChanged.AddListener(_onValueChangedAction);
            _ready = true;
        }

        private void OnScrollValueChanged(Vector2 value)
        {
            if (_isRepositioning || _isUpdating || !_layoutValid)
            {
                return;
            }

            UpdateVisibleCells(false);
        }

        // ------------------------------------------------------------------
        // レイアウト
        // ------------------------------------------------------------------

        private void RebuildLayout()
        {
            _isUpdating = true;
            try
            {
                CalculateLayout();
                if (!_layoutValid)
                {
                    HideAllCells();
                    return;
                }

                EnsurePool();
                UpdateVisibleCells(true);
            }
            finally
            {
                _isUpdating = false;
            }

            if (_layoutValid && _hasPendingScroll)
            {
                // レイアウト確定前に要求されたスクロールを適用する
                _hasPendingScroll = false;
                ScrollToIndex(_pendingScrollIndex, _pendingScrollAnimated);
            }
        }

        private void CalculateLayout()
        {
            var wasInfinite = _isInfinite;
            _layoutValid = false;
            _pendingRebuild = false;

            try
            {
                ResolveCellSize();
            }
            catch (InvalidOperationException)
            {
                // レイアウトが無効な間は更新されないため、表示中のセルを残さない
                HideAllCells();
                throw;
            }

            _viewportLength = GetViewportLength();
            if (_viewportLength <= 0f)
            {
                _pendingRebuild = true;
                return;
            }

            _cols = Mathf.Max(1, _columnCount);
            // 件数が int.MaxValue 近くでもオーバーフローしないよう、商＋剰余の有無で算出する
            _rowCount = (_dataCount / _cols) + ((_dataCount % _cols) != 0 ? 1 : 0);

            var rowGap = _isVertical ? _spacing.y : _spacing.x;
            var crossGap = _isVertical ? _spacing.x : _spacing.y;
            _rowSize = _isVertical ? _cellSize.y : _cellSize.x;
            _rowStep = _rowSize + rowGap;
            _crossStep = (_isVertical ? _cellSize.x : _cellSize.y) + crossGap;
            _padStart = _isVertical ? _padding.top : _padding.left;
            _padEnd = _isVertical ? _padding.bottom : _padding.right;
            _padCrossStart = _isVertical ? _padding.left : _padding.top;

            var finiteLength = _padStart + _padEnd;
            if (_rowCount > 0)
            {
                finiteLength += (_rowCount * _rowStep) - rowGap;
            }

            _canScroll = _rowCount > 0 && finiteLength > _viewportLength + 0.01f;
            _isInfinite = _canScroll && _cols == 1 && _isInfiniteMode;

            var visibleRows = Mathf.CeilToInt(_viewportLength / _rowStep) + 2;
            _poolRows = visibleRows + (2 * _extraRows);
            if (!_isInfinite)
            {
                _poolRows = Mathf.Min(_poolRows, _rowCount);
            }

            if (_rowCount == 0)
            {
                _poolRows = 0;
            }

            float contentLength;
            if (_isInfinite)
            {
                _cycleLength = _rowCount * _rowStep;
                _baseCycles = Mathf.CeilToInt(_viewportLength / _cycleLength) + 1;
                var totalCycles = (2 * _baseCycles) + 2;
                contentLength = _padStart + _padEnd + (totalCycles * _cycleLength) - rowGap;
                _maxScroll = 0f;
            }
            else
            {
                contentLength = finiteLength;
                _maxScroll = Mathf.Max(0f, contentLength - _viewportLength);
            }

            _content.sizeDelta = _isVertical ? new Vector2(0f, contentLength) : new Vector2(contentLength, 0f);

            var scroll = GetScrollPosition();
            if (!_canScroll)
            {
                scroll = 0f;
            }
            else if (_isInfinite)
            {
                var low = _baseCycles * _cycleLength;
                scroll = low + Mathf.Repeat(scroll - low, _cycleLength);
            }
            else
            {
                scroll = Mathf.Clamp(scroll, 0f, _maxScroll);
            }

            _isRepositioning = true;
            SetScrollPosition(scroll);
            _isRepositioning = false;

            _scrollRect.vertical = _isVertical && _canScroll;
            _scrollRect.horizontal = !_isVertical && _canScroll;
            if (_isInfinite)
            {
                _scrollRect.movementType = ScrollRect.MovementType.Unrestricted;
            }
            else
            {
                _scrollRect.movementType = _edgeBehavior == RecycleScrollEdgeBehavior.Elastic
                    ? ScrollRect.MovementType.Elastic
                    : ScrollRect.MovementType.Clamped;
            }

            _layoutValid = true;

            if (_animActive)
            {
                // 再構築で補間の目的地が無効になった場合は取り消し、有効な場合は範囲内に収める
                if (!_canScroll || _isInfinite != wasInfinite)
                {
                    CancelAnimation();
                    _snapPending = false;
                }
                else if (!_isInfinite)
                {
                    _animFrom = Mathf.Clamp(_animFrom, 0f, _maxScroll);
                    _animTo = Mathf.Clamp(_animTo, 0f, _maxScroll);
                }
            }
        }

        private void ResolveCellSize()
        {
            if (_cellPrefab == null)
            {
                throw new InvalidOperationException("[RecycleScrollView] セルプレハブが設定されていません。");
            }

            if (_cellPrefab.anchorMin != _cellPrefab.anchorMax)
            {
                throw new InvalidOperationException("[RecycleScrollView] セルプレハブのアンカーがストレッチのためサイズを取得できません。");
            }

            var size = _cellPrefab.rect.size;
            if (size.x <= 0f || size.y <= 0f)
            {
                throw new InvalidOperationException("[RecycleScrollView] セルプレハブのサイズが 0 以下です。");
            }

            _cellSize = size;
        }

        private float GetViewportLength()
        {
            var rect = _viewport.rect;
            return _isVertical ? rect.height : rect.width;
        }

        private float GetScrollPosition()
        {
            var position = _content.anchoredPosition;
            return _isVertical ? position.y : -position.x;
        }

        private void SetScrollPosition(float scroll)
        {
            var position = _content.anchoredPosition;
            if (_isVertical)
            {
                position.y = scroll;
            }
            else
            {
                position.x = -scroll;
            }

            _content.anchoredPosition = position;
        }

        /// <summary>
        /// 指定した（仮想）行を Alignment に従って揃えたときのスクロール位置。
        /// </summary>
        private float GetAlignedScroll(int row)
        {
            var rowStart = _padStart + (row * _rowStep);
            switch (_alignment)
            {
                case RecycleScrollAlignment.Center:
                    return rowStart + (_rowSize * 0.5f) - (_viewportLength * 0.5f);
                case RecycleScrollAlignment.Bottom:
                    return rowStart + _rowSize + _padEnd - _viewportLength;
                default:
                    return rowStart - _padStart;
            }
        }

        // ------------------------------------------------------------------
        // セルプール
        // ------------------------------------------------------------------

        private void EnsurePool()
        {
            var needed = _poolRows * _cols;
            while (_cellCount < needed)
            {
                CreateCell();
            }

            for (var i = 0; i < _cellCount; i++)
            {
                _cellRow[i] = InvalidRow;
                if (_cellRects[i].gameObject.activeSelf)
                {
                    _cellRects[i].gameObject.SetActive(false);
                }
            }

            _shownFirst = InvalidRow;
            _shownLast = InvalidRow;
        }

        private void CreateCell()
        {
            if (_cellCount >= _cellRects.Length)
            {
                Array.Resize(ref _cellRects, _cellRects.Length * 2);
                Array.Resize(ref _cellRow, _cellRow.Length * 2);
            }

            var cell = Instantiate(_cellPrefab, _content);
            cell.anchorMin = new Vector2(0f, 1f);
            cell.anchorMax = new Vector2(0f, 1f);
            cell.pivot = new Vector2(0f, 1f);
            cell.sizeDelta = _cellSize;
            cell.localScale = Vector3.one;
            cell.gameObject.SetActive(false);

            _cellRects[_cellCount] = cell;
            _cellRow[_cellCount] = InvalidRow;
            if (_hasBinding)
            {
                _binding.OnCellCreated?.Invoke(_cellCount, cell);
            }

            _cellCount++;
        }

        private void HideAllCells()
        {
            for (var i = 0; i < _cellCount; i++)
            {
                _cellRow[i] = InvalidRow;
                if (_cellRects[i].gameObject.activeSelf)
                {
                    _cellRects[i].gameObject.SetActive(false);
                }
            }

            _shownFirst = InvalidRow;
            _shownLast = InvalidRow;
        }

        private void UpdateVisibleCells(bool force)
        {
            if (_inBindPass)
            {
                // セル更新コールバック内からの要求は、実行中のパスを中断して最新の状態で再実行する
                _restartRequested = true;
                return;
            }

            _inBindPass = true;
            try
            {
                var pass = force;
                var guard = 0;
                do
                {
                    _restartRequested = false;
                    if (_hasDeferredRefresh)
                    {
                        _hasDeferredRefresh = false;
                        _dataCount = _deferredDataCount;
                        CalculateLayout();
                        if (_layoutValid)
                        {
                            EnsurePool();
                        }
                        else
                        {
                            HideAllCells();
                        }

                        pass = true;
                    }

                    BindPass(pass);
                    if (_restartRequested)
                    {
                        pass = true;
                    }
                }
                while (_restartRequested && ++guard < 8);
                _restartRequested = false;
            }
            finally
            {
                _inBindPass = false;
            }
        }

        private void BindPass(bool force)
        {
            if (!_layoutValid || !_hasBinding || _dataCount <= 0 || _poolRows <= 0)
            {
                return;
            }

            var scroll = GetScrollPosition();
            var first = Mathf.FloorToInt((scroll - _padStart - _rowSize) / _rowStep) + 1 - _extraRows;
            var last = Mathf.CeilToInt((scroll + _viewportLength - _padStart) / _rowStep) - 1 + _extraRows;

            if (!_isInfinite)
            {
                // Elastic の引っ張り中などで範囲外になる場合は端の行にクランプする
                first = Mathf.Clamp(first, 0, _rowCount - 1);
                last = Mathf.Clamp(last, 0, _rowCount - 1);
            }

            if (last - first + 1 > _poolRows)
            {
                last = first + _poolRows - 1;
            }

            if (!force && first == _shownFirst && last == _shownLast)
            {
                return;
            }

            var wasUpdating = _isUpdating;
            _isUpdating = true;
            try
            {
                _shownFirst = first;
                _shownLast = last;

                var total = _poolRows * _cols;
                for (var i = 0; i < total; i++)
                {
                    var row = _cellRow[i];
                    if (row != InvalidRow && (row < first || row > last))
                    {
                        _cellRow[i] = InvalidRow;
                        var go = _cellRects[i].gameObject;
                        if (go.activeSelf)
                        {
                            go.SetActive(false);
                        }
                    }
                }

                for (var row = first; row <= last && !_restartRequested; row++)
                {
                    var slot = Mod(row, _poolRows);
                    for (var col = 0; col < _cols && !_restartRequested; col++)
                    {
                        var cellIndex = (slot * _cols) + col;
                        if (_cellRow[cellIndex] == row && !force)
                        {
                            continue;
                        }

                        _cellRow[cellIndex] = row;
                        var rect = _cellRects[cellIndex];
                        var dataIndex = ToDataIndex(row, col);
                        if (dataIndex >= _dataCount)
                        {
                            if (rect.gameObject.activeSelf)
                            {
                                rect.gameObject.SetActive(false);
                            }

                            continue;
                        }

                        SetCellPosition(rect, row, col);
                        if (!rect.gameObject.activeSelf)
                        {
                            rect.gameObject.SetActive(true);
                        }

                        _binding.OnBindCell?.Invoke(cellIndex, dataIndex);
                    }
                }
            }
            finally
            {
                _isUpdating = wasUpdating;
            }
        }

        /// <summary>
        /// （仮想）行と列をデータインデックスに変換する。無限スクロール時は周回分を戻す。データ件数以上の値を返すことがある。
        /// </summary>
        private int ToDataIndex(int row, int col)
        {
            return _isInfinite ? Mod(row, _rowCount) : (row * _cols) + col;
        }

        private void SetCellPosition(RectTransform rect, int row, int col)
        {
            var along = _padStart + (row * _rowStep);
            var cross = _padCrossStart + (col * _crossStep);
            rect.anchoredPosition = _isVertical ? new Vector2(cross, -along) : new Vector2(along, -cross);
        }

        // ------------------------------------------------------------------
        // 無限スクロール
        // ------------------------------------------------------------------

        /// <summary>
        /// スクロール位置が中央の1周期から外れたら、周期の整数倍だけ巻き戻す。
        /// </summary>
        private void RewindIfNeeded()
        {
            var scroll = GetScrollPosition();
            var low = _baseCycles * _cycleLength;
            if (scroll >= low && scroll < low + _cycleLength)
            {
                return;
            }

            var shift = Mathf.Floor((scroll - low) / _cycleLength) * _cycleLength;
            _isRepositioning = true;
            SetScrollPosition(scroll - shift);
            if (_animActive)
            {
                _animFrom -= shift;
                _animTo -= shift;
                _animRow -= Mathf.RoundToInt(shift / _rowStep);
            }

            if (_isDragging && _lastDragEvent != null)
            {
                // ドラッグの基準位置を巻き戻し後の位置に合わせ直す
                _scrollRect.OnBeginDrag(_lastDragEvent);
                _savedVelocity = _scrollRect.velocity;
                _velocityFixPending = true;
            }

            _isRepositioning = false;
        }

        // ------------------------------------------------------------------
        // 補間・スナップ
        // ------------------------------------------------------------------

        private void StartAnimation(float from, float to, float duration, bool isSnap, int row)
        {
            if (!_animActive)
            {
                _savedInertia = _scrollRect.inertia;
            }

            _scrollRect.inertia = false;
            _scrollRect.velocity = Vector2.zero;
            _animActive = true;
            _animIsSnap = isSnap;
            _animFrom = from;
            _animTo = to;
            _animTime = 0f;
            _animDuration = duration;
            _animRow = row;
        }

        private void CancelAnimation()
        {
            if (!_animActive)
            {
                return;
            }

            _animActive = false;
            if (_scrollRect != null)
            {
                _scrollRect.inertia = _savedInertia;
            }
        }

        private void AdvanceAnimation()
        {
            _animTime += Time.unscaledDeltaTime;
            var t = _animDuration > 0f ? Mathf.Clamp01(_animTime / _animDuration) : 1f;
            var inverse = 1f - t;
            var eased = 1f - (inverse * inverse * inverse);

            _isRepositioning = true;
            SetScrollPosition(Mathf.LerpUnclamped(_animFrom, _animTo, eased));
            _scrollRect.velocity = Vector2.zero;
            _isRepositioning = false;

            if (t < 1f)
            {
                return;
            }

            _animActive = false;
            _scrollRect.inertia = _savedInertia;
            if (_animIsSnap)
            {
                // 通知前に最終位置のウィンドウを確定させる
                if (_isInfinite)
                {
                    RewindIfNeeded();
                }

                UpdateVisibleCells(false);
                RaiseSnapped(_animRow);
            }
        }

        private void TryStartSnap()
        {
            if (_isDragging)
            {
                return;
            }

            if (!_snapEnabled || !_canScroll)
            {
                _snapPending = false;
                return;
            }

            var scroll = GetScrollPosition();
            if (!_isInfinite && (scroll < -0.5f || scroll > _maxScroll + 0.5f))
            {
                // Elastic で範囲外にいる間は、戻りきるまで待つ
                return;
            }

            var velocity = _scrollRect.velocity;
            var speed = Mathf.Abs(_isVertical ? velocity.y : velocity.x);
            if (speed > _snapVelocityThreshold)
            {
                return;
            }

            var row = Mathf.RoundToInt((scroll - GetAlignedScroll(0)) / _rowStep);
            if (!_isInfinite)
            {
                row = Mathf.Clamp(row, 0, _rowCount - 1);
            }

            var target = GetAlignedScroll(row);
            if (!_isInfinite)
            {
                target = Mathf.Clamp(target, 0f, _maxScroll);
            }

            _snapPending = false;
            if (Mathf.Abs(target - scroll) < 0.01f)
            {
                RaiseSnapped(row);
                return;
            }

            StartAnimation(scroll, target, _snapDuration, true, row);
        }

        private void RaiseSnapped(int row)
        {
            var handler = Snapped;
            if (handler == null)
            {
                return;
            }

            var dataIndex = _isInfinite ? Mod(row, _rowCount) : Mathf.Clamp(row, 0, _rowCount - 1) * _cols;
            handler(dataIndex);
        }

        private static int Mod(int value, int modulus)
        {
            var result = value % modulus;
            return result < 0 ? result + modulus : result;
        }
    }
}
