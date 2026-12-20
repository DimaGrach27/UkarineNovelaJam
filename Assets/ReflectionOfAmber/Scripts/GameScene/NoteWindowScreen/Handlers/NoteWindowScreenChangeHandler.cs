using System;
using System.Collections.Generic;
using ReflectionOfAmber.Scripts.GameScene.NoteWindowScreen.Misc;
using ReflectionOfAmber.Scripts.GameScene.NoteWindowScreen.Services;
using Zenject;

namespace ReflectionOfAmber.Scripts.GameScene.NoteWindowScreen.Handlers
{
    public class NoteWindowScreenChangeHandler : IDisposable
    {
        private readonly Dictionary<NoteWindowScreensEnum, INoteWindowScreen> _noteWindowScreensMap;

        private INoteWindowScreen _noteWindowScreen;
        private NoteWindowScreenPopupService m_NoteWindowScreenPopupService;
        
        [Inject]
        public NoteWindowScreenChangeHandler(
            List<INoteWindowScreen> noteWindowScreens,
            NoteWindowScreenPopupService noteWindowScreenPopupService)
        {
            _noteWindowScreensMap = new();
            m_NoteWindowScreenPopupService = noteWindowScreenPopupService;
            
            foreach (var iNoteWindowScreen in noteWindowScreens)
            {
                _noteWindowScreensMap.Add(iNoteWindowScreen.NoteWindowScreensEnum, iNoteWindowScreen);
            }

            m_NoteWindowScreenPopupService.OnSelectWindowClick += OnSelectWindowHandler;
            m_NoteWindowScreenPopupService.OnOpenNote += OnOpenNoteHandler;
        }

        private void OnOpenNoteHandler(bool canClose)
        {
            CloseAllWindow();
            if (canClose)
            {
                OnSelectWindowHandler(NoteWindowScreensEnum.MAIN_SCREEN);
            }
        }
        
        private void CloseAllWindow()
        {
            foreach (var iNoteWindow in _noteWindowScreensMap.Values)
            {
                iNoteWindow.Close();
            }
        }

        private void OnSelectWindowHandler(NoteWindowScreensEnum noteWindowScreensEnum)
        {
            if(_noteWindowScreen != null) _noteWindowScreen.Close();
            if(_noteWindowScreensMap.ContainsKey(noteWindowScreensEnum))
            {
                _noteWindowScreen = _noteWindowScreensMap[noteWindowScreensEnum];
                _noteWindowScreen.Open();
            }
        }

        public void Dispose()
        {
            m_NoteWindowScreenPopupService.OnSelectWindowClick -= OnSelectWindowHandler;
            m_NoteWindowScreenPopupService.OnOpenNote -= OnOpenNoteHandler;
        }
    }
}