using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// ダイアログの表示順を管理し、最前面の1件だけを表示するシングルトン。
    /// シーンに1つだけ配置し、スコープごとの生成先とタップ防止用オブジェクトを設定する。シーン上に EventSystem が必要。
    /// このオブジェクトは非アクティブにしないこと。
    /// </summary>
    [AddComponentMenu("UI Common Components/DialogStack")]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class DialogStack : MonoBehaviour
    {
        private const int ExecutionOrder = -100;

        [SerializeField] private RectTransform _sceneRoot;
        [SerializeField] private RectTransform _globalRoot;
        [SerializeField] private RectTransform _blocker;

        private readonly List<DialogController> _sceneDialogs = new List<DialogController>();
        private readonly List<DialogController> _globalDialogs = new List<DialogController>();
        private DialogController _shown;
        private object _transition; // 実行中の表示切り替えの識別子。停止中は null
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
            Close(GetDialogs(scope).ToArray());
        }

        /// <summary>
        /// すべてのダイアログを閉じる。
        /// </summary>
        public void CloseAll()
        {
            var dialogs = new List<DialogController>(_sceneDialogs);
            dialogs.AddRange(_globalDialogs);
            Close(dialogs.ToArray());
        }

        internal void Attach(DialogViewBase view, DialogScope scope)
        {
            var root = scope == DialogScope.Global ? _globalRoot : _sceneRoot;
            view.transform.SetParent(root, false);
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
                _transition = null;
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

            if (_sceneRoot == null || _globalRoot == null || _blocker == null)
            {
                UnityEngine.Debug.LogError("DialogStack の Scene Root、Global Root、Blocker をすべて設定してください。", this);
                return;
            }

            Instance = this;
            _blocker.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            // Closed の通知先から新しいダイアログが追加されないように、先に参照を外す
            if (Instance == this)
            {
                Instance = null;
            }

            _isDestroyed = true;
            _transition = null;

            // Blocker はこのオブジェクトの外に置けるため、残らないように非表示にする
            if (_blocker != null)
            {
                _blocker.gameObject.SetActive(false);
            }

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

        private void Close(DialogController[] dialogs)
        {
            // 表示中のダイアログを最後に閉じ、閉じる対象が一瞬表示されるのを防ぐ
            var shown = _shown;
            for (var i = dialogs.Length - 1; i >= 0; i--)
            {
                if (dialogs[i] != shown)
                {
                    dialogs[i].Close();
                }
            }

            if (shown != null && Array.IndexOf(dialogs, shown) >= 0)
            {
                shown.Close();
            }
        }

        private List<DialogController> GetDialogs(DialogScope scope)
        {
            return scope == DialogScope.Global ? _globalDialogs : _sceneDialogs;
        }

        private void StartTransition()
        {
            // 実行中の場合は、ループ内で最新の状態が反映される
            if (!_isDestroyed && _transition == null)
            {
                _transition = new object();
                StartCoroutine(Transition(_transition));
            }
        }

        private IEnumerator Transition(object transition)
        {
            // _transition が変わった場合は、破棄や即時クローズで打ち切られている
            while (transition == _transition)
            {
                var front = Front;
                if (_shown == front)
                {
                    break;
                }

                if (_shown != null)
                {
                    var hiding = _shown;
                    var close = new AnimationPlayer(hiding.Hide());
                    while (transition == _transition && close.Step())
                    {
                        yield return close.Current;
                    }

                    if (transition != _transition)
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
                _blocker.SetParent(front.View.transform.parent, false);
                _blocker.gameObject.SetActive(true);
                _blocker.SetAsLastSibling();
                front.View.transform.SetAsLastSibling();

                var open = new AnimationPlayer(front.Show());
                while (transition == _transition && front == Front && open.Step())
                {
                    yield return open.Current;
                }

                if (transition != _transition)
                {
                    yield break;
                }

                if (open.IsFailed)
                {
                    front.RecoverFromOpenFailure();
                }

                // 開く途中で前面が変わった場合は、次の周回で閉じる
                if (front == Front)
                {
                    front.CompleteShow();
                }
            }

            if (transition == _transition)
            {
                _transition = null;
                if (_shown == null)
                {
                    _blocker.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// アニメーションを1フレームずつ進める。入れ子の <see cref="IEnumerator"/> もここで実行し、例外を捕捉する。
        /// Unity に任せると、入れ子で例外が発生したときに表示の切り替えが再開されないため。
        /// </summary>
        private sealed class AnimationPlayer
        {
            private readonly Stack<IEnumerator> _routines = new Stack<IEnumerator>();

            /// <summary>
            /// 再生するアニメーションを指定して生成する。
            /// </summary>
            /// <param name="animation">再生するコルーチン。null の場合は何も再生しない。</param>
            public AnimationPlayer(IEnumerator animation)
            {
                if (animation != null)
                {
                    _routines.Push(animation);
                }
            }

            /// <summary>
            /// 直前の <see cref="Step"/> で得た、待機する対象。
            /// </summary>
            public object Current { get; private set; }

            /// <summary>
            /// 再生中に例外が発生した場合は true。
            /// </summary>
            public bool IsFailed { get; private set; }

            /// <summary>
            /// アニメーションを次の待機まで進める。
            /// </summary>
            /// <returns>待機する対象がある場合は true。終了または失敗した場合は false。</returns>
            public bool Step()
            {
                try
                {
                    while (_routines.Count > 0)
                    {
                        var routine = _routines.Peek();
                        if (!routine.MoveNext())
                        {
                            _routines.Pop();
                        }
                        else if (routine.Current is IEnumerator nested)
                        {
                            _routines.Push(nested);
                        }
                        else
                        {
                            Current = routine.Current;
                            return true;
                        }
                    }
                }
                catch (Exception exception)
                {
                    UnityEngine.Debug.LogException(exception);
                    IsFailed = true;
                }

                return false;
            }
        }
    }
}
