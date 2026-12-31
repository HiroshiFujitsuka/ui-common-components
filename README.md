# ui-common-components
Unity用の汎用UIスクリプト集

## コンポーネント一覧

| コンポーネント | 場所 | 概要 |
| --- | --- | --- |
| RecycleScrollView | `Runtime/RecycleScrollView/` | セルを再利用して大量データを表示するスクロール（リスト／グリッド、有限／無限、スナップ対応） |
| Dialog | `Runtime/Dialog/` | ダイアログの生成・プール・表示順管理と、汎用のメッセージダイアログ・確認ダイアログ |
| DisposableContainer | `Runtime/Disposables/` | 複数の `IDisposable` をまとめて破棄する |
| ButtonLocker | `Runtime/ButtonLocker/` | ボタンの排他制御（共有ロック `ButtonLocker`、排他ボタン `ExclusiveButton`、長押しボタン `LongPressButton`） |
| Pager | `Runtime/Pager/` | ページ数と現在位置の管理（`PageView`）と、ポインター表示・テキスト表示 |
| Toast | `Runtime/Toast/` | 登録順に1件ずつ表示するトースト（`ToastManager`） |
| Badge | `Runtime/Badge/` | 件数に応じて表示を切り替えるバッジ（表示のみの `BadgeView`、件数を表示する `CountBadgeView`） |

## ButtonLocker

`ButtonLocker` はボタンで共有する排他ロック。処理の実行中と、完了後 `LockSeconds` 秒が経過するまでロックする。`ExclusiveButton` は、`Button` のクリックにこのロックを追加する排他ボタン。

この機能に別のボタンを追加する場合は、`ButtonLocker.TryLock()` が true のときだけ処理し、`finally` で `ButtonLocker.Unlock()` を呼ぶ（どちらも `Runtime` アセンブリ内だけで使える）。

### セットアップ
`Button` を持つ GameObject に `UI Common Components/ExclusiveButton` を追加する（`Button` の参照は自動で設定される）。処理は `ExclusiveButton` の `On Click ()`、または `AddListener` で登録する。`Button` の `On Click ()` に直接設定した処理はロックされない。

### 使い方
```csharp
// Boot 処理で、必要な場合だけ変更する（全ボタン共通、既定値は 0.2 秒）
ButtonLocker.LockSeconds = 0.3f;

button.AddListener(PlayClickSe); // 何件でも追加でき、追加した順に呼ばれる
button.AddListener(OnOk);
button.RemoveListener(OnOk);     // 指定した通知先だけを解除する
```

### 仕様
- ロック中のクリックは無視する。現在の状態は `ButtonLocker.IsLocked` で確認できる。
- 通知先が未登録でも、受け付けたクリックはロックを開始する。
- 通知先は、Inspector の設定、`AddListener` で追加した順に呼ばれる。同じ通知先を2回追加すると2回呼ばれる。
- 経過時間は `Time.unscaledTime` で測るため、`timeScale = 0` でも解除される。
- 通知先は同期処理だけに対応する。`async` のラムダ式やメソッドは、最初の `await` でロックが解除されるため登録しない。
- 通知先で例外が出た場合、後の通知先は呼ばれない。ロックは解除し、例外は Unity がログに出す。
- `LockSeconds` に 0 未満、NaN、無限大を設定すると `ArgumentOutOfRangeException`、`AddListener` と `RemoveListener` に null を渡すと `ArgumentNullException` になる。
- 実行時の `AddComponent` には対応していない。
- 動作確認は `Debug/ButtonLocker/ButtonLockerTest.unity` を再生する。ロック秒数は `ButtonLockerDebugger` の Inspector の `Lock Seconds` で調整できる。

### LongPressButton
`Button` を持つ GameObject に `UI Common Components/LongPressButton` を追加する（`ExclusiveButton` は付けない）。長押しが始まるまでの秒数は、ボタンごとに Inspector の `Long Press Seconds` で設定する（既定値は 0.5 秒）。

```csharp
button.AddListener(OnOk);                        // クリック（ExclusiveButton と同じ動作）
button.AddLongPressStartedListener(ShowDetail);  // 長押しの開始
button.AddLongPressEndedListener(HideDetail);    // 長押しの終了
```

