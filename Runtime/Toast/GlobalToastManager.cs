using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// シーンに依存しないトーストを表示するシングルトン。破棄しないシーンに配置する。
    /// シーンの遷移中も、待たずに表示する。
    /// </summary>
    /// <remarks>
    /// シーンが破棄されても表示を続けるため、次の点に注意すること。
    /// <list type="bullet">
    /// <item>プレハブは、破棄しないシーン側から参照する。</item>
    /// <item><see cref="ToastManager.Show{T}"/> の setup では、シーン内のオブジェクトを参照しない。</item>
    /// </list>
    /// <c>DontDestroyOnLoad</c> は行わない。
    /// </remarks>
    [AddComponentMenu("UI Common Components/GlobalToastManager")]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GlobalToastManager : ToastManager
    {
        private const int ExecutionOrder = -100;

        /// <summary>
        /// 配置されたインスタンス。配置されていない場合や破棄された後は null。
        /// </summary>
        public static GlobalToastManager Instance { get; private set; }

        /// <inheritdoc />
        protected override void Awake()
        {
            if (Instance != null)
            {
                // 既存のインスタンスで表示を続けられるため、例外ではなく警告にする
                UnityEngine.Debug.LogWarning("GlobalToastManager が複数配置されたため、後から生成されたものを破棄します。", this);
                Destroy(gameObject);
                return;
            }

            base.Awake();
            Instance = this;
        }

        /// <inheritdoc />
        protected override void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            base.OnDestroy();
        }
    }
}
