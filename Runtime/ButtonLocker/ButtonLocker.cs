using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// ボタンで共有する排他ロック。処理の実行中と、完了後 <see cref="LockSeconds"/> 秒が経過するまでロックする。
    /// </summary>
    /// <remarks>
    /// このアセンブリのボタンは、処理の前に TryLock を呼び、true の場合だけ処理して、必ず Unlock を呼ぶ。
    /// 複数フレームにわたって保持する場合は、途中で非アクティブ化や破棄がされても Unlock すること。
    /// </remarks>
    public static class ButtonLocker
    {
        private const float DefaultLockSeconds = 0.2f;
        private const float InitialUnlockTime = -1f; // 起動直後の時刻 0 をロック中と判定しない値

        private static float s_lockSeconds = DefaultLockSeconds;
        private static float s_unlockTime = InitialUnlockTime;
        private static bool s_running;

        /// <summary>
        /// 処理の完了後にロックする秒数。全ボタン共通で、既定値は 0.2 秒。
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">0 未満、NaN、無限大を設定した場合。</exception>
        public static float LockSeconds
        {
            get { return s_lockSeconds; }
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "LockSeconds は 0 以上の有限の値を指定してください。");
                }

                s_lockSeconds = value;
            }
        }

        /// <summary>
        /// ロック中の場合は true。
        /// </summary>
        public static bool IsLocked
        {
            // <= により、LockSeconds が 0 でも完了したフレーム中はロックする
            get { return s_running || Time.unscaledTime <= s_unlockTime; }
        }

        /// <summary>
        /// ロックされていなければロックする。
        /// </summary>
        /// <returns>ロックした場合は true。既にロック中の場合は false。</returns>
        internal static bool TryLock()
        {
            if (IsLocked)
            {
                return false;
            }

            s_running = true;
            return true;
        }

        /// <summary>
        /// 処理の完了を通知する。ここから <see cref="LockSeconds"/> 秒が経過するとロックが解除される。
        /// </summary>
        /// <exception cref="InvalidOperationException"><see cref="TryLock"/> でロックしていない場合。</exception>
        internal static void Unlock()
        {
            if (!s_running)
            {
                throw new InvalidOperationException("ロックしていない状態で Unlock が呼ばれました。");
            }

            s_running = false;
            s_unlockTime = Time.unscaledTime + s_lockSeconds;
        }

        // Domain Reload が無効な場合、static 変数は前回の再生の値が残る
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_lockSeconds = DefaultLockSeconds;
            s_unlockTime = InitialUnlockTime;
            s_running = false;
        }
    }
}
