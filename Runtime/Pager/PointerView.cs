using System;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// <see cref="PointerCountView"/> が並べる、1ページ分のポインター。
    /// </summary>
    [AddComponentMenu("UI Common Components/PointerView")]
    [DisallowMultipleComponent]
    public sealed class PointerView : MonoBehaviour
    {
        [SerializeField] private GameObject _selectedRoot;
        [SerializeField] private GameObject _unselectedRoot;

        [Tooltip("非選択状態の Root 内に置く")]
        [SerializeField] private ExclusiveButton _button;

        private int _index;

        /// <summary>
        /// クリックされたときに、自分の index を通知する。
        /// </summary>
        internal event Action<int> Clicked;

        /// <summary>
        /// 自分の index を設定する。
        /// </summary>
        /// <param name="index">index（0 始まり）。</param>
        internal void SetIndex(int index)
        {
            _index = index;
        }

        /// <summary>
        /// 選択状態を切り替える。
        /// </summary>
        /// <param name="isSelected">選択状態にする場合は true。</param>
        internal void SetSelected(bool isSelected)
        {
            // 非アクティブの間は Awake が呼ばれないため、ここでも検証する
            ValidateReferences();
            _selectedRoot.SetActive(isSelected);
            _unselectedRoot.SetActive(!isSelected);
        }

        private void Awake()
        {
            ValidateReferences();
            _button.AddListener(OnClick);
        }

        private void ValidateReferences()
        {
            if (_selectedRoot == null || _unselectedRoot == null || _button == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(PointerView)}: 参照が設定されていません（GameObject: {gameObject.name}）。");
            }
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.RemoveListener(OnClick);
            }
        }

        private void OnClick()
        {
            Clicked?.Invoke(_index);
        }
    }
}
