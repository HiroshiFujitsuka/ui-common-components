using System;
using System.Collections;
using System.Threading;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// ダイアログ1件の開閉を管理する。利用側には <see cref="IDialogHandle"/> としてのみ公開し、
    /// 表示順は <see cref="DialogStack"/> が決める。
    /// </summary>
    internal sealed class DialogController : IDialogHandle
    {
        private readonly DialogStack _stack;
        private readonly IDialogAnimation _animation;
        private Action<DialogViewBase> _releaseView;

        /// <summary>
        /// View の閉じる要求を受け取るコントローラーを生成する。
        /// </summary>
        /// <param name="stack">表示順を管理するスタック。</param>
        /// <param name="view">表示する View。</param>
        /// <param name="scope">ダイアログのスコープ。</param>
        /// <param name="animation">開閉アニメーション。</param>
        /// <param name="releaseView">閉じ終わった View を返却する処理。</param>
        public DialogController(
            DialogStack stack,
            DialogViewBase view,
            DialogScope scope,
            IDialogAnimation animation,
            Action<DialogViewBase> releaseView)
        {
            _stack = stack;
            View = view;
            Scope = scope;
            _animation = animation;
            _releaseView = releaseView;
            view.CloseRequested += Close;
        }

        /// <inheritdoc />
        public event Action Closed;

        /// <summary>
        /// 管理している View。閉じ終わった後は null。
        /// </summary>
        public DialogViewBase View { get; private set; }

        /// <summary>
        /// ダイアログのスコープ。
        /// </summary>
        public DialogScope Scope { get; }

        /// <summary>
        /// 閉じることが要求された場合は true。閉じる演出中も含む。
        /// </summary>
        public bool IsCloseRequested { get; private set; }

        /// <inheritdoc />
        public bool IsClosed { get; private set; }

        object IEnumerator.Current
        {
            get { return null; }
        }

        /// <inheritdoc />
        public void Close()
        {
            if (!IsCloseRequested)
            {
                _stack.Close(this);
            }
        }

        /// <summary>
        /// 演出なしで閉じ、View を返却する。
        /// </summary>
        public void CloseImmediately()
        {
            _stack.CloseImmediately(this);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Close();
        }

        bool IEnumerator.MoveNext()
        {
            return !IsClosed;
        }

        void IEnumerator.Reset()
        {
        }

        /// <inheritdoc />
        public async Awaitable WaitForCloseAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsClosed)
            {
                return;
            }

            var source = new AwaitableCompletionSource();
            Action handler = () => source.TrySetResult();
            Closed += handler;
            try
            {
                using (cancellationToken.Register(() => source.TrySetCanceled()))
                {
                    await source.Awaitable;
                }
            }
            finally
            {
                Closed -= handler;
            }
        }

        /// <summary>
        /// 閉じることが要求された状態にする。
        /// </summary>
        public void MarkCloseRequested()
        {
            IsCloseRequested = true;
        }

        /// <summary>
        /// View を表示して入力を止め、開くアニメーションを返す。
        /// </summary>
        /// <returns>開くアニメーション。作成に失敗した場合は null。</returns>
        public IEnumerator Show()
        {
            View.gameObject.SetActive(true);
            View.SetInputEnabled(false);
            try
            {
                return _animation.PlayOpen(View);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                RecoverFromOpenFailure();
                return null;
            }
        }

        /// <summary>
        /// 開くアニメーションが失敗した場合に、ダイアログが見えて操作できる状態にする。
        /// </summary>
        public void RecoverFromOpenFailure()
        {
            View.ResetAppearance();
        }

        /// <summary>
        /// 開くアニメーションの後に、入力を有効にする。
        /// </summary>
        public void CompleteShow()
        {
            View.SetInputEnabled(true);
        }

        /// <summary>
        /// 入力を止めて、閉じるアニメーションを返す。
        /// </summary>
        /// <returns>閉じるアニメーション。作成に失敗した場合は null。</returns>
        public IEnumerator Hide()
        {
            View.SetInputEnabled(false);
            try
            {
                return _animation.PlayClose(View);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return null;
            }
        }

        /// <summary>
        /// 閉じるアニメーションの後に、View を非表示にする。
        /// </summary>
        public void CompleteHide()
        {
            if (View != null)
            {
                View.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// View をプールへ返却し、閉じ終わったことを通知する。
        /// </summary>
        public void Finish()
        {
            if (IsClosed)
            {
                return;
            }

            IsClosed = true;
            var view = View;
            var releaseView = _releaseView;
            var closed = Closed;
            View = null;
            _releaseView = null;
            Closed = null;

            // 利用側の例外で、表示の切り替えや他の通知先（WaitForCloseAsync を含む）が止まらないようにする
            try
            {
                releaseView(view);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
            }

            if (closed == null)
            {
                return;
            }

            foreach (Action handler in closed.GetInvocationList())
            {
                try
                {
                    handler();
                }
                catch (Exception exception)
                {
                    UnityEngine.Debug.LogException(exception);
                }
            }
        }
    }
}
