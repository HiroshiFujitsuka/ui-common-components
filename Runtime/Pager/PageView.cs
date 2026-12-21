using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// ページ数と現在位置を管理する。表示は <see cref="PageCountViewBase"/> に任せる。
    /// </summary>
    /// <remarks>
    /// 現在位置は 0 始まりで、有効範囲は <c>0 &lt;= index &lt; PageCount</c>。Awake より前でも設定できる。
    /// </remarks>
    [AddComponentMenu("UI Common Components/PageView")]
    [DisallowMultipleComponent]
    public sealed class PageView : MonoBehaviour
    {
        [SerializeField] private PageCountViewBase _countView;
        [SerializeField] private ExclusiveButton _nextButton;
        [SerializeField] private ExclusiveButton _previousButton;

        [Tooltip("末尾の次を先頭、先頭の前を末尾にする")]
        [SerializeField] private bool _isLoop;

        private int _pageCount = 1;
        private int _currentIndex;
#if UNITY_EDITOR
        private bool _shownLoop;
#endif

        /// <summary>
        /// 現在位置が変わったときに、新しい index を通知する。内部状態と表示を更新した後に呼ばれる。
        /// </summary>
        public event Action<int> OnIndexChanged;

        /// <summary>
        /// 総ページ数。初期値は 1。
        /// </summary>
        public int PageCount
        {
            get { return _pageCount; }
        }

        /// <summary>
        /// 現在の index（0 始まり）。初期値は 0。
        /// </summary>
        public int CurrentIndex
        {
            get { return _currentIndex; }
        }

        /// <summary>
        /// 末尾の次を先頭、先頭の前を末尾にする場合は true。変更すると、ボタンの表示にすぐ反映する。
        /// </summary>
        public bool IsLoop
        {
            get { return _isLoop; }
            set
            {
                _isLoop = value;
                UpdateButtons();
            }
        }

        /// <summary>
        /// 総ページ数を設定する。現在位置が範囲外になる場合は、末尾に丸める。
        /// </summary>
        /// <param name="pageCount">総ページ数。1 以上。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageCount"/> が 1 未満の場合。</exception>
        public void SetPageCount(int pageCount)
        {
            if (pageCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageCount), pageCount, "pageCount は 1 以上を指定してください。");
            }

            var previousIndex = _currentIndex;
            _pageCount = pageCount;
            _currentIndex = Math.Min(_currentIndex, pageCount - 1);

            RefreshAll();

            if (_currentIndex != previousIndex)
            {
                OnIndexChanged?.Invoke(_currentIndex);
            }
        }

        /// <summary>
        /// 現在位置を設定する。
        /// </summary>
        /// <param name="index">index（0 始まり）。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> が範囲外の場合。</exception>
        public void SetCurrentIndex(int index)
        {
            if (index < 0 || index >= _pageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"index は 0 以上 {_pageCount} 未満を指定してください。");
            }

            if (index == _currentIndex)
            {
                return;
            }

            _currentIndex = index;
            RefreshCurrent();
            OnIndexChanged?.Invoke(_currentIndex);
        }

        /// <summary>
        /// 次のページへ移動する。末尾では、ループする場合は先頭へ移動し、しない場合は何もしない。
        /// </summary>
        public void OnNext()
        {
            if (_currentIndex < _pageCount - 1)
            {
                SetCurrentIndex(_currentIndex + 1);
            }
            else if (_isLoop)
            {
                SetCurrentIndex(0);
            }
        }

        /// <summary>
        /// 前のページへ移動する。先頭では、ループする場合は末尾へ移動し、しない場合は何もしない。
        /// </summary>
        public void OnPrevious()
        {
            if (_currentIndex > 0)
            {
                SetCurrentIndex(_currentIndex - 1);
            }
            else if (_isLoop)
            {
                SetCurrentIndex(_pageCount - 1);
            }
        }

        private void Awake()
        {
            if (_countView == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(PageView)}: PageCountViewBase が設定されていません（GameObject: {gameObject.name}）。");
            }

            _countView.OnSelectIndex += SetCurrentIndex;

            if (_nextButton != null)
            {
                _nextButton.AddListener(OnNext);
            }

            if (_previousButton != null)
            {
                _previousButton.AddListener(OnPrevious);
            }

            RefreshAll();
        }

#if UNITY_EDITOR
        // 再生中の Inspector の変更を反映する。OnValidate ではアクティブを切り替えられないため、ここで行う
        private void Update()
        {
            if (_isLoop != _shownLoop)
            {
                UpdateButtons();
            }
        }
#endif

        private void OnDestroy()
        {
            if (_countView != null)
            {
                _countView.OnSelectIndex -= SetCurrentIndex;
            }

            if (_nextButton != null)
            {
                _nextButton.RemoveListener(OnNext);
            }

            if (_previousButton != null)
            {
                _previousButton.RemoveListener(OnPrevious);
            }
        }

        private void RefreshAll()
        {
            // Awake より前は未検証のため、未設定の場合は Awake の例外に任せる
            if (_countView != null)
            {
                _countView.SetPageCount(_pageCount);
            }

            RefreshCurrent();
        }

        private void RefreshCurrent()
        {
            if (_countView != null)
            {
                _countView.SetCurrentIndex(_currentIndex);
            }

            UpdateButtons();
        }

        private void UpdateButtons()
        {
#if UNITY_EDITOR
            _shownLoop = _isLoop;
#endif

            // 1ページの場合は移動先がないため、ループしても表示しない
            var canLoop = _isLoop && _pageCount > 1;

            if (_nextButton != null)
            {
                _nextButton.gameObject.SetActive(canLoop || _currentIndex < _pageCount - 1);
            }

            if (_previousButton != null)
            {
                _previousButton.gameObject.SetActive(canLoop || _currentIndex > 0);
            }
        }
    }
}