- 長押しは、開始する時点でロックされていなければ始まり、終わるまで全ボタンをロックする。終了後は `LockSeconds` 秒が経過すると解除される。
- 長押しは、離す、ボタンの外へ出る、非アクティブ化や破棄、アプリがフォーカスを失う、のいずれかで終わる。
- 長押しの秒数を超えて押した場合は、ロック中で長押しが始まらなくても、途中でボタンの外へ出ても、クリックを通知しない。
- 押した後に `Button` が無効になった場合は、長押しを始めない。
- 開始の通知先の中で長押しが終わる条件を満たした場合は、開始の通知がすべて終わってから終了を通知する。
- 長押しで表示するものがボタンを覆うと、ボタンの外へ出た扱いになる。覆う場合は Raycast Target を外す。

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

- すべて必須。未設定がある場合は `InvalidOperationException` になり、`DialogStack.Instance` は null のままになる。
- Global Root は Scene Root より手前に描画されるように配置する。間にフェードなどを挟む場合は、`Global Root > フェード > Scene Root` の順にする（Canvas を分ける場合は、それぞれに `GraphicRaycaster` が必要）。
- `DialogStack` は `DontDestroyOnLoad` を行わない。常駐させる場合は、配置するシーンを常駐させる。

- 他の UI より手前に表示されるように、Canvas の `Sort Order` を大きくする（テストシーンは 1000）。
- 2つ目以降の `DialogStack` は破棄し、`InvalidOperationException` をスローする。
- `DialogStack` のオブジェクトは非アクティブにしない。

#### ダイアログのプレハブ
1. ルートは画面全体に広がる `RectTransform` とし、`DialogViewBase` の継承コンポーネントを付ける。
2. `Animation Target` に、拡大縮小する子オブジェクト（ウィンドウ）を設定する。未設定の場合はルートが対象。

開閉アニメーションは `IDialogAnimation` を各プロジェクトで実装する（下の「開閉アニメーション」を参照）。

`MessageDialogView` を使う場合は `Message Text`（TMP）と `Ok Button` も設定する。製品用のプレハブは各プロジェクトで用意する（`Debug/Dialog/MessageDialog.prefab` は確認用）。`MessageDialogView` は `sealed` のため継承できない。表示や動作を変える場合は、`DialogViewBase` を継承した独自の View を作る（下の「独自のダイアログ」を参照）。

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

### 確認ダイアログ（ConfirmDialogView）
メッセージと OK・キャンセルボタンを持つ汎用の確認ダイアログ。プレハブのルートに `UI Common Components/ConfirmDialogView` を付け、次の項目を設定する。

| ConfirmDialogView の項目 | 内容 |
| --- | --- |
| Animation Target | 拡大縮小する子オブジェクト（任意。未設定の場合はルート） |
| Message Text | メッセージ（TMP） |
| Ok Text | OK ボタンの文言（TMP） |
| Cancel Text | キャンセルボタンの文言（TMP） |
| Ok Button | OK ボタン（`ExclusiveButton`） |
| Cancel Button | キャンセルボタン（`ExclusiveButton`） |

`Animation Target` 以外はすべて必須。未設定がある場合は `InvalidOperationException` になる。

```csharp
var confirmBuilder = new DialogBuilder<ConfirmDialogView>(confirmPrefab, new MyDialogAnimation());

IDialogHandle handle = confirmBuilder.Build(DialogScope.Scene, view =>
{
    view.SetContent("データを削除しますか？", "削除する", "やめる");
    view.OkClicked += DeleteData;
    view.CancelClicked += PlayCancelSe;
});
handle.Closed += OnDialogClosed;
```

| 閉じ方 | `OkClicked` | `CancelClicked` | `IDialogHandle.Closed` |
| --- | --- | --- | --- |
| OK ボタン | 届く | - | 届く |
| キャンセルボタン | - | 届く | 届く |
| `handle.Close()`、`CloseAll` など、コードから閉じる | - | - | 届く |

