using System;
using System.Collections.Generic;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// RecycleScrollView を操作するコントローラー。利用側が継承し、<see cref="UpdateCell"/> を実装する。
    /// </summary>
    /// <typeparam name="TData">表示するデータの型。</typeparam>
    /// <typeparam name="TCell">セルプレハブに付いているコンポーネントの型。</typeparam>
    public abstract class RecycleScrollController<TData, TCell> : IDisposable
        where TCell : Component
    {
        private RecycleScrollView _view;
        private IReadOnlyList<TData> _dataList;
        private TCell[] _cells = Array.Empty<TCell>();
        private readonly Action<int> _snappedHandler;
        private readonly Action _detachHandler;

        /// <summary>
        /// コントローラーを生成し、指定した View に接続する。
        /// 同じ View に接続済みの別コントローラーは切り離される。
        /// </summary>
        /// <param name="view">操作対象の RecycleScrollView。</param>
        /// <exception cref="ArgumentNullException"><paramref name="view"/> が null の場合。</exception>
        /// <exception cref="MissingComponentException">セルプレハブに <typeparamref name="TCell"/> が付いていない場合。</exception>
        /// <exception cref="InvalidOperationException">View の ScrollRect または Content が設定されていない場合。</exception>
        protected RecycleScrollController(RecycleScrollView view)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            // セル生成の途中で失敗しないように、接続する前にプレハブを検査する（プレハブ未設定は View が検出する）
            var prefab = view.CellPrefab;
            if (prefab != null && prefab.GetComponent<TCell>() == null)
            {
                throw new MissingComponentException("[RecycleScrollView] セルプレハブに " + typeof(TCell).Name + " が付いていません。");
            }

            // デリゲートは接続時に1回だけ生成する
            _snappedHandler = HandleSnapped;
            _view = view;
            _detachHandler = Detach;
            view.Attach(new RecycleScrollBinding(CreateCell, BindCell, _detachHandler));
            view.Snapped += _snappedHandler;
        }

        /// <summary>
        /// スナップが完了したときに通知される。引数はスナップした行の先頭データインデックス。
        /// </summary>
        public event Action<int> OnSnapped;

        /// <summary>
        /// 現在表示されている先頭行の先頭データインデックス。表示できるものがない場合は -1。
        /// </summary>
        public int FirstVisibleIndex
        {
            get { return _view != null ? _view.FirstVisibleIndex : -1; }
        }

        /// <summary>
        /// 現在保持しているデータリスト。
        /// </summary>
        protected IReadOnlyList<TData> DataList
        {
            get { return _dataList; }
        }

        /// <summary>
        /// データリストを設定して表示を更新する。リストは参照保持のため、要素を増減・変更した後は <see cref="Refresh"/> を呼ぶこと。
        /// 選択状態の解除など、差し替えのたびに必要な処理がある場合は、派生コントローラーでオーバーライドできる。
        /// </summary>
        /// <param name="dataList">表示するデータリスト。</param>
        public virtual void SetDataList(IReadOnlyList<TData> dataList)
        {
            _dataList = dataList;
            Refresh();
        }

        /// <summary>
        /// データ件数を View に反映し、レイアウトとセル表示を再構築する。
        /// </summary>
        public void Refresh()
        {
            if (_view != null)
            {
                _view.Refresh(_dataList != null ? _dataList.Count : 0);
            }
        }

        /// <summary>
        /// 指定したデータインデックスの行へスクロールする。
        /// </summary>
        /// <param name="index">対象のデータインデックス。</param>
        /// <param name="animated">true の場合は補間アニメーションで移動する。</param>
        public void ScrollToIndex(int index, bool animated)
        {
            if (_view != null)
            {
                _view.ScrollToIndex(index, animated);
            }
        }

        /// <summary>
        /// View から切り離し、データリストとイベント購読を解放する。何度呼んでも安全。
        /// 一度も有効化されていない View を破棄する場合など、View の OnDestroy が呼ばれない場面で使用する。
        /// 既に別のコントローラーが接続されている場合、その接続には影響しない。
        /// </summary>
        public void Dispose()
        {
            if (_view != null)
            {
                _view.Detach(_detachHandler);
            }

            // View が既に破棄・差し替え済みの場合も含め、ここで確実に解放する
            Detach();
        }

        /// <summary>
        /// セルの内容を更新する。
        /// </summary>
        /// <param name="cell">更新対象のセル。</param>
        /// <param name="dataIndex">データインデックス。</param>
        /// <param name="data">表示するデータ。</param>
        protected abstract void UpdateCell(TCell cell, int dataIndex, TData data);

        /// <summary>
        /// 指定したデータインデックスを表示している使用中のセルをすべて取得する。
        /// </summary>
        /// <remarks>
        /// 画面外に保持している予備のセルも対象になる。無限スクロールでは、同じデータインデックスのセルが複数該当することがある。
        /// 取得したセルは別のデータの表示に使い回されるため、保持しないこと。
        /// 選択状態など残したい状態は派生コントローラーかデータ側で持ち、<see cref="UpdateCell"/> でオン・オフの両方を反映すること。
        /// </remarks>
        /// <param name="dataIndex">検索するデータインデックス。</param>
        /// <param name="results">結果を受け取るリスト。クリアしてから該当するセルを追加する。</param>
        /// <returns>該当したセルの数。該当するセルがない場合や、View から切り離された後は 0。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null の場合。</exception>
        protected int FindCellsByIndex(int dataIndex, List<TCell> results)
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();
            for (var i = 0; i < _cells.Length; i++)
            {
                if (TryGetActiveCell(i, out TCell cell, out int cellDataIndex) && cellDataIndex == dataIndex)
                {
                    results.Add(cell);
                }
            }

            return results.Count;
        }

        /// <summary>
        /// 指定したデータを表示している使用中のセルをすべて取得する。
        /// データは <see cref="EqualityComparer{T}.Default"/> で比較し、等しいデータが複数ある場合はそのすべてが該当する。
        /// </summary>
        /// <remarks>
        /// 画面外に保持している予備のセルも対象になる。無限スクロールでは、同じデータインデックスのセルが複数該当することがある。
        /// 取得したセルは別のデータの表示に使い回されるため、保持しないこと。
        /// 選択状態など残したい状態は派生コントローラーかデータ側で持ち、<see cref="UpdateCell"/> でオン・オフの両方を反映すること。
        /// </remarks>
        /// <param name="data">検索するデータ。</param>
        /// <param name="results">結果を受け取るリスト。クリアしてから該当するセルを追加する。</param>
        /// <returns>該当したセルの数。該当するセルがない場合や、View から切り離された後は 0。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="results"/> が null の場合。</exception>
        protected int FindCellsByData(TData data, List<TCell> results)
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();
            var comparer = EqualityComparer<TData>.Default;
            for (var i = 0; i < _cells.Length; i++)
            {
                if (TryGetActiveCell(i, out TCell cell, out int cellDataIndex) && comparer.Equals(_dataList[cellDataIndex], data))
                {
                    results.Add(cell);
                }
            }

            return results.Count;
        }

        /// <summary>
        /// 使用中のセルすべてに処理を実行する。<see cref="UpdateCell"/> をそのまま渡すと、レイアウトを変えずに表示だけを更新できる。
        /// View から切り離された後は何もしない。
        /// </summary>
        /// <remarks>
        /// 画面外に保持している予備のセルも対象になる。無限スクロールでは、同じデータインデックスのセルが複数該当することがある。
        /// 取得したセルは別のデータの表示に使い回されるため、保持しないこと。
        /// 選択状態など残したい状態は派生コントローラーかデータ側で持ち、<see cref="UpdateCell"/> でオン・オフの両方を反映すること。
        /// 処理の中で <see cref="Refresh"/>、<see cref="SetDataList"/>、<see cref="ScrollToIndex"/>、<see cref="Dispose"/> を呼ばないこと。
        /// </remarks>
        /// <param name="action">実行する処理。引数はセル、データインデックス、データ。</param>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> が null の場合。</exception>
        protected void ApplyToCells(Action<TCell, int, TData> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            for (var i = 0; i < _cells.Length; i++)
            {
                if (TryGetActiveCell(i, out TCell cell, out int dataIndex))
                {
                    action(cell, dataIndex, _dataList[dataIndex]);
                }
            }
        }

        private bool TryGetActiveCell(int cellIndex, out TCell cell, out int dataIndex)
        {
            cell = null;
            dataIndex = -1;
            if (_view == null || _dataList == null)
            {
                return false;
            }

            cell = _cells[cellIndex];
            if (cell == null)
            {
                return false;
            }

            // Refresh 前にリストの要素が減っている場合があるため、現在の件数でも確認する
            dataIndex = _view.GetDataIndex(cellIndex);
            return dataIndex >= 0 && dataIndex < _dataList.Count;
        }

        private void CreateCell(int cellIndex, RectTransform cell)
        {
            if (cellIndex >= _cells.Length)
            {
                Array.Resize(ref _cells, Mathf.Max(cellIndex + 1, _cells.Length * 2));
            }

            _cells[cellIndex] = cell.GetComponent<TCell>();
        }

        private void BindCell(int cellIndex, int dataIndex)
        {
            if (_dataList == null || cellIndex >= _cells.Length || dataIndex < 0 || dataIndex >= _dataList.Count)
            {
                return;
            }

            var cell = _cells[cellIndex];
            if (cell == null)
            {
                return;
            }

            UpdateCell(cell, dataIndex, _dataList[dataIndex]);
        }

        private void HandleSnapped(int dataIndex)
        {
            var handler = OnSnapped;
            if (handler != null)
            {
                handler(dataIndex);
            }
        }

        private void Detach()
        {
            if (_view != null)
            {
                _view.Snapped -= _snappedHandler;
            }

            _view = null;
            _dataList = null;
            _cells = Array.Empty<TCell>();
            OnSnapped = null;
        }
    }
}
