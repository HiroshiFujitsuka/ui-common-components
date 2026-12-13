namespace UICommonComponents
{
    /// <summary>
    /// ダイアログの生存範囲と表示優先度。
    /// </summary>
    public enum DialogScope
    {
        /// <summary>画面遷移時に破棄するダイアログ。</summary>
        Scene,

        /// <summary>画面遷移しても破棄しないダイアログ。<see cref="Scene"/> より前面に表示する。</summary>
        Global,
    }
}
