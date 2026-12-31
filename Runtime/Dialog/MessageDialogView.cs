using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UICommonComponents
{
    /// <summary>
    /// テキストと OK ボタンだけを持つ汎用メッセージダイアログ。
    /// </summary>
    [AddComponentMenu("UI Common Components/MessageDialogView")]
    public sealed class MessageDialogView : DialogViewBase
    {
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private Button _okButton;

        /// <summary>
        /// OK ボタンが押されたときに通知される。通知の後、ダイアログは閉じる。
        /// </summary>
        public event Action OkClicked;

        /// <summary>
        /// 表示するメッセージを設定する。
        /// </summary>
        /// <param name="message">メッセージ。</param>
        public void SetMessage(string message)
        {
            _messageText.text = message;
        }

        /// <inheritdoc />
        protected override void OnReleased()
        {
            OkClicked = null;
            _messageText.text = string.Empty;
        }

        private void Awake()
        {
            _okButton.onClick.AddListener(HandleOkClicked);
        }

        private void HandleOkClicked()
        {
            // 選択中のボタンへの決定入力（Enter キーなど）は、レイキャストを止めても届くため無視する
            if (!IsInputEnabled)
            {
                return;
            }

            CloseAfter(OkClicked);
        }
    }
}
