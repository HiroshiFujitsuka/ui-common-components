namespace UICommonComponents
{
    /// <summary>
    /// RecycleScrollView のスクロール方向。
    /// </summary>
    public enum RecycleScrollDirection
    {
        /// <summary>縦スクロール。</summary>
        Vertical,

        /// <summary>横スクロール。</summary>
        Horizontal,
    }

    /// <summary>
    /// RecycleScrollView のループモード。
    /// </summary>
    public enum RecycleScrollLoopMode
    {
        /// <summary>有限スクロール。</summary>
        Finite,

        /// <summary>無限スクロール（データインデックスの剰余で循環する。列数 1 のときのみ選択可能）。</summary>
        Infinite,
    }

    /// <summary>
    /// 有限スクロール時の末端の挙動。
    /// </summary>
    public enum RecycleScrollEdgeBehavior
    {
        /// <summary>末端で止まる。</summary>
        Clamp,

        /// <summary>末端で引っ張れて、離すと弾性で戻る。</summary>
        Elastic,
    }

    /// <summary>
    /// スナップおよび ScrollToIndex で行を揃える位置。
    /// </summary>
    public enum RecycleScrollAlignment
    {
        /// <summary>ビューポートの先頭（縦なら上、横なら左）に揃える。</summary>
        Top,

        /// <summary>ビューポートの中央に揃える。</summary>
        Center,

        /// <summary>ビューポートの末尾（縦なら下、横なら右）に揃える。</summary>
        Bottom,
    }
}
