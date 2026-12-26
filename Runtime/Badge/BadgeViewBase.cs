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

        /// <summary>
        /// 件数を設定する。1以上で表示、0以下で非表示にする。
        /// </summary>
        /// <param name="count">件数。</param>
        /// <exception cref="InvalidOperationException">表示の切り替えに必要な参照の設定に不備がある場合。</exception>
        public void SetCount(int count)
        {
            count = Mathf.Max(0, count);
            if (_count == count)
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
            // 自分自身や親を指定すると、本体まで非アクティブになる
            if (_badgeObject == null || transform.IsChildOf(_badgeObject.transform))
            {
                throw new InvalidOperationException(
                    $"{GetType().Name}: Badge Object には子オブジェクトを設定してください（GameObject: {gameObject.name}）。");
            }

            _badgeObject.SetActive(_count > 0);
            if (_count > 0)
            {
                OnCountApplied(_count);
            }
        }
    }
}
