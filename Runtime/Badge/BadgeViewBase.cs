using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// バッジ表示のベースクラス。件数を保持し、子オブジェクトの表示を切り替える。
    /// </summary>
    [AddComponentMenu("UI Common Components/BadgeViewBase")]
    public abstract class BadgeViewBase : MonoBehaviour
    {
        [Tooltip("表示を切り替える子オブジェクト(自分自身は設定しない)")]
        [SerializeField] private GameObject _badgeObject;

        private int _count;
        private bool _hasApplyFailed;

        /// <summary>
        /// 件数を設定する。1以上で表示、0以下で非表示にする。
        /// </summary>
        /// <param name="count">件数。</param>
        /// <exception cref="InvalidOperationException">表示の切り替えに必要な参照の設定に不備がある場合。</exception>
        public void SetCount(int count)
        {
            count = Mathf.Max(0, count);
            // 反映に失敗した件数は、同じ値でもやり直す
            if (_count == count && !_hasApplyFailed)
            {
                return;
            }

            _count = count;
            Apply();
        }

        /// <summary>
        /// 1以上の件数が反映されたときに呼ばれる。
        /// </summary>
        /// <param name="count">件数。1 以上。</param>
        protected virtual void OnCountApplied(int count)
        {
        }

        private void Awake()
        {
            Apply();
        }

        private void Apply()
        {
            // 途中で例外になった場合は、true のまま残る
            _hasApplyFailed = true;

            // IsChildOf は自分自身でも true になるため、別に確認する
            if (_badgeObject == null
                || _badgeObject.transform == transform
                || !_badgeObject.transform.IsChildOf(transform))
            {
                throw new InvalidOperationException(
                    $"{GetType().Name}: Badge Object には子オブジェクトを設定してください（GameObject: {gameObject.name}）。");
            }

            _badgeObject.SetActive(_count > 0);
            if (_count > 0)
            {
                OnCountApplied(_count);
            }

            _hasApplyFailed = false;
        }
    }
}
