using System.Collections;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// ダイアログの開閉アニメーション。
    /// 1つのインスタンスが複数のダイアログで共有されるため、再生ごとの状態はメソッド内に持つこと。
    /// 開くアニメーションは途中で打ち切られ、続けて閉じるアニメーションが再生されることがある。
    /// </summary>
    public interface IDialogAnimation
    {
        /// <summary>
        /// 開くアニメーションを再生するコルーチン。
        /// </summary>
        /// <param name="target">アニメーション対象。</param>
        /// <returns>コルーチン。</returns>
        IEnumerator PlayOpen(RectTransform target);

        /// <summary>
        /// 閉じるアニメーションを再生するコルーチン。
        /// </summary>
        /// <param name="target">アニメーション対象。</param>
        /// <returns>コルーチン。</returns>
        IEnumerator PlayClose(RectTransform target);
    }
}
