# ui-common-components
Unity用の汎用UIスクリプト集

## コンポーネント一覧

| コンポーネント | 場所 | 概要 |
| --- | --- | --- |
| RecycleScrollView | `Runtime/RecycleScrollView/` | セルを再利用して大量データを表示するスクロール（リスト／グリッド、有限／無限、スナップ対応） |

## RecycleScrollView

既存の `ScrollRect` と組み合わせて使う、セル再利用型スクロールコンポーネント。操作はコントローラー経由で行う。

### セットアップ
1. `ScrollRect`（Viewport / Content 付き）の GameObject に `UI Common Components/RecycleScrollView` を追加する。
2. `Cell Prefab` に `RectTransform` のセルプレハブを設定する（アンカーは点アンカー。サイズはプレハブから取得）。
3. Content にレイアウトグループや ContentSizeFitter は付けない（アンカー/ピボット/サイズは View が上書きする）。

### 使い方
```csharp
public sealed class MyCell : MonoBehaviour { public TMP_Text Label; }

public sealed class MyController : RecycleScrollController<string, MyCell>
{
    public MyController(RecycleScrollView view) : base(view) { }

    protected override void UpdateCell(MyCell cell, int dataIndex, string data)
    {
        cell.Label.text = data;
    }
}

var controller = new MyController(view);
controller.OnSnapped += index => { };
controller.SetDataList(list);        // リストは参照保持。内容変更後は Refresh()
controller.ScrollToIndex(50, true);  // true でアニメーション
```

### Inspector 設定
- Direction: Vertical / Horizontal
- Column Count: 1 でリスト、2 以上でグリッド（2 以上では Loop Mode は Finite 固定）
- Spacing / Padding: セル間・外周の余白
- Extra Rows: 画面外に保持する余分な行数（先頭側・末尾側それぞれ）
- Loop Mode: Finite / Infinite（データインデックスの剰余で循環。初期化時に確定し、実行中は切り替え不可）
- Edge Behavior: Clamp / Elastic（有限スクロール時）
- Snap: Enabled / Alignment（Top・Center・Bottom、行単位）/ Velocity Threshold / Duration
- Scroll To Duration: `ScrollToIndex` アニメーション時間（Alignment は ScrollToIndex にも適用）

### 補足
- 表示セルにデータが収まる場合は、有限・無限ともスクロールしない。
- 無限スクロールの巻き戻し時は ScrollRect の速度・ドラッグ基準位置を補正している。
- 動作確認用に `Debug/RecycleScrollView/` に Debugger とデモ用 Controller / Cell がある。
