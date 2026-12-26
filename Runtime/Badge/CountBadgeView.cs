using System;
using TMPro;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// バッジと件数を表示する View。件数が上限を超えた場合は「99+」の形式で表示する。
    /// </summary>
    [AddComponentMenu("UI Common Components/CountBadgeView")]
    [DisallowMultipleComponent]
    public sealed class CountBadgeView : BadgeViewBase
    {
        [SerializeField] private TMP_Text _countText;

        [Tooltip("この値を超えると「99+」形式で表示する")]
        [SerializeField, Min(1)] private int _maxCount = 99;

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">件数用のテキストが未設定の場合。</exception>
        protected override void OnCountApplied(int count)
        {
            if (_countText == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(CountBadgeView)}: TMP_Text が設定されていません（GameObject: {gameObject.name}）。");
            }

            if (count > _maxCount)
            {
                _countText.SetText("{0}+", _maxCount);
            }
            else
            {
                _countText.SetText("{0}", count);
            }
        }
    }
}
