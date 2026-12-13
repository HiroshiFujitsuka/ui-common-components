using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// 複数のボタンを持つダイアログの確認用 View。実行ボタンと閉じるボタンを持つ。
    /// </summary>
    [AddComponentMenu("UI Common Components/DialogDemoView")]
    public sealed class DialogDemoView : DialogViewBase
    {
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private TMP_Text _actionText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private Button _cancelButton;

        /// <summary>
        /// 実行ボタンが押されたときに通知される。ダイアログは閉じない。
        /// </summary>
        public event Action ActionClicked;

        /// <summary>
        /// 表示内容を設定する。
        /// </summary>
        /// <param name="message">メッセージ。</param>
        /// <param name="actionLabel">実行ボタンの文言。</param>
        public void SetContent(string message, string actionLabel)
        {
            _messageText.text = message;
            _actionText.text = actionLabel;
        }

        /// <inheritdoc />
        protected override void OnReleased()
        {
            ActionClicked = null;
        }

        private void Awake()
        {
            _actionButton.onClick.AddListener(() => ActionClicked?.Invoke());
            _cancelButton.onClick.AddListener(Close);
        }
    }
}
