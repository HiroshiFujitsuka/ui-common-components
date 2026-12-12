# ui-common-components
Unity用の汎用UIスクリプト集

## コンポーネント一覧

| コンポーネント | 場所 | 概要 |
| --- | --- | --- |
| RecycleScrollView | `Runtime/RecycleScrollView/` | セルを再利用して大量データを表示するスクロール（リスト／グリッド、有限／無限、スナップ対応） |
| Dialog | `Runtime/Dialog/` | ダイアログの生成・プール・表示順管理と、汎用メッセージダイアログ |
| DisposableContainer | `Runtime/Disposables/` | 複数の `IDisposable` をまとめて破棄する |

## Dialog

最前面の1件だけを表示するダイアログ機能。背面にはタップ防止用オブジェクト（半透明の黒）を1つ置く。

### セットアップ

#### DialogStack（アプリで1つ）
常駐させるシングルトンシーンに、次の構成を配置する。シーンには `EventSystem` も置く。

```
DialogCanvas          Canvas / CanvasScaler / GraphicRaycaster / DialogStack
├ SceneDialogRoot     RectTransform（画面全体）
│ └ DialogBlocker     Image（半透明の黒、画面全体、非アクティブでよい）
└ GlobalDialogRoot    RectTransform（画面全体）
```

| DialogStack の項目 | 内容 |
| --- | --- |
| Scene Root | `DialogScope.Scene` のダイアログを配置する親 |
| Global Root | `DialogScope.Global` のダイアログを配置する親 |
| Blocker | タップ防止用オブジェクト。表示中のダイアログと同じ親へ移動する |

- すべて必須。未設定がある場合はエラーを出し、`DialogStack.Instance` は null のままになる。
- Global Root は Scene Root より手前に描画されるように配置する。間にフェードなどを挟む場合は、`Global Root > フェード > Scene Root` の順にする（Canvas を分ける場合は、それぞれに `GraphicRaycaster` が必要）。
- `DialogStack` は `DontDestroyOnLoad` を行わない。常駐させる場合は、配置するシーンを常駐させる。

- 他の UI より手前に表示されるように、Canvas の `Sort Order` を大きくする（テストシーンは 1000）。
- 2つ目以降の `DialogStack` は警告を出して破棄する。
- `DialogStack` のオブジェクトは非アクティブにしない。

#### ダイアログのプレハブ
1. ルートは画面全体に広がる `RectTransform` とし、`DialogViewBase` の継承コンポーネントを付ける。
2. `Animation Target` に、拡大縮小する子オブジェクト（ウィンドウ）を設定する。未設定の場合はルートが対象。

開閉アニメーションは `IDialogAnimation` を各プロジェクトで実装する（下の「開閉アニメーション」を参照）。

`MessageDialogView` を使う場合は `Message Text`（TMP）と `Ok Button` も設定する。製品用のプレハブは各プロジェクトで用意する（`Debug/Dialog/MessageDialog.prefab` は確認用）。

### 使い方
```csharp
// DialogStack をシーンに配置しておく。ビルダーは内部で DialogStack.Instance を使う
var messageBuilder = new DialogBuilder<MessageDialogView>(messagePrefab, new MyDialogAnimation()); // IDialogAnimation の実装

IDialogHandle handle = messageBuilder.Build(DialogScope.Scene, view =>
{
    view.SetMessage("保存しました");
    view.OkClicked += () => { };
});

yield return handle;                    // コルーチンで閉じるまで待つ
await handle.WaitForCloseAsync(token);  // async で閉じるまで待つ
handle.Close();                         // コードから閉じる（Dispose() も同じ）

DialogStack.Instance.CloseAll(DialogScope.Scene); // 画面遷移時に呼ぶ
```

### 独自のダイアログ
```csharp
public sealed class ItemCountDialogView : DialogViewBase
{
    [SerializeField] private Button _useButton;
    [SerializeField] private Button _cancelButton;

    public event Action UseClicked;

    protected override void OnReleased()
    {
        UseClicked = null; // View は再利用されるため、必ず解除する
    }

    private void Awake()
    {
        _useButton.onClick.AddListener(() => UseClicked?.Invoke());
        _cancelButton.onClick.AddListener(Close);
    }
}
```

ボタンのイベントを通知してから閉じる場合は、`Close()` を続けて呼ばず、`CloseAfter(UseClicked)` を使う（通知先で View が再利用されても、次のダイアログを閉じない）。

複数のダイアログをまとめて閉じる場合は `DisposableContainer` にハンドルを追加し、`Dispose()` する。

```csharp
var flow = new DisposableContainer();
flow.Add(countBuilder.Build(DialogScope.Scene, count =>
    count.UseClicked += () =>
        flow.Add(confirmBuilder.Build(DialogScope.Scene, confirm =>
            confirm.OkClicked += flow.Dispose))));
```

### 開閉アニメーション
ゲームに合わせて `IDialogAnimation` を実装する。引数の `DialogViewBase` から、`AnimationTarget` と `CanvasGroup`（alpha）を操作できる。

```csharp
public sealed class FadeDialogAnimation : IDialogAnimation
{
    public IEnumerator PlayOpen(DialogViewBase view) => Fade(view.CanvasGroup, 0f, 1f);

    public IEnumerator PlayClose(DialogViewBase view) => Fade(view.CanvasGroup, view.CanvasGroup.alpha, 0f);

    private static IEnumerator Fade(CanvasGroup group, float from, float to)
    {
        for (var elapsed = 0f; elapsed < 0.2f; elapsed += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, elapsed / 0.2f);
            yield return null;
        }

        group.alpha = to;
    }
}
```

- 開くアニメーションは途中で打ち切られることがある。また View は再表示されるため、開くアニメーションでは開始状態を必ず設定する。
- スケールを使う実装例は `Debug/Dialog/ScaleDialogAnimation.cs`（Debug アセンブリのため、リリースビルドには含まれない）。

### 仕様
- 表示順は `DialogScope.Global` が `DialogScope.Scene` より前。同じスコープでは後から追加したものが前。
- 背面になったダイアログは非表示になり、状態を保ったまま待つ。前面に戻ると開くアニメーションを再生する。
- シーンを切り替えてもダイアログは自動では閉じない。`CloseAll(DialogScope.Scene)` を呼ぶこと。
- View はビルダーがプールする。閉じた後に View の参照を保持しないこと。
- `builder.Dispose()` と `DialogStack` の破棄では、対象のダイアログを演出なしで閉じる。
- `Build` は `DialogStack` の `Awake` より後に呼ぶ。配置されていない場合は `InvalidOperationException` になる。
- Android の戻るボタンと、キーボード・ゲームパッドのフォーカス制御には対応していない。
- 動作確認は `Debug/Dialog/DialogTest.unity` を再生する。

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
