namespace UICommonComponents.Debug
{
    /// <summary>
    /// RecycleScrollView のデモ用コントローラー。データは文字列。
    /// </summary>
    public sealed class RecycleScrollDemoController : RecycleScrollController<string, RecycleScrollDemoCell>
    {
        /// <summary>
        /// コントローラーを生成する。
        /// </summary>
        /// <param name="view">操作対象の RecycleScrollView。</param>
        public RecycleScrollDemoController(RecycleScrollView view)
            : base(view)
        {
        }

        /// <summary>
        /// セルの内容を更新する。番号とデータ文字列をセルに表示する。
        /// </summary>
        /// <param name="cell">更新対象のセル。</param>
        /// <param name="dataIndex">データインデックス。</param>
        /// <param name="data">表示するデータ。</param>
        protected override void UpdateCell(RecycleScrollDemoCell cell, int dataIndex, string data)
        {
            cell.Set(dataIndex, dataIndex + ": " + data);
        }
    }
}
