using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UICommonComponents
{
    /// <summary>
    /// <see cref="Button"/> のクリックに <see cref="ButtonLocker"/> のロックを追加して、複数ボタンの同時押しと連打を防ぐ排他ボタン。
    /// </summary>
    /// <remarks>
    /// 通知先は同期処理だけに対応する。async のラムダ式やメソッドは登録しないこと。
    /// 最初の await で完了したとみなされ、処理の途中でロックが解除される。
    /// </remarks>
    [AddComponentMenu("UI Common Components/ExclusiveButton")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ExclusiveButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private UnityEvent _onClick = new UnityEvent();

        /// <summary>
        /// クリックが受け付けられたときの通知先を追加する。Inspector の設定の後に、追加した順で呼ばれる。
        /// </summary>
        /// <param name="listener">通知先。同期処理だけに対応する。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void AddListener(UnityAction listener)
        {
            if (listener == null)
            {
                throw new ArgumentNullException(nameof(listener));
            }

            _onClick.AddListener(listener);
        }

        /// <summary>
        /// <see cref="AddListener"/> で追加した通知先を解除する。
        /// </summary>
        /// <param name="listener">解除する通知先。</param>
        /// <exception cref="ArgumentNullException"><paramref name="listener"/> が null の場合。</exception>
        public void RemoveListener(UnityAction listener)
        {
            if (listener == null)
            {
                throw new ArgumentNullException(nameof(listener));
            }

            _onClick.RemoveListener(listener);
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
                    $"{nameof(ExclusiveButton)}: Button が設定されていません（GameObject: {gameObject.name}）。");
            }

            _button.onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            if (!ButtonLocker.TryLock())
            {
                return;
            }

            try
            {
                _onClick.Invoke();
            }
            finally
            {
                // 例外は呼び出し元へ伝え、ロックだけは必ず解除する
                ButtonLocker.Unlock();
            }
        }
    }
}
