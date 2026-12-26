using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// バッジを表示するだけの View。
    /// </summary>
    [AddComponentMenu("UI Common Components/BadgeView")]
    [DisallowMultipleComponent]
    public sealed class BadgeView : BadgeViewBase
    {
        /// <summary>
        /// バッジを表示する。
        /// </summary>
        /// <exception cref="InvalidOperationException">表示の切り替えに必要な参照の設定に不備がある場合。</exception>
        public void Show()
        {
            SetCount(1);
        }

        /// <summary>
        /// バッジを非表示にする。
        /// </summary>
        /// <exception cref="InvalidOperationException">表示の切り替えに必要な参照の設定に不備がある場合。</exception>
        public void Hide()
        {
            SetCount(0);
        }
    }
}