- `OkClicked` と `CancelClicked` は、ボタンを押した時点（閉じる前）に届く。`Closed` は、閉じるアニメーションが終わり、View を返却した後に届く。
- ボタンを押すと、通知先が未登録でも閉じる。通知先で例外が出た場合は閉じない。背景のタップでは閉じない。
- 開閉のアニメーション中にボタンが押されても、`OkClicked` と `CancelClicked` は通知しない（選択中のボタンに届く Enter キーなども含む）。`ExclusiveButton` や `Button` の `On Click ()` に別に登録した処理は止めない。
- `OkClicked` と `CancelClicked` には、`async` のラムダ式やメソッドを登録しない。最初の `await` で完了したとみなされ、処理の途中でダイアログが閉じる。
- `SetContent` の3つの引数に既定値はない。null は `ArgumentNullException` になる。空文字は指定できる。
- 渡された文字列を表示するだけなので、翻訳した文字列を渡す。表示中の言語の切り替えには追従しない。
- 3つのテキストには、Localization のコンポーネント（`LocalizeStringEvent` など）を付けない。`SetContent` で設定した文言が上書きされる。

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
- `MessageDialogView` は、開閉のアニメーション中に OK ボタンが押されても `OkClicked` を通知しない（選択中のボタンに届く Enter キーなども含む）。`Button` の `On Click ()` に別に登録した処理は止めない。
- Android の戻るボタンと、キーボード・ゲームパッドのフォーカス制御には対応していない。
- 動作確認は `Debug/Dialog/DialogTest.unity` を再生する。

## Pager

`PageView` がページ数と現在位置を管理し、表示は `PageCountViewBase` の継承コンポーネント（`PointerCountView` または `TextCountView`）に任せる。現在位置は 0 始まりの index で扱い、有効範囲は `0 <= index < PageCount`。

### セットアップ
1. ページャーのルートに `UI Common Components/PageView` を追加する。
2. 表示を1つ用意し、`Count View` に設定する（必須）。
3. 必要に応じて、`Next Button` と `Previous Button` に `ExclusiveButton` を設定する（片方だけ、両方なしも可）。
4. 末尾と先頭をつなぐ場合は、`Is Loop` を有効にする（既定値は無効）。

#### ポインター表示
- `UI Common Components/PointerCountView` を追加し、`Pointer Prefab` と `Pointer Parent`（ポインターの生成先）を設定する。どちらも必須。
- `Pointer Parent` には LayoutGroup（`HorizontalLayoutGroup` など）を付ける。`PointerCountView` と同じ GameObject も指定できる。
- ポインターのプレハブは、ルートに `UI Common Components/PointerView` を追加し、次の3つを設定する。製品用のプレハブは各プロジェクトで用意する（`Debug/Pager/DemoPointer.prefab` は確認用）。

| PointerView の項目 | 内容 |
| --- | --- |
| Selected Root | 選択状態で表示するオブジェクト |
| Unselected Root | 非選択状態で表示するオブジェクト |
| Button | `ExclusiveButton`（Unselected Root の中に置く） |

#### テキスト表示
`UI Common Components/TextCountView` を追加し、`Current Text`（現在ページ）と `Total Text`（総ページ数）に別々の `TMP_Text` を設定する。

### 使い方
```csharp
pageView.OnIndexChanged += _ => ShowPage(pageView.CurrentIndex); // 表示には常に最新の値を使う

pageView.SetPageCount(5);    // 総ページ数（1 以上）
pageView.SetCurrentIndex(2); // 0 始まり
ShowPage(pageView.CurrentIndex); // 値が変わらない場合は通知されないため、初期表示は自分で呼ぶ

pageView.IsLoop = true;      // 末尾と先頭をつなぐ
pageView.OnNext();           // ボタン以外の入力（スワイプなど）からも呼べる
pageView.OnPrevious();
```

