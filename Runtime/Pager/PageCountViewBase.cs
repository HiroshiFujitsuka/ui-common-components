using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// ページ数と現在位置を表示する View のベースクラス。<see cref="PageView"/> から利用する。
    /// </summary>
    /// <remarks>
    /// 状態の管理と範囲の検証は <see cref="PageView"/> が行う。
    /// <see cref="PageView"/> は <see cref="SetPageCount"/> を呼んだ後、必ず <see cref="SetCurrentIndex"/> も呼ぶ。
    /// どちらも <see cref="PageView"/> や派生クラスの Awake より前に呼ばれることがある。
    /// </remarks>
    [AddComponentMenu("UI Common Components/PageCountViewBase")]
    public abstract class PageCountViewBase : MonoBehaviour
    {
        /// <summary>
        /// ユーザーがページを選択したときに、選択した index（0 始まり）を通知する。
        /// </summary>
        public event Action<int> OnSelectIndex;

        /// <summary>
        /// 総ページ数を表示に反映する。この後に必ず <see cref="SetCurrentIndex"/> が呼ばれる。
        /// </summary>
        /// <param name="pageCount">総ページ数。1 以上。</param>
        public abstract void SetPageCount(int pageCount);

        /// <summary>
        /// 現在位置を表示に反映する。
        /// </summary>
        /// <param name="index">現在の index（0 始まり）。</param>
        public abstract void SetCurrentIndex(int index);

        /// <summary>
        /// <see cref="OnSelectIndex"/> を発火する。
        /// </summary>
        /// <param name="index">選択された index（0 始まり）。</param>
        protected void NotifySelectIndex(int index)
        {
            OnSelectIndex?.Invoke(index);
        }
    }
}
