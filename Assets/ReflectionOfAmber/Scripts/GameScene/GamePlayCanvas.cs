using UnityEngine;

namespace ReflectionOfAmber.Scripts.GameScene
{
    public class GamePlayCanvas : MonoBehaviour
    {
        [SerializeField] private CanvasGroup[] groups;

        private void Awake()
        {
            GlobalEvent.OnShowCanvas += ShowCanvas;
            GlobalEvent.OnHideCanvas += HideCanvas;
        }

        private void OnDestroy()
        {
            GlobalEvent.OnShowCanvas -= ShowCanvas;
            GlobalEvent.OnHideCanvas -= HideCanvas;
        }

        private bool _hiddenByScreen;
        private int _infoCount;
        public bool IsInfoOpen => _infoCount > 0;
        private int _infoClosedFrame = -1;
        public bool BlocksDialogueInput => IsInfoOpen || _infoClosedFrame == Time.frameCount;

        public void OpenInfo()
        {
            _infoCount++;
            UpdateVisibility();
        }

        public void CloseInfo()
        {
            if (_infoCount == 0) return;
            _infoCount--;
            UpdateVisibility();
            if (!IsInfoOpen) _infoClosedFrame = Time.frameCount;
        }

        private void ShowCanvas()
        {
            _hiddenByScreen = false;
            UpdateVisibility();
        }

        private void HideCanvas()
        {
            _hiddenByScreen = true;
            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            bool visible = !_hiddenByScreen && !IsInfoOpen;
            foreach (var canvasGroup in groups)
            {
                canvasGroup.alpha = visible ? 1 : 0;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }
        }
    }
}
