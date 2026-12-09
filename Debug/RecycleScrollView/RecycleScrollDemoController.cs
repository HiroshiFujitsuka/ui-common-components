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

        /// <inheritdoc />
        protected override void UpdateCell(RecycleScrollDemoCell cell, int dataIndex, string data)
        {
            cell.Set(dataIndex, dataIndex + ": " + data);
        }
    }
}
