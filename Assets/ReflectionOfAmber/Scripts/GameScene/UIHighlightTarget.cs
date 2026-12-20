using UnityEngine;
using UnityEngine.UI;

namespace ReflectionOfAmber.Scripts.GameScene
{
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class UIHighlightTarget : MonoBehaviour
    {
        [SerializeField] private UIHighlightId id;
        public UIHighlightId Id => id;

        private readonly Vector3[] _corners = new Vector3[4];
        private int _users;
        private bool _wasActive;
        private RectTransform _home;
        private RectTransform _slot;
        private RectTransform _frame;
        private Canvas _source;
        private Selectable[] _controls;

        public void Show(Canvas foreground)
        {
            if (_users++ != 0) return;
            _wasActive = gameObject.activeSelf;
            _home = (RectTransform)transform.parent;
            _source = GetComponentInParent<Canvas>(true).rootCanvas;

            // Reserve the sibling position even when several targets move together.
            _slot = CreateRect(name + " slot", _home);
            _slot.SetSiblingIndex(transform.GetSiblingIndex());
            _frame = CreateRect(name + " foreground", foreground.transform);
            _frame.pivot = Vector2.zero;
            _frame.anchorMin = _frame.anchorMax = Vector2.zero;
            Align();

            // Disabling the Selectable clears its disabled tint and prevents submit events.
            _controls = System.Array.FindAll(GetComponentsInChildren<Selectable>(true), c => c.enabled);
            foreach (var control in _controls) control.enabled = false;
            transform.SetParent(_frame, false);
            if (!_wasActive) gameObject.SetActive(true);
        }

        private static RectTransform CreateRect(string label, Transform parent)
        {
            var rect = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        // Mirror the original parent's screen rect in the pixel-sized overlay.
        // The target keeps its anchors, local scale and anchored position.
        public void Align()
        {
            if (!_home || !_source || !_frame) return;
            var camera = _source.renderMode == RenderMode.ScreenSpaceOverlay ? null : _source.worldCamera;
            _home.GetWorldCorners(_corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, _corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, _corners[2]);
            Vector2 size = _home.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            _frame.anchoredPosition = min;
            _frame.sizeDelta = size;
            _frame.localScale = new Vector3((max.x - min.x) / size.x, (max.y - min.y) / size.y, 1);
        }

        public Rect BoundsIn(RectTransform panel)
        {
            ((RectTransform)transform).GetWorldCorners(_corners);
            Vector2 min = panel.InverseTransformPoint(_corners[0]);
            Vector2 max = panel.InverseTransformPoint(_corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public void Release()
        {
            if (--_users != 0) return;
            if (_home && _slot)
            {
                if (!_wasActive) gameObject.SetActive(false);
                transform.SetParent(_home, false);
                transform.SetSiblingIndex(_slot.GetSiblingIndex());
                foreach (var control in _controls)
                    if (control) control.enabled = true;
                Destroy(_slot.gameObject);
            }
            if (_frame) Destroy(_frame.gameObject);
        }
    }
}
