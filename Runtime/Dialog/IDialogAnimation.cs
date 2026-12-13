using System.Collections;

namespace UICommonComponents
{
    /// <summary>
    /// ダイアログの開閉アニメーション。
    /// 1つのインスタンスが複数のダイアログで共有されるため、再生ごとの状態はメソッド内に持つこと。
    /// 開くアニメーションは途中で打ち切られ、続けて閉じるアニメーションが再生されることがある。
    /// View は再表示されるため、開くアニメーションでは変化させる値の開始状態を必ず設定すること。
    /// </summary>
    public interface IDialogAnimation
    {
        /// <summary>
        /// 開くアニメーションを再生するコルーチン。
        /// </summary>
        /// <param name="view">対象のダイアログ。</param>
        /// <returns>コルーチン。</returns>
        IEnumerator PlayOpen(DialogViewBase view);

        /// <summary>
        /// 閉じるアニメーションを再生するコルーチン。
        /// </summary>
        /// <param name="view">対象のダイアログ。</param>
        /// <returns>コルーチン。</returns>
        IEnumerator PlayClose(DialogViewBase view);
    }
}
