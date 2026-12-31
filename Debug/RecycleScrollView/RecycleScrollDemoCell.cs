using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// RecycleScrollView のデモ用セル。番号とラベル、選択状態を表示し、クリックを通知する。
    /// </summary>
    public sealed class RecycleScrollDemoCell : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Image _background;

        private int _dataIndex = -1;
        private Action<int> _clickHandler;

        /// <summary>
        /// 選択表示になっているか。
        /// </summary>
        public bool IsSelected { get; private set; }

        /// <summary>
        /// セルの表示内容を設定する。
        /// </summary>
        /// <param name="dataIndex">データインデックス。</param>
        /// <param name="text">表示する文字列。</param>
        /// <param name="isSelected">選択表示にする場合は true。</param>
        /// <param name="clickHandler">クリックの通知先。引数はデータインデックス。</param>
        public void Set(int dataIndex, string text, bool isSelected, Action<int> clickHandler)
        {
            _dataIndex = dataIndex;
            _clickHandler = clickHandler;
            IsSelected = isSelected;

            if (_label != null)
            {
                _label.text = text;
            }

            if (_background != null)
            {
                if (isSelected)
                {
                    _background.color = new Color(1f, 0.6f, 0.2f, 1f);
                }
                else
                {
                    _background.color = (dataIndex % 2) == 0
                        ? new Color(0.85f, 0.9f, 1f, 1f)
                        : new Color(0.95f, 0.95f, 0.85f, 1f);
                }
            }
        }

        /// <summary>
        /// クリックされたときに呼ばれる。ドラッグでスクロールした場合は通知しない。
        /// </summary>
        /// <param name="eventData">ポインターイベント。</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging)
            {
                _clickHandler?.Invoke(_dataIndex);
            }
        }
    }
}
