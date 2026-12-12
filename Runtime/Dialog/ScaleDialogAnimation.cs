using System.Collections;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// スケールを変化させる標準の開閉アニメーション。<c>Time.timeScale</c> の影響を受けない。
    /// </summary>
    public sealed class ScaleDialogAnimation : IDialogAnimation
    {
        private const float OpenDuration = 0.2f;
        private const float CloseDuration = 0.2f;

        /// <inheritdoc />
        public IEnumerator PlayOpen(RectTransform target)
        {
            return Scale(target, Vector3.zero, Vector3.one, OpenDuration);
        }

        /// <inheritdoc />
        public IEnumerator PlayClose(RectTransform target)
        {
            // 開く途中で閉じた場合に備え、現在のスケールから縮小する
            return Scale(target, target.localScale, Vector3.zero, CloseDuration);
        }

        private static IEnumerator Scale(RectTransform target, Vector3 from, Vector3 to, float duration)
        {
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                target.localScale = Vector3.LerpUnclamped(from, to, elapsed / duration);
                yield return null;
            }

            target.localScale = to;
        }
    }
}
