using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UICommonComponents
{
    /// <summary>
    /// ダイアログの表示順を管理し、最前面の1件だけを表示するシングルトン。
    /// ダイアログ用の Canvas（またはその子）に付けて、シーンに1つだけ配置する。シーン上に EventSystem が必要。
    /// このオブジェクトは非アクティブにしないこと。
    /// </summary>
    [AddComponentMenu("UI Common Components/DialogStack")]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class DialogStack : MonoBehaviour
    {
        private const int ExecutionOrder = -100;
        private const float BlockerAlpha = 0.5f;

        [SerializeField] private RectTransform _dialogRoot;
        [SerializeField] private RectTransform _blocker;
        [SerializeField] private bool _dontDestroyOnLoad = true;

        private readonly List<DialogController> _sceneDialogs = new List<DialogController>();
        private readonly List<DialogController> _globalDialogs = new List<DialogController>();
        private DialogController _shown;
        private bool _isTransitioning;
        private int _generation;
        private bool _isDestroyed;

        /// <summary>
        /// シーンに配置されたインスタンス。配置されていない場合や破棄された後は null。
        /// </summary>
        public static DialogStack Instance { get; private set; }

        /// <summary>
        /// スタックにあるダイアログの件数。閉じる演出中のものは含まない。
        /// </summary>
        public int Count
        {
            get { return _sceneDialogs.Count + _globalDialogs.Count; }
        }

        internal Transform Root
        {
            get { return _dialogRoot; }
        }

        private DialogController Front
        {
            get
            {
                if (_globalDialogs.Count > 0)
                {
                    return _globalDialogs[_globalDialogs.Count - 1];
                }

                return _sceneDialogs.Count > 0 ? _sceneDialogs[_sceneDialogs.Count - 1] : null;
            }
        }

        /// <summary>
        /// 指定したスコープのダイアログをすべて閉じる。画面遷移時は <see cref="DialogScope.Scene"/> を指定する。
        /// </summary>
        /// <param name="scope">閉じるスコープ。</param>
        public void CloseAll(DialogScope scope)
        {
            var dialogs = GetDialogs(scope).ToArray();
            for (var i = dialogs.Length - 1; i >= 0; i--)
            {
                dialogs[i].Close();
            }
        }

        /// <summary>
        /// すべてのダイアログを閉じる。
        /// </summary>
        public void CloseAll()
        {
            // 背面になるシーンダイアログを先に閉じ、切り替え表示を防ぐ
            CloseAll(DialogScope.Scene);
            CloseAll(DialogScope.Global);
        }

        internal void Open(DialogController dialog)
        {
            GetDialogs(dialog.Scope).Add(dialog);
            StartTransition();
        }

        internal void Close(DialogController dialog)
        {
            dialog.MarkCloseRequested();
            GetDialogs(dialog.Scope).Remove(dialog);

            // 表示中のダイアログは、閉じる演出の後に返却する
            if (dialog != _shown)
            {
                dialog.Finish();
            }

            StartTransition();
        }

        internal void CloseImmediately(DialogController dialog)
        {
            dialog.MarkCloseRequested();
            GetDialogs(dialog.Scope).Remove(dialog);
            if (dialog == _shown)
            {
                _generation++;
                _isTransitioning = false;
                _shown = null;
            }

            dialog.Finish();
            StartTransition();
        }

        private void Awake()
        {
            if (Instance != null)
            {
                UnityEngine.Debug.LogWarning("DialogStack が複数配置されたため、後から生成されたものを破棄します。", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (_dialogRoot == null)
            {
                _dialogRoot = (RectTransform)transform;
            }

            if (_blocker == null)
            {
                _blocker = CreateBlocker(_dialogRoot);
            }

            _blocker.gameObject.SetActive(false);

            if (_dontDestroyOnLoad)
            {
                // DontDestroyOnLoad はルートのオブジェクトにのみ適用できる
                DontDestroyOnLoad(transform.root.gameObject);
            }
        }

        private void OnDestroy()
        {
            // Closed の通知先から新しいダイアログが追加されないように、先に参照を外す
            if (Instance == this)
            {
                Instance = null;
            }

            _isDestroyed = true;
            _generation++;

            var dialogs = new List<DialogController>(_sceneDialogs);
            dialogs.AddRange(_globalDialogs);
            if (_shown != null && _shown.IsCloseRequested)
            {
                dialogs.Add(_shown);
            }

            _sceneDialogs.Clear();
            _globalDialogs.Clear();
            _shown = null;

            // 待機が残り続けないように、残りのダイアログは閉じ終えた扱いにする
            foreach (var dialog in dialogs)
            {
                dialog.MarkCloseRequested();
                dialog.Finish();
            }
        }

        private static RectTransform CreateBlocker(Transform parent)
        {
            var gameObject = new GameObject("DialogBlocker", typeof(RectTransform), typeof(Image));

            var rectTransform = (RectTransform)gameObject.transform;
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            gameObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, BlockerAlpha);
            return rectTransform;
        }

        private static bool Step(IEnumerator animation)
        {
            try
            {
                return animation.MoveNext();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return false;
            }
        }

        private List<DialogController> GetDialogs(DialogScope scope)
        {
            return scope == DialogScope.Global ? _globalDialogs : _sceneDialogs;
        }

        private void StartTransition()
        {
            // 実行中の場合は、ループ内で最新の状態が反映される
            if (!_isDestroyed && !_isTransitioning)
            {
                StartCoroutine(Transition(_generation));
            }
        }

        private IEnumerator Transition(int generation)
        {
            _isTransitioning = true;

            // generation が変わった場合は、破棄や即時クローズで打ち切られている
            while (generation == _generation)
            {
                var front = Front;
                if (_shown == front)
                {
                    break;
                }

                if (_shown != null)
                {
                    var hiding = _shown;
                    var close = hiding.Hide();
                    while (generation == _generation && Step(close))
                    {
                        yield return close.Current;
                    }

                    if (generation != _generation)
                    {
                        yield break;
                    }

                    _shown = null;
                    hiding.CompleteHide();
                    if (hiding.IsCloseRequested)
                    {
                        hiding.Finish();
                    }

                    continue;
                }

                // タップ防止用オブジェクトを、表示するダイアログの直後ろに置く
                _shown = front;
                _blocker.gameObject.SetActive(true);
                _blocker.SetAsLastSibling();
                front.View.transform.SetAsLastSibling();

                var open = front.Show();
                while (generation == _generation && front == Front && Step(open))
                {
                    yield return open.Current;
                }

                if (generation != _generation)
                {
                    yield break;
                }

                // 開く途中で前面が変わった場合は、次の周回で閉じる
                if (front == Front)
                {
                    front.CompleteShow();
                }
            }

            if (generation == _generation)
            {
                _isTransitioning = false;
                if (_shown == null)
                {
                    _blocker.gameObject.SetActive(false);
                }
            }
        }
    }
}