### 仕様
- 初期値は 1 ページ、index 0。`SetPageCount` と `SetCurrentIndex` は、`PageView` の `Awake` より前でも呼べる。
- `OnIndexChanged` は、操作元（ボタン、ポインター、コード、ページ数を減らしたときの丸め）に関係なく、値が変わったときだけ、状態と表示の更新後に通知する。初期表示では通知しない。
- `OnIndexChanged` の通知先の中で index を変えると、後の通知先には新しい値、古い値の順に届く。最新の値は `CurrentIndex` で確認する。
- `OnIndexChanged` の通知先で例外が出ると、後の通知先には届かない。通知は同期処理で、例外の分離や再通知はしない。
- `PointerCountView` が一度もアクティブになっていない間は、状態を更新して通知しても、ポインターの生成と選択の表示は最初のアクティブ化まで行わない。
- ページ数を減らして現在位置が範囲外になる場合は、末尾に丸める。
- `OnNext` と `OnPrevious` は、端では何もしない。`IsLoop` が有効な場合は反対の端へ移動し、値が変われば通知する。
- `IsLoop` が影響するのは `OnNext`、`OnPrevious`、ボタンの表示だけ。`SetCurrentIndex` の範囲外は、ループ中でも例外になる。
- `IsLoop` が有効で2ページ以上ある場合は、両方のボタンを常に表示する。1ページの場合は非表示にする。
- 次（前）のページがない場合は、`Next Button`（`Previous Button`）の GameObject を非アクティブにする。
- 表示に表れる 1 始まりの番号は `TextCountView` だけで、コード上の index はすべて 0 始まり。
- ポインターは、ページ数を減らしても破棄せず非アクティブにし、再利用する。位置は `Pointer Parent` の LayoutGroup が決める。`PointerCountView` を破棄すると、生成したポインターも破棄する。`PointerCountView` の `Awake` より前に設定した場合、ポインターは `Awake` で生成する。
- `SetPageCount` に 1 未満、`SetCurrentIndex` に範囲外を渡すと `ArgumentOutOfRangeException` になる。
- `Count View` が未設定の場合は `Awake` で `InvalidOperationException` になる。表示側の参照（プレハブ、テキストなど）の未設定も `InvalidOperationException` になる。
- 表示の更新で例外が出た場合、状態は更新済みのまま `OnIndexChanged` は通知されず、後から再通知もしない。設定の不備を直してから再生し直す。
- 独自の表示は `PageCountViewBase` を継承して作る。`SetPageCount` の後には必ず `SetCurrentIndex` が呼ばれ、どちらも `Awake` より前に呼ばれることがある。ページの選択は `NotifySelectIndex` で通知する。
- ポインターの省略表示、切り替えアニメーション、1ページのときに全体を隠す機能、複数の表示の併用には対応していない。
- 動作確認は `Debug/Pager/PagerTest.unity` を再生する。上からポインター表示、テキスト表示、ボタン未設定の3つがあり、各 `PagerDebugger` の Inspector の `Page Count` と `Index` でページ数と位置を変更できる。

## Toast

表示の要求を登録順に1件ずつ表示するトースト機能。

### セットアップ

#### ToastManager
`UI Common Components/ToastManager` を配置し、`Container`（View を生成する `RectTransform`）を設定する（必須）。表示位置と描画順は、Container と Canvas で調整する。

- シングルトンではない。シーンで使う場合は各シーンに配置し、`[SerializeField]` などで参照する。
- 複数のシーンで使う場合は、破棄しないシーンにも配置し、下の「常駐させて使う」のようにゲーム側のクラスから参照する。
- 複数の `ToastManager` の表示が重ならないようにするのは、ゲーム側で行う。

#### トーストのプレハブ
1. ルートの `RectTransform` に `UI Common Components/AnimationToastView` を追加し、`Animator` を付ける。
2. Animator Controller に開始と終了の2つのステートを作る。ステート間の遷移は作らない。クリップの `Loop Time` は無効にする。ステートと Animator の `Speed` は 0 より大きくする（再生が終わらず、後の要求が表示されなくなる）。
3. 次の項目を設定する。製品用のプレハブは各プロジェクトで用意する（`Debug/Toast/DemoToast.prefab` は確認用）。

| AnimationToastView の項目 | 内容 |
| --- | --- |
| Text | メッセージを表示する `TMP_Text` |
| Animator | 開始と終了を再生する `Animator` |
| Show State Name / Hide State Name | ステート名（初期値は `Show` / `Hide`） |
| Duration | 開始アニメーションの後、終了アニメーションまでの秒数（初期値は 2） |

- トーストがタップを遮らないように、`Raycast Target` を外す。

### 使い方
```csharp
[SerializeField] private ToastManager _toastManager;
[SerializeField] private AnimationToastView _toastPrefab;

_toastManager.Show(_toastPrefab, view => view.Initialize("保存しました"));
```

