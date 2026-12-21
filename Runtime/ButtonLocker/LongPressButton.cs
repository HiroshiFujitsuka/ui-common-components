using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UICommonComponents
{
    /// <summary>
    /// クリックと長押しに対応する排他ボタン。クリックの動作は <see cref="ExclusiveButton"/> と同じ。
    /// 長押しは、開始する時点で <see cref="ButtonLocker"/> がロックされていなければ始まり、終わるまでロックを保持する。
    /// </summary>
    /// <remarks>
    /// <para>長押しは、指やカーソルを離す、ボタンの外へ出る、非アクティブ化や破棄、アプリがフォーカスを失う、のいずれかで終わる。</para>
    /// <para>長押しの時間を超えて押した場合は、長押しが始まらなくてもクリックを通知しない。</para>
    /// <para>通知先は同期処理だけに対応する。async のラムダ式やメソッドは登録しないこと。</para>
    /// </remarks>
    [AddComponentMenu("UI Common Components/LongPressButton")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class LongPressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField, Min(0f)] private float _longPressSeconds = 0.5f;
        [SerializeField] private UnityEvent _onClick = new UnityEvent();
        [SerializeField] private UnityEvent _onLongPressStarted = new UnityEvent();
        [SerializeField] private UnityEvent _onLongPressEnded = new UnityEvent();

        // 押下中のポインターと、押した時刻。クリックを無視するかの判定に使うため、ボタンの外へ出ても離すまで保持する
        private readonly Dictionary<int, float> _pressedTimes = new Dictionary<int, float>();

        private int _pointerId; // 長押しの対象のポインター
        private float _pressedTime;
        private bool _isWaiting; // 押されていて、長押しの時間に達していない
        private bool _isLongPressing; // ロックを保持して長押し中
        private bool _isStarting; // 長押しの開始を通知中
        private bool _isEndRequested; // 開始の通知中に終了が要求された
        private int _ignoreClickFrame = -1;

        /// <summary>
        /// クリックの通知先を追加する。
        /// </summary>
        /// <param name="listener">通知先。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void AddListener(UnityAction listener)
        {
            Add(_onClick, listener);
        }

        /// <summary>
        /// クリックの通知先を解除する。
        /// </summary>
        /// <param name="listener">解除する通知先。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void RemoveListener(UnityAction listener)
        {
            Remove(_onClick, listener);
        }

        /// <summary>
        /// 長押しが始まったときの通知先を追加する。
        /// </summary>
        /// <param name="listener">通知先。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void AddLongPressStartedListener(UnityAction listener)
        {
            Add(_onLongPressStarted, listener);
        }

        /// <summary>
        /// 長押しが始まったときの通知先を解除する。
        /// </summary>
        /// <param name="listener">解除する通知先。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void RemoveLongPressStartedListener(UnityAction listener)
        {
            Remove(_onLongPressStarted, listener);
        }

        /// <summary>
        /// 長押しが終わったときの通知先を追加する。
        /// </summary>
        /// <param name="listener">通知先。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void AddLongPressEndedListener(UnityAction listener)
        {
            Add(_onLongPressEnded, listener);
        }

        /// <summary>
        /// 長押しが終わったときの通知先を解除する。
        /// </summary>
        /// <param name="listener">解除する通知先。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void RemoveLongPressEndedListener(UnityAction listener)
        {
            Remove(_onLongPressEnded, listener);
        }

        /// <summary>
        /// 長押しの判定を開始する。
        /// </summary>
        /// <param name="eventData">ポインターの情報。</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _pressedTimes[eventData.pointerId] = Time.unscaledTime;
            if (_isWaiting || _isLongPressing || !CanPress())
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _pressedTime = Time.unscaledTime;
            _isWaiting = true;
        }

        /// <summary>
        /// 長押しを終了する。
        /// </summary>
        /// <param name="eventData">ポインターの情報。</param>
        public void OnPointerUp(PointerEventData eventData)
        {
            // クリックはこの直後に同じフレームで通知されるため、長く押した場合は無視する
            if (_pressedTimes.TryGetValue(eventData.pointerId, out var pressedTime))
            {
                _pressedTimes.Remove(eventData.pointerId);
                if (Time.unscaledTime - pressedTime >= _longPressSeconds)
                {
                    _ignoreClickFrame = Time.frameCount;
                }
            }

            if (eventData.pointerId == _pointerId)
            {
                EndPress();
            }
        }

        /// <summary>
        /// ボタンの外へ出た場合は、長押しを終了する。
        /// </summary>
        /// <param name="eventData">ポインターの情報。</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId)
            {
                EndPress();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_button == null || _button.gameObject != gameObject)
            {
                _button = GetComponent<Button>();
            }
        }
#endif

        private void Awake()
        {
            if (_button == null)
            {
                throw new MissingComponentException(
                    $"{nameof(LongPressButton)}: Button が設定されていません（GameObject: {gameObject.name}）。");
            }

            _button.onClick.AddListener(OnClick);
        }

        private void Update()
        {
            // 押した後に Button が無効になった場合は、長押しを始めない
            if (_isWaiting && !CanPress())
            {
                _isWaiting = false;
            }

            if (!_isWaiting || Time.unscaledTime - _pressedTime < _longPressSeconds)
            {
                return;
            }

            _isWaiting = false;
            if (!ButtonLocker.TryLock())
            {
                return;
            }

            // 通知先で例外が出ても、離したときにロックを解除できるように、先に状態を変える
            _isLongPressing = true;
            _isStarting = true;
            try
            {
                _onLongPressStarted.Invoke();
            }
            finally
            {
                _isStarting = false;
                if (_isEndRequested)
                {
                    _isEndRequested = false;
                    EndPress();
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // 離した通知が届かず、ロックが残るのを防ぐ
            if (!hasFocus)
            {
                EndPress();
            }
        }

        private void OnDisable()
        {
            _pressedTimes.Clear();
            EndPress();
        }

        private void OnClick()
        {
            if (Time.frameCount == _ignoreClickFrame || !ButtonLocker.TryLock())
            {
                return;
            }

            try
            {
                _onClick.Invoke();
            }
            finally
            {
                ButtonLocker.Unlock();
            }
        }

        private void EndPress()
        {
            _isWaiting = false;
            if (!_isLongPressing)
            {
                return;
            }

            // 開始の通知が終わる前に、終了を通知しない
            if (_isStarting)
            {
                _isEndRequested = true;
                return;
            }

            _isLongPressing = false;
            try
            {
                _onLongPressEnded.Invoke();
            }
            finally
            {
                ButtonLocker.Unlock();
            }
        }

        private bool CanPress()
        {
            return _button.IsActive() && _button.IsInteractable();
        }

        private static void Add(UnityEvent unityEvent, UnityAction listener)
        {
            if (listener == null)
            {
                throw new ArgumentNullException(nameof(listener));
            }

            unityEvent.AddListener(listener);
        }

        private static void Remove(UnityEvent unityEvent, UnityAction listener)
        {
            if (listener == null)
            {
                throw new ArgumentNullException(nameof(listener));
            }

            unityEvent.RemoveListener(listener);
        }
    }
}
