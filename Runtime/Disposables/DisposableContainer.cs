using System;
using System.Collections.Generic;

namespace UICommonComponents
{
    /// <summary>
    /// 複数の <see cref="IDisposable"/> をまとめて破棄する。
    /// </summary>
    public sealed class DisposableContainer : IDisposable
    {
        private readonly List<IDisposable> _list = new List<IDisposable>();
        private bool _isDisposed;

        /// <summary>
        /// 破棄の対象を追加する。破棄済みの場合は、すぐに対象を破棄する。
        /// </summary>
        /// <param name="disposable">追加する対象。</param>
        public void Add(IDisposable disposable)
        {
            if (disposable == null)
            {
                throw new ArgumentNullException(nameof(disposable));
            }

            if (_isDisposed)
            {
                disposable.Dispose();
                return;
            }

            _list.Add(disposable);
        }

        /// <summary>
        /// 対象を一覧から外す。対象は破棄しない。
        /// </summary>
        /// <param name="disposable">外す対象。</param>
        public void Remove(IDisposable disposable)
        {
            _list.Remove(disposable);
        }

        /// <summary>
        /// 追加されたすべての対象を、追加の新しい順に破棄する。
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            // Dispose 中の Remove に備えてコピーしてから処理する
            var targets = _list.ToArray();
            _list.Clear();
            for (var i = targets.Length - 1; i >= 0; i--)
            {
                var target = targets[i];

                // 破棄済みの Unity オブジェクトも null として扱う
                if (target == null || (target is UnityEngine.Object unityObject && unityObject == null))
                {
                    continue;
                }

                target.Dispose();
            }
        }
    }
}
