using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// 全ダイアログ View のベースクラス。プレハブのルートに継承先を付ける。
    /// View はプールで再利用されるため、閉じた後に参照を保持しないこと。
    /// </summary>
    [AddComponentMenu("UI Common Components/DialogViewBase")]
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public abstract class DialogViewBase : MonoBehaviour
    {
        [SerializeField] private RectTransform _animationTarget;

        private CanvasGroup _canvasGroup;

        /// <summary>
        /// 閉じることが要求されたときに通知される。
        /// </summary>
        public event Action CloseRequested;

        /// <summary>
        /// 開閉アニメーションの対象。未設定の場合はルートを使う。
        /// </summary>
        public RectTransform AnimationTarget
        {
            get { return _animationTarget != null ? _animationTarget : (RectTransform)transform; }
        }

        /// <summary>
        /// ダイアログ全体の <see cref="UnityEngine.CanvasGroup"/>。開閉アニメーションで alpha を操作できる。
        /// </summary>
        public CanvasGroup CanvasGroup
        {
            get
            {
                if (_canvasGroup == null)
                {
                    _canvasGroup = GetComponent<CanvasGroup>();
                }

                return _canvasGroup;
            }
        }

        /// <summary>
        /// このダイアログを閉じるように要求する。
        /// </summary>
        public void Close()
        {
            CloseRequested?.Invoke();
        }

        /// <summary>
        /// View がプールへ返却されるときに呼ばれる。継承先は独自のイベントの解除と表示内容の初期化を行う。
        /// </summary>
        protected virtual void OnReleased()
        {
        }

        internal void SetInputEnabled(bool isEnabled)
        {
            // interactable はボタンの見た目が変わるため、レイキャストのみ切り替える
            CanvasGroup.blocksRaycasts = isEnabled;
        }

        internal void Release()
        {
            CloseRequested = null;
            AnimationTarget.localScale = Vector3.one;
            CanvasGroup.alpha = 1f;
            OnReleased();
        }
    }
}