### 常駐させて使う
少数のプレハブを複数のシーンで使い回す場合は、プレハブをまとめるクラスをゲーム側に作り、`ToastManager` と一緒に破棄しないシーンに置く。

```csharp
[DefaultExecutionOrder(-100)] // 他のコンポーネントの Awake より先に Instance を設定する
public sealed class GameToast : MonoBehaviour
{
    [SerializeField] private ToastManager _manager;
    [SerializeField] private AnimationToastView _messagePrefab;

    public static GameToast Instance { get; private set; }

    public void Show(string message)
    {
        _manager.Show(_messagePrefab, view => view.Initialize(message));
    }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
```

- プレハブは、破棄しないシーン側から参照する。`setup` では、シーン内のオブジェクトを参照しない（表示する前にシーンが破棄されることがある）。
- `ToastManager` は `DontDestroyOnLoad` を行わない。常駐させる場合は、配置するシーンを常駐させる。
- シーンの遷移中も、待たずに表示する。

### 独自の View
`ToastViewBase` を継承する。`PlayAsync` の完了が表示終了の通知になる。

```csharp
public sealed class SimpleToastView : ToastViewBase
{
    public override async Awaitable PlayAsync(CancellationToken token)
    {
        // timeScale が 0 でも終わるように、unscaledDeltaTime で待つ
        for (var elapsed = 0f; elapsed < 1f; elapsed += Time.unscaledDeltaTime)
        {
            await Awaitable.NextFrameAsync(token);
        }
    }

    public override void ResetView()
    {
        // プールへ返却するときに、表示内容を初期化する
    }
}
```

### 仕様
- `setup` は登録時ではなく、表示の直前に呼ぶ。表示中のトーストがない場合は、`Show` の中で呼ぶ。
- View はプレハブごとにプールして再利用する。表示が終わった後に View の参照を保持しないこと。
- `PlayAsync` が完了するまで、同じ管理クラスの後の要求は表示しない。独自の View は必ず完了するように作り、`token` のキャンセルで中断する。
- 1件の表示（生成、`setup`、`PlayAsync`）で例外が出た場合は、ログを出して次の要求へ進む。
- `ToastManager` を破棄すると、再生を中断し、待っている要求を破棄する。表示中の View はプールへ返却しないため、Container を残して `ToastManager` だけを破棄すると、View は画面に残る。
- 表示の途中で `ToastManager` や Container を非アクティブにしないこと。
- `Show` に null を渡すと `ArgumentNullException`、Container が未設定の場合と破棄後の `Show` は `InvalidOperationException` になる。
- `AnimationToastView` は `Time.timeScale` の影響を受けない（Animator の Update Mode を `Unscaled Time` にする）。画面外でも再生が終わるように、Culling Mode は `Always Animate` にする。どちらも再生時に上書きする。表示時間の計測では、1フレームに進む時間の上限を `Time.maximumDeltaTime` にする。
- `AnimationToastView` は、指定したステートを再生できない場合にエラーログを出し、そのアニメーションを飛ばす。
- `AnimationToastView` は、非表示にするときにアニメーションで変えた値を元に戻す。返却時には、テキストをプレハブの内容に戻す。
- 優先度、重複防止、要求数の上限、タップでのスキップ、多言語対応には対応していない。
- 動作確認は `Debug/Toast/ToastTest.unity` を再生する。下がシーン用、上が常駐を想定した表示。

## Badge

件数が 1 以上ならバッジを表示し、0 以下なら非表示にする。表示だけの `BadgeView` と、件数も表示する `CountBadgeView` がある。

### セットアップ
1. バッジを付ける UI に `UI Common Components/BadgeView` または `UI Common Components/CountBadgeView` を追加する。
2. バッジの見た目を子オブジェクトとして作り、`Badge Object` に設定する（必須）。表示の切り替えはこの子オブジェクトに対して行う。
3. `CountBadgeView` は、件数を表示する `TMP_Text` を `Count Text` に設定する（必須）。上限は `Max Count` で変更できる（初期値は 99）。

製品用のプレハブは各プロジェクトで用意する。

