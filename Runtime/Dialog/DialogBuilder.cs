using System;
using System.Collections.Generic;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace UICommonComponents
{
    /// <summary>
    /// ダイアログを生成して <see cref="DialogStack.Instance"/> に開く。View はプールして再利用する。
    /// </summary>
    /// <typeparam name="TView">ダイアログ View の型。</typeparam>
    public sealed class DialogBuilder<TView> : IDisposable
        where TView : DialogViewBase
    {
        private readonly TView _prefab;
        private readonly IDialogAnimation _animation;
        private readonly ObjectPool<TView> _pool;
        private readonly List<DialogController> _dialogs = new List<DialogController>();
        private bool _isDisposed;

        /// <summary>
        /// ビルダーを生成する。
        /// </summary>
        /// <param name="prefab">ダイアログ View のプレハブ。</param>
        /// <param name="animation">開閉アニメーション。</param>
        public DialogBuilder(TView prefab, IDialogAnimation animation)
        {
            _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            _animation = animation ?? throw new ArgumentNullException(nameof(animation));
            _pool = new ObjectPool<TView>(CreateView, actionOnDestroy: DestroyView);
        }

        /// <summary>
        /// ダイアログを生成してスタックに追加する。前面になる場合は開くアニメーションを実行する。
        /// </summary>
        /// <param name="scope">ダイアログのスコープ。</param>
        /// <param name="setup">表示内容やイベントを設定する関数。表示前に1回だけ呼ばれる。</param>
        /// <returns>生成したダイアログのハンドル。</returns>
        public IDialogHandle Build(DialogScope scope, Action<TView> setup = null)
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(DialogBuilder<TView>));
            }

            var stack = DialogStack.Instance;
            if (stack == null)
            {
                throw new InvalidOperationException("DialogStack がシーンに配置されていません。");
            }

            var view = _pool.Get();

            // スタックと一緒に破棄された View は捨てる
            while (view == null)
            {
                view = _pool.Get();
            }

            view.transform.SetParent(stack.Root, false);

            DialogController dialog = null;
            dialog = new DialogController(stack, view, scope, _animation, released =>
            {
                _dialogs.Remove(dialog);
                ReleaseView((TView)released);
            });
            _dialogs.Add(dialog);

            try
            {
                setup?.Invoke(view);
            }
            catch
            {
                dialog.CloseImmediately();
                throw;
            }

            // setup 内で閉じられた場合は開かない
            if (!dialog.IsCloseRequested)
            {
                stack.Open(dialog);
            }

            return dialog;
        }

        /// <summary>
        /// このビルダーのダイアログを演出なしで閉じ、プールした View を破棄する。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            foreach (var dialog in _dialogs.ToArray())
            {
                dialog.CloseImmediately();
            }

            _pool.Clear();
        }

        private static void DestroyView(TView view)
        {
            // スタックの破棄で先に破棄されている場合がある
            if (view != null)
            {
                Object.Destroy(view.gameObject);
            }
        }

        private TView CreateView()
        {
            // Awake を setup より先に実行するため、生成してから非表示にする
            var view = Object.Instantiate(_prefab, DialogStack.Instance.Root, false);
            view.gameObject.SetActive(false);
            return view;
        }

        private void ReleaseView(TView view)
        {
            if (view == null)
            {
                return;
            }

            view.gameObject.SetActive(false);
            view.Release();

            if (_isDisposed)
            {
                DestroyView(view);
            }
            else
            {
                _pool.Release(view);
            }
        }
    }
}
