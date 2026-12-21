using System;
using TMPro;
using UnityEngine;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// <see cref="ExclusiveButton"/> の動作確認用スクリプト。シーンに配置したボタンへ通知先を登録し、結果を表示する。
    /// </summary>
    [AddComponentMenu("UI Common Components/ButtonLockerDebugger")]
    public sealed class ButtonLockerDebugger : MonoBehaviour
    {
        [SerializeField] private ExclusiveButton _syncButton;
        [SerializeField] private ExclusiveButton _errorButton;
        [SerializeField] private LongPressButton _longPressButton;
        [SerializeField] private TMP_Text _statusText;

        [Tooltip("ButtonLocker.LockSeconds に反映する。再生中の変更もすぐに反映される")]
        [SerializeField, Min(0f)] private float _lockSeconds = 0.2f;

        private int _executedCount;
        private int _shownExecutedCount = -1;
        private bool _shownLocked;
        private bool _isLongPressing;
        private bool _shownLongPressing;

        private void Start()
        {
            _syncButton.AddListener(CountUp);
            _errorButton.AddListener(Fail);
            _longPressButton.AddListener(CountUp);
            _longPressButton.AddLongPressStartedListener(StartLongPress);
            _longPressButton.AddLongPressEndedListener(EndLongPress);
            ApplyLockSeconds();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 再生していない間は static を書き換えない
            if (Application.isPlaying)
            {
                ApplyLockSeconds();
            }
        }
#endif

        private void ApplyLockSeconds()
        {
            ButtonLocker.LockSeconds = _lockSeconds;
        }

        private void Update()
        {
            var isLocked = ButtonLocker.IsLocked;
            if (_executedCount == _shownExecutedCount && isLocked == _shownLocked && _isLongPressing == _shownLongPressing)
            {
                return;
            }

            _shownExecutedCount = _executedCount;
            _shownLocked = isLocked;
            _shownLongPressing = _isLongPressing;
            _statusText.text = $"Executed: {_executedCount}\nLocked: {isLocked}\nLongPressing: {_isLongPressing}";
        }

        private void CountUp()
        {
            _executedCount++;
        }

        private void StartLongPress()
        {
            _isLongPressing = true;
        }

        private void EndLongPress()
        {
            _isLongPressing = false;
        }

        private void Fail()
        {
            _executedCount++;
            throw new InvalidOperationException("[ButtonLockerDebugger] 動作確認用の例外");
        }
    }
}