### 使い方
```csharp
badgeView.Show();             // BadgeView だけ
badgeView.Hide();

countBadgeView.SetCount(5);   // 「5」
countBadgeView.SetCount(100); // 「99+」
countBadgeView.SetCount(0);   // 非表示
```

### 仕様
- `SetCount` が呼ばれるまでは非表示。
- `SetCount` は `Awake` より前に呼んでも、設定した件数を保持する。
- 0 未満の件数は 0 として扱う。
- `Show` は `SetCount(1)`、`Hide` は `SetCount(0)` と同じ。
- `Max Count` を超える件数は、`Max Count` に `+` を付けて表示する。再生中に `Max Count` を変更した場合は、次に件数が変わったときに反映する。
- `Badge Object` が未設定の場合と、子オブジェクト以外を設定した場合は `InvalidOperationException` になる。`Count Text` が未設定の場合は、1 以上の件数を表示するときに `InvalidOperationException` になる。
- アニメーション、「NEW」の表示、0 件の表示には対応していない。
- 動作確認は `Debug/Badge/BadgeTest.unity` を再生する。`LateCountBadgeView` は非アクティブで配置してあり、`Awake` より前の `SetCount` を確認できる。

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

### 表示中のセルだけを更新する
レイアウトを変えずに一部のセルの表示だけを変える場合は、派生コントローラーから次のメソッド（すべて `protected`）を使う。

| メソッド | 内容 |
| --- | --- |
| `FindCellsByIndex(dataIndex, results)` | データインデックスに該当するセルをすべて取得し、件数を返す |
| `FindCellsByData(data, results)` | データに該当するセルをすべて取得し、件数を返す（`EqualityComparer<TData>.Default` で比較） |
| `ApplyToCells(action)` | 使用中のセルすべてに処理を実行する。`UpdateCell` をそのまま渡せる |

```csharp
// 選択表示を追加した MyCell
public sealed class MyCell : MonoBehaviour
{
    public TMP_Text Label;
    public GameObject SelectedMark;

    public void SetSelected(bool isSelected)
    {
        SelectedMark.SetActive(isSelected);
    }
}
```

```csharp
// MyController の中。選択状態はセルではなくコントローラー（またはデータ）で持つ
private readonly HashSet<int> _selected = new HashSet<int>();
private readonly List<MyCell> _found = new List<MyCell>();

public override void SetDataList(IReadOnlyList<string> dataList)
{
    _selected.Clear(); // 差し替えのたびに選択を解除する
    base.SetDataList(dataList);
}

public void Select(int dataIndex)
{
    _selected.Add(dataIndex);
    FindCellsByIndex(dataIndex, _found);
    foreach (var cell in _found)
    {
        cell.SetSelected(true);
    }
}

public void ClearSelection()
{
    _selected.Clear();
    ApplyToCells(UpdateCell);
}

protected override void UpdateCell(MyCell cell, int dataIndex, string data)
{
    cell.Label.text = data;
    cell.SetSelected(_selected.Contains(dataIndex)); // オン・オフの両方を反映する
}
```

- データリストの差し替えのたびに必要な処理は、`SetDataList` をオーバーライドして追加できる。
- `results` はクリアしてから結果を入れる。null を渡すと `ArgumentNullException` になる（`action` も同じ）。
- 画面外に保持している予備のセルも対象になる。
- 無限スクロールでは、同じデータインデックスのセルが複数該当することがある。
- 取得したセルは別のデータの表示に使い回されるため、保持しない。
- `ApplyToCells` の処理中に `Refresh`、`SetDataList`、`ScrollToIndex`、`Dispose` を呼ばない。
- `Dispose` などで View から切り離された後は、検索は 0 件、`ApplyToCells` は何もしない。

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
- 設定の不備は例外になる。`ScrollRect` / Content の未設定と `Cell Prefab` の不備（未設定・ストレッチアンカー・サイズが 0 以下）は `InvalidOperationException`、セルプレハブに `TCell` が付いていない場合は `MissingComponentException`。
- 無限スクロールの巻き戻し時は ScrollRect の速度・ドラッグ基準位置を補正している。
- 動作確認用に `Debug/RecycleScrollView/` に Debugger とデモ用 Controller / Cell がある。セルのクリックか操作パネルで複数選択を試せる。
