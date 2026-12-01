using System;
using ReflectionOfAmber.Scripts.GlobalProject;
using UnityEngine;
using Zenject;

namespace ReflectionOfAmber.Scripts.GameScene.ChooseWindow.CameraAction
{
    public class CameraActionService : IDisposable
    {
        public event Action OnTakePhoto;
        
        private readonly CameraActionUiView _cameraActionUiView;
        private readonly CameraActionFlash _cameraActionFlash;

        [Inject]
        public CameraActionService(GamePlayCanvas gamePlayCanvas)
        {
            _cameraActionUiView = gamePlayCanvas.GetComponentInChildren<CameraActionUiView>();
            _cameraActionFlash = gamePlayCanvas.GetComponentInChildren<CameraActionFlash>();;
            
            _cameraActionUiView.OnTakePhoto += OnTakePhotoAction;

            SaveService.CameraFilmChanged += RefreshFilm;
            RefreshFilm(SaveService.CameraFilmLeft);
        }

        public void ChangeVisible(bool isVisible) => _cameraActionUiView.Visible = isVisible;

        private void OnTakePhotoAction()
        {
            Debug.Log("Take photo fff");
            
            SaveService.CameraFilmLeft--;
            
            _cameraActionFlash.CallFlash();

            OnTakePhoto?.Invoke();
        }
        
        public void TakePhotoAction()
        {
            _cameraActionFlash.CallFlash();
            _cameraActionUiView.FilmLeft = SaveService.CameraFilmLeft;
        }

        public void Dispose()
        {
            SaveService.CameraFilmChanged -= RefreshFilm;
            _cameraActionUiView.OnTakePhoto -= OnTakePhotoAction;
        }

        private void RefreshFilm(int amount)
        {
            _cameraActionUiView.FilmLeft = amount;
            _cameraActionUiView.IsReadyToTakePhoto = amount > 0;
        }
    }
}
