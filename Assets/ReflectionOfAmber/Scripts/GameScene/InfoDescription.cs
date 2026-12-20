using System;
using System.Collections.Generic;
using ReflectionOfAmber.Scripts.GlobalProject.Translator;
using ReflectionOfAmber.Scripts.Input;
using TMPro;
using UnityEngine;
using Zenject;

namespace ReflectionOfAmber.Scripts.GameScene
{
    public class InfoDescription : MonoBehaviour, IInputListener
    {
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private ClickHelper clickHelper;

        private readonly List<UIHighlightTarget> _active = new();
        private GamePlayCanvas _canvas;
        private UIHighlightService _highlights;
        private InputService _input;
        private InfoPage[] _pages;
        private int _index;
        private bool _open;
        private Vector2 _maxSize;

        [Inject]
        public void Construct(InputService input, GamePlayCanvas canvas, UIHighlightService highlights)
        {
            _input = input;
            _canvas = canvas;
            _highlights = highlights;
        }

        private void Awake()
        {
            _maxSize = text.rectTransform.sizeDelta;
            clickHelper.OnClick += OnPointerClick;
        }

        public void SetInfoDescription(TranslatorKeys[] keys)
        {
            SetInfoDescription(keys == null ? null : Array.ConvertAll(keys, key => new InfoPage { text = key }));
        }

        public void SetInfoDescription(InfoPage[] pages)
        {
            if (pages == null || pages.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            if (!_open)
            {
                _open = true;
                _canvas.OpenInfo();
                _input.ForceRedirectInput(this);
            }
            _pages = pages;
            _index = 0;
            ShowPage();
        }

        private void ShowPage()
        {
            var page = _pages[_index];
            _highlights.Show(page.highlights, _active, GetComponent<Canvas>().sortingOrder + 1);
            text.text = TranslatorService.GetText(page.text);
            UpdateLayout();
        }

        private void LateUpdate()
        {
            if (_open) UpdateLayout();
        }

        private void UpdateLayout()
        {
            var panel = (RectTransform)text.rectTransform.parent;
            var page = _pages[_index];
            Rect target = default;
            foreach (var item in _active)
            {
                if (!item) continue;
                item.Align();
                if (target.width == 0) target = item.BoundsIn(panel);
            }
            var position = page.position;
            const float gap = 32;
            Vector2 available = panel.rect.size - Vector2.one * (2 * gap);
            Vector2 size = Vector2.Min(_maxSize, available);
            bool horizontal = position == InfoTextPosition.LeftOfTarget || position == InfoTextPosition.RightOfTarget;
            if (horizontal && target.width > 0)
            {
                float room = available.x / 2 + (position == InfoTextPosition.LeftOfTarget ? target.xMin : -target.xMax) - gap;
                if (room >= Mathf.Min(600, size.x)) size.x = Mathf.Min(room, size.x);
                else position = target.center.y > 0 ? InfoTextPosition.BelowTarget : InfoTextPosition.AboveTarget;
            }

            if (target.height > 0 && (position == InfoTextPosition.AboveTarget || position == InfoTextPosition.BelowTarget))
            {
                float above = available.y / 2 - target.yMax - gap;
                float below = available.y / 2 + target.yMin - gap;
                bool useAbove = position == InfoTextPosition.AboveTarget;
                if ((useAbove ? above : below) < size.y)
                    useAbove = above > below;
                position = useAbove ? InfoTextPosition.AboveTarget : InfoTextPosition.BelowTarget;
                float room = useAbove ? above : below;
                if (room >= 160) size.y = Mathf.Min(room, size.y);
                else position = InfoTextPosition.Center;
            }

            var limit = (available - size) / 2;
            var point = Vector2.zero;
            switch (position)
            {
                case InfoTextPosition.Top: point.y = limit.y; break;
                case InfoTextPosition.Bottom: point.y = -limit.y; break;
                case InfoTextPosition.Left: point.x = -limit.x; break;
                case InfoTextPosition.Right: point.x = limit.x; break;
                case InfoTextPosition.AboveTarget when target.height > 0:
                    point = new Vector2(target.center.x, target.yMax + gap + size.y / 2);
                    break;
                case InfoTextPosition.BelowTarget when target.height > 0:
                    point = new Vector2(target.center.x, target.yMin - gap - size.y / 2);
                    break;
                case InfoTextPosition.LeftOfTarget when target.width > 0:
                    point = new Vector2(target.xMin - gap - size.x / 2, target.center.y);
                    break;
                case InfoTextPosition.RightOfTarget when target.width > 0:
                    point = new Vector2(target.xMax + gap + size.x / 2, target.center.y);
                    break;
            }

            point = Vector2.Max(-limit, Vector2.Min(limit, point + page.offset));
            var rect = text.rectTransform;
            if (rect.sizeDelta != size) rect.sizeDelta = size;
            if (rect.anchoredPosition != point) rect.anchoredPosition = point;
        }

        private void OnPointerClick()
        {
            if (!_open) return;
            if (++_index < _pages.Length)
            {
                ShowPage();
                return;
            }
            Close();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            clickHelper.OnClick -= OnPointerClick;
            Close();
        }

        private void Close()
        {
            if (!_open) return;
            _open = false;
            _highlights.Clear(_active);
            _input.RemoveForceRedirected(this);
            if (_canvas != null) _canvas.CloseInfo();
        }

        public void OnInputAction(InputAction inputAction)
        {
            if (inputAction == InputAction.SPACE) OnPointerClick();
        }

        public bool ShouldReceiveInput { get; set; } = true;

        public class Factory : PlaceholderFactory<InfoDescription> { }
    }
}
