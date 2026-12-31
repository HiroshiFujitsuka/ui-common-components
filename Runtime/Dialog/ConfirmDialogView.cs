using System;
using TMPro;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// メッセージと OK・キャンセルボタンを持つ汎用確認ダイアログ。
    /// </summary>
    [AddComponentMenu("UI Common Components/ConfirmDialogView")]
    public sealed class ConfirmDialogView : DialogViewBase
    {
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private TMP_Text _okText;
        [SerializeField] private TMP_Text _cancelText;
        [SerializeField] private ExclusiveButton _okButton;
        [SerializeField] private ExclusiveButton _cancelButton;

        /// <summary>
        /// OK ボタンが押されたときに通知される。通知の後、ダイアログは閉じる。
        /// 通知先は同期処理だけに対応する。async のラムダ式やメソッドは登録しないこと。
        /// </summary>
        public event Action OkClicked;

        /// <summary>
        /// キャンセルボタンが押されたときに通知される。通知の後、ダイアログは閉じる。
        /// 通知先は同期処理だけに対応する。async のラムダ式やメソッドは登録しないこと。
        /// </summary>
        public event Action CancelClicked;

        /// <summary>
        /// 表示する文言を設定する。空文字も指定できる。
        /// </summary>
        /// <param name="message">メッセージ。</param>
        /// <param name="okLabel">OK ボタンの文言。</param>
        /// <param name="cancelLabel">キャンセルボタンの文言。</param>
        /// <exception cref="ArgumentNullException">引数のいずれかが null の場合。</exception>
        public void SetContent(string message, string okLabel, string cancelLabel)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (okLabel == null)
            {
                throw new ArgumentNullException(nameof(okLabel));
            }

            if (cancelLabel == null)
            {
                throw new ArgumentNullException(nameof(cancelLabel));
            }

            _messageText.text = message;
            _okText.text = okLabel;
            _cancelText.text = cancelLabel;
        }

        /// <inheritdoc />
        protected override void OnReleased()
        {
            OkClicked = null;
            CancelClicked = null;
            _messageText.text = string.Empty;
            _okText.text = string.Empty;
            _cancelText.text = string.Empty;
        }

        private void Awake()
        {
            if (_messageText == null
                || _okText == null
                || _cancelText == null
                || _okButton == null
                || _cancelButton == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(ConfirmDialogView)}: Message Text、Ok Text、Cancel Text、Ok Button、Cancel Button をすべて設定してください（GameObject: {gameObject.name}）。");
            }

            _okButton.AddListener(HandleOkClicked);
            _cancelButton.AddListener(HandleCancelClicked);
        }

        private void HandleOkClicked()
        {
            NotifyAndClose(OkClicked);
        }

        private void HandleCancelClicked()
        {
            NotifyAndClose(CancelClicked);
        }

        private void NotifyAndClose(Action notification)
        {
            // 選択中のボタンへの決定入力（Enter キーなど）は、レイキャストを止めても届くため無視する
            if (!IsInputEnabled)
            {
                return;
            }

            CloseAfter(notification);
        }
    }
}
