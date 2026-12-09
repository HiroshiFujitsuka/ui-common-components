using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// RecycleScrollView のデモ用セル。番号とラベルを表示する。
    /// </summary>
    public sealed class RecycleScrollDemoCell : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Image _background;

        /// <summary>
        /// セルの表示内容を設定する。
        /// </summary>
        /// <param name="dataIndex">データインデックス。</param>
        /// <param name="text">表示する文字列。</param>
        public void Set(int dataIndex, string text)
        {
            if (_label != null)
            {
                _label.text = text;
            }

            if (_background != null)
            {
                _background.color = (dataIndex % 2) == 0
                    ? new Color(0.85f, 0.9f, 1f, 1f)
                    : new Color(0.95f, 0.95f, 0.85f, 1f);
            }
        }
    }
}
