using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// RecycleScrollView がコントローラーと連携するためのデリゲート集合。
    /// View はコントローラーの型を知らず、このバインディング経由でのみ通知する。
    /// </summary>
    internal readonly struct RecycleScrollBinding
    {
        /// <summary>セル生成直後に1回だけ呼ばれる（cellIndex, セルの RectTransform）。バインディング接続時には、既に生成済みのプール内の全セルについても改めて呼ばれる。</summary>
        internal readonly Action<int, RectTransform> OnCellCreated;

        /// <summary>セルの内容更新を要求する（cellIndex, dataIndex）。</summary>
        internal readonly Action<int, int> OnBindCell;

        /// <summary>View から切り離されるとき（別バインディングによる差し替え、または View 破棄）に呼ばれる。</summary>
        internal readonly Action OnDetached;

        /// <summary>
        /// バインディングを生成する。
        /// </summary>
        internal RecycleScrollBinding(Action<int, RectTransform> onCellCreated, Action<int, int> onBindCell, Action onDetached)
        {
            OnCellCreated = onCellCreated;
            OnBindCell = onBindCell;
            OnDetached = onDetached;
        }
    }
}
