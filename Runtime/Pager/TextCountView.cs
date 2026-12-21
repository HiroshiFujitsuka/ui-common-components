using System;
using TMPro;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// 現在ページと総ページ数をテキストで表示する。現在ページは 1 始まりで表示する。
    /// </summary>
    /// <remarks>
    /// ページを選択する操作はないため、<see cref="PageCountViewBase.OnSelectIndex"/> は発火しない。
    /// </remarks>
    [AddComponentMenu("UI Common Components/TextCountView")]
    [DisallowMultipleComponent]
    public sealed class TextCountView : PageCountViewBase
    {
        [SerializeField] private TMP_Text _currentText;
        [SerializeField] private TMP_Text _totalText;

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">総ページ数用のテキストが未設定の場合。</exception>
        public override void SetPageCount(int pageCount)
        {
            SetNumber(_totalText, pageCount);
        }

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">現在ページ用のテキストが未設定の場合。</exception>
        public override void SetCurrentIndex(int index)
        {
            SetNumber(_currentText, index + 1);
        }

        private void SetNumber(TMP_Text text, int number)
        {
            if (text == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(TextCountView)}: TMP_Text が設定されていません（GameObject: {gameObject.name}）。");
            }

            text.text = number.ToString();
        }
    }
}
