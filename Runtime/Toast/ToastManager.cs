using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace UICommonComponents
{
    /// <summary>
    /// トーストの表示要求を受け付け、登録順に1件ずつ表示する。
    /// シーンに配置し、シーンのスクリプトから参照する。
    /// </summary>
    /// <remarks>
    /// View はプレハブごとにプールする。このコンポーネントを破棄すると再生を中断し、表示中の View はプールへ返却しない。
    /// View は Container の子のため、Container と一緒に破棄される。
    /// </remarks>
    [AddComponentMenu("UI Common Components/ToastManager")]
    public class ToastManager : MonoBehaviour
    {
        [Tooltip("トーストの View を生成する親")]
        [SerializeField] private RectTransform _container;

        private readonly Queue<Request> _requests = new Queue<Request>();
        private readonly Dictionary<ToastViewBase, ObjectPool<ToastViewBase>> _pools =
            new Dictionary<ToastViewBase, ObjectPool<ToastViewBase>>();

        private bool _isPlaying;

        /// <summary>
        /// トーストの表示を登録する。表示中のトーストがある場合は、登録順に後で表示する。
        /// </summary>
        /// <typeparam name="T">View の型。</typeparam>
        /// <param name="prefab">表示するプレハブ。</param>
        /// <param name="setup">表示の直前に View を設定する処理。表示中のトーストがない場合は、この呼び出しの中で実行する。</param>
        /// <exception cref="ArgumentNullException"><paramref name="prefab"/> が null の場合。</exception>
        /// <exception cref="InvalidOperationException">Container が未設定の場合、またはこのコンポーネントが破棄されている場合。</exception>
        public void Show<T>(T prefab, Action<T> setup = null)
            where T : ToastViewBase
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            if (this == null)
            {
                throw new InvalidOperationException("破棄された ToastManager は使用できません。");
            }

            ValidateContainer();

            Action<ToastViewBase> configure = null;
            if (setup != null)
            {
                configure = view => setup((T)view);
            }

            _requests.Enqueue(new Request(prefab, configure));

            if (!_isPlaying)
            {
                // 例外は PlayRequestAsync で1件ずつ処理するため、待機しない
                _ = PlayQueueAsync();
            }
        }

        /// <summary>
        /// 設定を検証する。
        /// </summary>
        /// <exception cref="InvalidOperationException">Container が未設定の場合。</exception>
        protected virtual void Awake()
        {
            ValidateContainer();
        }

        /// <summary>
        /// 待っている表示要求を破棄する。
        /// </summary>
        protected virtual void OnDestroy()
        {
            _requests.Clear();
        }

        private void ValidateContainer()
        {
            if (_container == null)
            {
                throw new InvalidOperationException(
                    $"{GetType().Name}: Container が設定されていません（GameObject: {gameObject.name}）。");
            }
        }

        private async Awaitable PlayQueueAsync()
        {
            var token = destroyCancellationToken;
            _isPlaying = true;
            try
            {
                while (_requests.Count > 0 && !token.IsCancellationRequested)
                {
                    await PlayRequestAsync(_requests.Dequeue());
                }
            }
            finally
            {
                _isPlaying = false;
            }
        }

        private async Awaitable PlayRequestAsync(Request request)
        {
            var token = destroyCancellationToken;
            ObjectPool<ToastViewBase> pool = null;
            ToastViewBase view = null;
            try
            {
                pool = GetPool(request.Prefab);

                // プールで待っている間に破棄された View は使わない
                do
                {
                    view = pool.Get();
                }
                while (view == null);

                view.gameObject.SetActive(true);
                view.transform.SetAsLastSibling();
                request.Configure?.Invoke(view);
                await view.PlayAsync(token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
            }

            // 破棄された場合は、View がシーンと一緒に破棄されるため返却しない
            if (token.IsCancellationRequested || view == null)
            {
                return;
            }

            try
            {
                pool.Release(view);
            }
            catch (Exception exception)
            {
                // 初期化できなかった View は、表示が残らないように破棄する
                UnityEngine.Debug.LogException(exception);
                Destroy(view.gameObject);
            }
        }

        private ObjectPool<ToastViewBase> GetPool(ToastViewBase prefab)
        {
            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = new ObjectPool<ToastViewBase>(
                    () => Instantiate(prefab, _container, false),
                    actionOnRelease: ReleaseView);
                _pools.Add(prefab, pool);
            }

            return pool;
        }

        private static void ReleaseView(ToastViewBase view)
        {
            view.ResetView();
            view.gameObject.SetActive(false);
        }

        private readonly struct Request
        {
            public Request(ToastViewBase prefab, Action<ToastViewBase> configure)
            {
                Prefab = prefab;
                Configure = configure;
            }

            public ToastViewBase Prefab { get; }

            public Action<ToastViewBase> Configure { get; }
        }
    }
}
