using System.Threading;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// 全トースト View のベースクラス。プレハブのルートに継承先を付ける。
    /// View はプールで再利用されるため、表示が終わった後に参照を保持しないこと。
    /// </summary>
    [AddComponentMenu("UI Common Components/ToastViewBase")]
    [RequireComponent(typeof(RectTransform))]
    public abstract class ToastViewBase : MonoBehaviour
    {
        /// <summary>
        /// トーストを表示する。戻り値の完了が、表示終了の通知になる。
        /// </summary>
        /// <param name="token">再生を中断するトークン。</param>
        /// <returns>表示が終わるまでの待機を表す Awaitable。</returns>
        public abstract Awaitable PlayAsync(CancellationToken token);

        /// <summary>
        /// View がプールへ返却されるときに呼ばれる。継承先は表示内容などを初期化する。
        /// </summary>
        public virtual void ResetView()
        {
        }
    }
}
