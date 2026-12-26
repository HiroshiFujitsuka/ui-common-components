using System;
using System.Threading;
using TMPro;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// Animator で開始と終了を演出するトースト View。
    /// 開始アニメーション、表示時間の待機、終了アニメーションの順に再生する。
    /// </summary>
    /// <remarks>
    /// Animator のステート間に遷移は作らず、このクラスがステートを切り替える。<c>Time.timeScale</c> の影響は受けない。
    /// </remarks>
    [AddComponentMenu("UI Common Components/AnimationToastView")]
    public sealed class AnimationToastView : ToastViewBase
    {
        private const int LayerIndex = 0;

        [SerializeField] private TMP_Text _text;
        [SerializeField] private Animator _animator;
        [SerializeField] private string _showStateName = "Show";
        [SerializeField] private string _hideStateName = "Hide";

        [Tooltip("開始アニメーションの後、終了アニメーションまで表示する秒数")]
        [SerializeField, Min(0f)] private float _duration = 2f;

        private string _defaultText;

        /// <summary>
        /// 表示するメッセージを設定する。<see cref="ToastManager.Show{T}"/> の setup で呼ぶ。
        /// </summary>
        /// <param name="message">表示するメッセージ。</param>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> が null の場合。</exception>
        /// <exception cref="InvalidOperationException">Text が未設定の場合。</exception>
        public void Initialize(string message)
        {
            SetText(message);
        }

        /// <summary>
        /// 表示中の文字列を書き換える。
        /// </summary>
        /// <param name="value">表示する文字列。</param>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> が null の場合。</exception>
        /// <exception cref="InvalidOperationException">Text が未設定の場合。</exception>
        public void SetText(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (_text == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(AnimationToastView)}: Text が設定されていません（GameObject: {gameObject.name}）。");
            }

            _text.text = value;
        }

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">Animator が未設定の場合。</exception>
        public override async Awaitable PlayAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (_animator == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(AnimationToastView)}: Animator が設定されていません（GameObject: {gameObject.name}）。");
            }

            _animator.updateMode = AnimatorUpdateMode.UnscaledTime;

            // カリングで再生が止まると、終了を待ち続けて次のトーストを表示できないため
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            await PlayStateAsync(_showStateName, token);
            await WaitAsync(_duration, token);
            await PlayStateAsync(_hideStateName, token);
        }

        /// <inheritdoc />
        public override void ResetView()
        {
            // setup を指定しない表示で、前回のメッセージが残らないようにする
            if (_text != null && _defaultText != null)
            {
                _text.text = _defaultText;
            }
        }

        private void Awake()
        {
            if (_text != null)
            {
                _defaultText = _text.text;
            }

            // 非表示にするときに、アニメーションで変えた値を戻して再利用できるようにする
            if (_animator != null)
            {
                _animator.writeDefaultValuesOnDisable = true;
            }
        }

        private async Awaitable PlayStateAsync(string stateName, CancellationToken token)
        {
            var stateHash = Animator.StringToHash(stateName);
            if (!_animator.isActiveAndEnabled
                || _animator.runtimeAnimatorController == null
                || !_animator.HasState(LayerIndex, stateHash))
            {
                UnityEngine.Debug.LogError(
                    $"{nameof(AnimationToastView)}: ステート '{stateName}' を再生できません。Animator が有効で、ステートがあることを確認してください（GameObject: {gameObject.name}）。",
                    this);
                return;
            }

            _animator.Play(stateHash, LayerIndex, 0f);

            // 前回の見た目が1フレーム映らないように、すぐに反映する
            _animator.Update(0f);

            while (true)
            {
                await Awaitable.NextFrameAsync(token);

                // 途中で非アクティブにされた場合は、終了しないため打ち切る
                if (!_animator.isActiveAndEnabled)
                {
                    return;
                }

                var state = _animator.GetCurrentAnimatorStateInfo(LayerIndex);
                // IsName は、ステート名だけの指定と "レイヤー名.ステート名" の指定の両方に一致する
                if (!state.IsName(stateName) || state.normalizedTime >= 1f)
                {
                    return;
                }
            }
        }

        private static async Awaitable WaitAsync(float seconds, CancellationToken token)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                await Awaitable.NextFrameAsync(token);

                // ロードなどで固まった直後に、表示時間が一気に減らないようにする
                elapsed += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
            }
        }
    }
}
