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
        /// </summary>
        /// <param name="dataList">表示するデータリスト。</param>
        public void SetDataList(IReadOnlyList<TData> dataList)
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
