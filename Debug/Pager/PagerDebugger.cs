using TMPro;
using UnityEngine;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// <see cref="PageView"/> の動作確認用スクリプト。Inspector でページ数と index を変更し、通知された値を表示する。
    /// </summary>
    [AddComponentMenu("UI Common Components/PagerDebugger")]
    public sealed class PagerDebugger : MonoBehaviour
    {
        [SerializeField] private PageView _pageView;
        [SerializeField] private TMP_Text _statusText;

        [Tooltip("ボタンを設定していない PageView の OnNext を呼ぶ確認用（任意）")]
        [SerializeField] private ExclusiveButton _onNextButton;

        [Tooltip("ボタンを設定していない PageView の OnPrevious を呼ぶ確認用（任意）")]
        [SerializeField] private ExclusiveButton _onPreviousButton;

        [Tooltip("再生中に変更すると SetPageCount を呼ぶ")]
        [SerializeField] private int _pageCount = 5;

        [Tooltip("再生中に変更すると SetCurrentIndex を呼ぶ")]
        [SerializeField] private int _index;

        private int _appliedPageCount;
        private int _appliedIndex;
        private int _notifiedCount;
        private int _notifiedIndex;
        private int _shownNotifiedCount = -1;
        private int _shownPageCount;
        private int _shownIndex;

        private void Awake()
        {
            _pageView.OnIndexChanged += OnIndexChanged;

            if (_onNextButton != null)
            {
                _onNextButton.AddListener(_pageView.OnNext);
            }

            if (_onPreviousButton != null)
            {
                _onPreviousButton.AddListener(_pageView.OnPrevious);
            }
        }

        private void Start()
        {
            _pageView.SetPageCount(_pageCount);
            _pageView.SetCurrentIndex(_index);
            SyncFields();
        }

        private void OnDestroy()
        {
            if (_pageView != null)
            {
                _pageView.OnIndexChanged -= OnIndexChanged;

                if (_onNextButton != null)
                {
                    _onNextButton.RemoveListener(_pageView.OnNext);
                }

                if (_onPreviousButton != null)
                {
                    _onPreviousButton.RemoveListener(_pageView.OnPrevious);
                }
            }
        }

        private void Update()
        {
            // 一時停止中は両方が変更されることがあるため、先に両方の値を控える
            var pageCount = _pageCount;
            var index = _index;
            var isPageCountEdited = pageCount != _appliedPageCount;
            var isIndexEdited = index != _appliedIndex;

            // 範囲外の値は PageView が例外にする。次のフレームで毎回呼ばないように、先にフィールドを戻す
            _pageCount = _appliedPageCount;

            if (isPageCountEdited)
            {
                _pageView.SetPageCount(pageCount);
            }

            if (isIndexEdited)
            {
                _index = _appliedIndex;

                try
                {
                    _pageView.SetCurrentIndex(index);
                }
                finally
                {
                    // 先にページ数を反映していた場合に、例外でも Inspector の値を合わせる
                    SyncFields();
                }
            }

            SyncFields();
            ShowStatus();
        }

        private void SyncFields()
        {
            _pageCount = _appliedPageCount = _pageView.PageCount;
            _index = _appliedIndex = _pageView.CurrentIndex;
        }

        private void ShowStatus()
        {
            if (_notifiedCount == _shownNotifiedCount
                && _pageView.PageCount == _shownPageCount
                && _pageView.CurrentIndex == _shownIndex)
            {
                return;
            }

            _shownNotifiedCount = _notifiedCount;
            _shownPageCount = _pageView.PageCount;
            _shownIndex = _pageView.CurrentIndex;

            var notified = _notifiedCount == 0 ? "-" : _notifiedIndex.ToString();
            _statusText.text =
                $"PageCount: {_shownPageCount} / Index: {_shownIndex}\nOnIndexChanged: {notified} ({_notifiedCount} times)";
        }

        private void OnIndexChanged(int index)
        {
            _notifiedIndex = index;
            _notifiedCount++;
        }
    }
}
