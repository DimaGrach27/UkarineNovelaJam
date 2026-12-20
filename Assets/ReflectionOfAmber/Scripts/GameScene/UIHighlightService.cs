using System.Collections.Generic;
using UnityEngine;

namespace ReflectionOfAmber.Scripts.GameScene
{
    public class UIHighlightService
    {
        private readonly Canvas _foreground;
        private readonly Dictionary<UIHighlightId, UIHighlightTarget> _targets = new();

        public UIHighlightService(GamePlayCanvas canvas)
        {
            // A separate overlay survives the info prefab and has no GraphicRaycaster.
            var layer = new GameObject("Info foreground", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            layer.transform.SetParent(canvas.transform, false);
            _foreground = layer.GetComponent<Canvas>();
            _foreground.renderMode = RenderMode.ScreenSpaceOverlay;
            layer.GetComponent<CanvasGroup>().blocksRaycasts = false;

            foreach (var target in canvas.GetComponentsInChildren<UIHighlightTarget>(true))
            {
                if (target.Id != UIHighlightId.None && !_targets.TryAdd(target.Id, target))
                    Debug.LogWarning($"Duplicate UI highlight ID {target.Id}", target);
            }
        }

        public void Show(UIHighlightId[] ids, List<UIHighlightTarget> active, int order)
        {
            _foreground.sortingOrder = order;
            if (ids == null)
            {
                Clear(active);
                return;
            }

            var previous = new List<UIHighlightTarget>(active);
            active.Clear();
            foreach (var id in ids)
            {
                if (id == UIHighlightId.None) continue;
                if (!_targets.TryGetValue(id, out var target) || !target ||
                    !target.transform.parent.gameObject.activeInHierarchy)
                {
                    Debug.LogWarning($"Unavailable UI highlight target {id}");
                    continue;
                }

                if (active.Contains(target)) continue;
                if (!previous.Remove(target)) target.Show(_foreground);
                active.Add(target);
            }
            Clear(previous);
        }

        public void Clear(List<UIHighlightTarget> active)
        {
            foreach (var target in active)
                if (target) target.Release();
            active.Clear();
        }
    }
}
