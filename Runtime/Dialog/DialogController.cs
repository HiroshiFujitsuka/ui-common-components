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

        public event Action Closed;

        public DialogViewBase View { get; private set; }

        public DialogScope Scope { get; }

        public bool IsCloseRequested { get; private set; }

        public bool IsClosed { get; private set; }

        object IEnumerator.Current
        {
            get { return null; }
        }

        public void Close()
        {
            if (!IsCloseRequested)
            {
                _stack.Close(this);
            }
        }

        public void CloseImmediately()
        {
            _stack.CloseImmediately(this);
        }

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

        public void MarkCloseRequested()
        {
            IsCloseRequested = true;
        }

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

        public void CompleteShow()
        {
            View.SetInputEnabled(true);
        }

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
