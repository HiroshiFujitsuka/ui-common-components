using System;
using System.Collections.Generic;
using UnityEngine;

namespace UICommonComponents
{
    /// <summary>
    /// ページ数分の <see cref="PointerView"/> を指定の Transform の子に並べて、現在位置を表示する。
    /// </summary>
    /// <remarks>
    /// 位置は設定しないため、生成先に LayoutGroup を付けて並べる。
    /// 余ったポインターは破棄せず非アクティブにして、再利用する。
    /// </remarks>
    [AddComponentMenu("UI Common Components/PointerCountView")]
    [DisallowMultipleComponent]
    public sealed class PointerCountView : PageCountViewBase
    {
        [SerializeField] private PointerView _pointerPrefab;

        [Tooltip("PointerView の生成先。LayoutGroup を付ける")]
        [SerializeField] private Transform _pointerParent;

        private readonly List<PointerView> _pointers = new List<PointerView>();
        private int _pageCount;
        private int _currentIndex;
        private bool _isAwakened;

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">PointerView の Prefab か生成先が未設定の場合。</exception>
        public override void SetPageCount(int pageCount)
        {
            if (_pointerPrefab == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(PointerCountView)}: PointerView の Prefab が設定されていません（GameObject: {gameObject.name}）。");
            }

            if (_pointerParent == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(PointerCountView)}: PointerView の生成先が設定されていません（GameObject: {gameObject.name}）。");
            }

            _pageCount = pageCount;

            // 一度もアクティブになっていないと OnDestroy が呼ばれず、生成先にポインターが残るため、生成は Awake 以降に行う
            if (_isAwakened)
            {
                RefreshPointers();
            }
        }

        /// <inheritdoc/>
        public override void SetCurrentIndex(int index)
        {
            _currentIndex = index;
            RefreshSelection();
        }

        private void Awake()
        {
            _isAwakened = true;
            RefreshPointers();
            RefreshSelection();
        }

        private void RefreshPointers()
        {
            while (_pointers.Count < _pageCount)
            {
                var pointer = Instantiate(_pointerPrefab, _pointerParent);
                pointer.SetIndex(_pointers.Count);
                pointer.Clicked += NotifySelectIndex;
                _pointers.Add(pointer);
            }

            for (var i = 0; i < _pointers.Count; i++)
            {
                _pointers[i].gameObject.SetActive(i < _pageCount);
            }
        }

        private void RefreshSelection()
        {
            for (var i = 0; i < _pointers.Count; i++)
            {
                _pointers[i].SetSelected(i == _currentIndex);
            }
        }

        private void OnDestroy()
        {
            foreach (var pointer in _pointers)
            {
                // ポインターは先に破棄されていることがあるが、C# のイベントは解除できる
                pointer.Clicked -= NotifySelectIndex;

                // 生成先が自身の階層の外にある場合に、ポインターが残らないようにする
                if (pointer != null)
                {
                    Destroy(pointer.gameObject);
                }
            }
        }
    }
}
