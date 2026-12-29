using System;
using System.Collections.Generic;

namespace UICommonComponents.Debug
{
    /// <summary>
    /// RecycleScrollView のデモ用コントローラー。データは文字列。セルのクリックで複数選択できる。
    /// 選択はデータインデックスで持つため、別のデータリストに差し替える場合は先に <see cref="ClearSelection"/> を呼ぶこと。
    /// </summary>
    public sealed class RecycleScrollDemoController : RecycleScrollController<string, RecycleScrollDemoCell>
    {
        // セルは使い回されるため、選択状態はセルではなくコントローラーで持つ
        private readonly HashSet<int> _selectedIndices = new HashSet<int>();
        private readonly List<RecycleScrollDemoCell> _foundCells = new List<RecycleScrollDemoCell>();
        private readonly Action<int> _clickHandler;

        /// <summary>
        /// コントローラーを生成する。
        /// </summary>
        /// <param name="view">操作対象の RecycleScrollView。</param>
        public RecycleScrollDemoController(RecycleScrollView view)
            : base(view)
        {
            _clickHandler = index => ToggleSelection(index);
        }

        /// <summary>
        /// 選択中のデータ件数。
        /// </summary>
        public int SelectedCount
        {
            get { return _selectedIndices.Count; }
        }

        /// <summary>
        /// 選択状態を切り替え、該当するセルをデータインデックスで検索して表示を更新する。
        /// </summary>
        /// <param name="dataIndex">データインデックス。範囲外の場合は何もしない。</param>
        /// <returns>更新したセルの数。</returns>
        public int ToggleSelection(int dataIndex)
        {
            if (!TryToggle(dataIndex))
            {
                return 0;
            }

            var count = FindCellsByIndex(dataIndex, _foundCells);
            UpdateFoundCells(dataIndex);
            return count;
        }

        /// <summary>
        /// 選択状態を切り替え、該当するセルをデータで検索して表示を更新する。デモのデータは重複しない前提。
        /// </summary>
        /// <param name="dataIndex">データインデックス。範囲外の場合は何もしない。</param>
        /// <returns>更新したセルの数。</returns>
        public int ToggleSelectionByData(int dataIndex)
        {
            if (!TryToggle(dataIndex))
            {
                return 0;
            }

            var count = FindCellsByData(DataList[dataIndex], _foundCells);
            UpdateFoundCells(dataIndex);
            return count;
        }

        /// <summary>
        /// 選択をすべて解除し、使用中のセルすべての表示を更新する。
        /// </summary>
        public void ClearSelection()
        {
            _selectedIndices.Clear();
            ApplyToCells(UpdateCell);
        }

        /// <summary>
        /// 指定した件数以上のデータインデックスの選択を取り除く。表示は更新しないため、後で Refresh を呼ぶこと。
        /// </summary>
        /// <param name="dataCount">データ件数。</param>
        public void TrimSelection(int dataCount)
        {
            _selectedIndices.RemoveWhere(index => index >= dataCount);
        }

        /// <summary>
        /// セルの内容を更新する。番号とデータ文字列、選択状態をセルに表示する。
        /// </summary>
        /// <param name="cell">更新対象のセル。</param>
        /// <param name="dataIndex">データインデックス。</param>
        /// <param name="data">表示するデータ。</param>
        protected override void UpdateCell(RecycleScrollDemoCell cell, int dataIndex, string data)
        {
            cell.Set(dataIndex, dataIndex + ": " + data, _selectedIndices.Contains(dataIndex), _clickHandler);
        }

        private bool TryToggle(int dataIndex)
        {
            if (DataList == null || dataIndex < 0 || dataIndex >= DataList.Count)
            {
                return false;
            }

            if (!_selectedIndices.Remove(dataIndex))
            {
                _selectedIndices.Add(dataIndex);
            }

            return true;
        }

        private void UpdateFoundCells(int dataIndex)
        {
            foreach (var cell in _foundCells)
            {
                UpdateCell(cell, dataIndex, DataList[dataIndex]);
            }

            // セルは使い回されるため、使い終わったら参照を残さない
            _foundCells.Clear();
        }
    }
}
