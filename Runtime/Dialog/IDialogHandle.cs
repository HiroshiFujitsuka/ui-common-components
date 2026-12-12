using System;
using System.Collections;
using System.Threading;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// 生成したダイアログ1件を操作するためのハンドル。
    /// コルーチンで <c>yield return handle;</c> とすると、閉じ終わるまで待機する。
    /// <see cref="IDisposable.Dispose"/> は <see cref="Close"/> と同じ動作をする。
    /// </summary>
    public interface IDialogHandle : IEnumerator, IDisposable
    {
        /// <summary>
        /// 閉じ終わったときに1回だけ通知される。閉じ終わった後に購読しても通知されない。
        /// </summary>
        event Action Closed;

        /// <summary>
        /// 閉じる演出が終わり、View をプールへ返却した場合は true。
        /// </summary>
        bool IsClosed { get; }

        /// <summary>
        /// ダイアログを閉じる。表示中なら閉じる演出の後に、非表示ならすぐに View を返却する。
        /// 2回目以降の呼び出しは何もしない。
        /// </summary>
        void Close();

        /// <summary>
        /// 閉じ終わるまで待機する。
        /// </summary>
        /// <param name="cancellationToken">待機を中断するトークン。ダイアログは閉じない。</param>
        /// <returns>待機を表す Awaitable。</returns>
        Awaitable WaitForCloseAsync(CancellationToken cancellationToken = default);
    }
}
