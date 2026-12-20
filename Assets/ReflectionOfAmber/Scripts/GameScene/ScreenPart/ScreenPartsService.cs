using System;
using System.Collections;
using System.Collections.Generic;
using ModestTree;
using ReflectionOfAmber.Scripts.Analytic;
#if ANALYTIC_ENABLED
using ReflectionOfAmber.Scripts.Analytic.Events;
#endif
using ReflectionOfAmber.Scripts.DebugHelper;
using ReflectionOfAmber.Scripts.FadeScreen;
using ReflectionOfAmber.Scripts.GameModelBlock;
using ReflectionOfAmber.Scripts.GameScene.BgScreen;
using ReflectionOfAmber.Scripts.GameScene.Characters;
using ReflectionOfAmber.Scripts.GameScene.ChooseWindow;
using ReflectionOfAmber.Scripts.GameScene.ChooseWindow.CameraAction;
using ReflectionOfAmber.Scripts.GameScene.ScreenPart.ActionScreens;
using ReflectionOfAmber.Scripts.GameScene.ScreenText;
using ReflectionOfAmber.Scripts.GameScene.Services;
using ReflectionOfAmber.Scripts.GlobalProject;
using ReflectionOfAmber.Scripts.GlobalProject.Translator;
using ReflectionOfAmber.Scripts.Input;
using UnityEngine;
using Zenject;

namespace ReflectionOfAmber.Scripts.GameScene.ScreenPart
{
    public class ScreenPartsService : IInitializable, IInputListener, IDisposable
    {
        [Inject]
        public ScreenPartsService(BgService bgService,
            CharacterService characterService,
            ScreenTextService screenTextService,
            ChooseWindowService chooseWindowService,
            CameraActionService cameraActionService,
            ActionScreenService actionScreenService,
            ScreenPartsServiceFacade screenPartsService,
            CoroutineHelper coroutineHelper,
            SceneService sceneService,
            AudioSystemService audioSystemService,
            FadeService fadeService,
            ScreenPartNextDialogButton screenPartNextDialogButton,
            GamePlayCanvas gamePlayCanvas,
            InputService inputService
#if ANALYTIC_ENABLED
            ,AnalyticService analyticService
#endif //ANALYTIC_ENABLED
#if !GAME_FINAL
            ,DebugHelperService debugHelperService
#endif //!GAME_FINAL
        )
        {
            _bgService = bgService;
            _characterService = characterService;
            _screenTextService = screenTextService;
            _chooseWindowService = chooseWindowService;
            _cameraActionService = cameraActionService;
            _actionScreenService = actionScreenService;
            _coroutineHelper = coroutineHelper;
            _sceneService = sceneService;
            _audioSystemService = audioSystemService;
            _screenPartsServiceFacade = screenPartsService;
            _fadeService = fadeService;
            _screenPartNextDialogButton = screenPartNextDialogButton;
            m_inputService = inputService;
#if ANALYTIC_ENABLED
            m_AnalyticService = analyticService;
#endif //ANALYTIC_ENABLED
#if !GAME_FINAL
            _debugHelperService = debugHelperService;
#endif //!GAME_FINAL
            _screenTextService.OnEndTyping += OnEndTyping;
            _chooseWindowService.OnChoose += OnChooseClick;
            _cameraActionService.OnTakePhoto += TakePhoto;
            _screenPartNextDialogButton.OnClickButton += ClickNextButton;
            _screenPartsServiceFacade.OnPlayNextPart += ForceShowNextPart;
            _screenPartsServiceFacade.OnPlayNextScene += ShowNextScene;
            _canvas = gamePlayCanvas;
            
            m_inputService.AddListener(this);
            ShouldReceiveInput = true;
        }
        
        [Inject]
        private DiContainer m_diContainer;
        
        private int _currentPart;
        private int CurrentPart
        {
            get => _currentPart;
            set
            {
                _currentPart = value;
#if !GAME_FINAL
                _debugHelperService.ShowPartCount(_currentPart);
#endif
            }
        }
        
        private string _currentScene;
        private string CurrentScene
        {
            get => _currentScene;
            set
            {
                _currentScene = value;
                OnOpenScene?.Invoke(value);
#if !GAME_FINAL
                _debugHelperService.ShowSceneId(_currentScene);
#endif
            }
        }

        public event Action<string> OnOpenScene; 
        public event Action<int> OnOpenPart; 

        private readonly BgService _bgService;
        private readonly CharacterService _characterService;
        private readonly ScreenTextService _screenTextService;
        private readonly ChooseWindowService _chooseWindowService;
        private readonly CameraActionService _cameraActionService;
        private readonly ActionScreenService _actionScreenService;
        private readonly CoroutineHelper _coroutineHelper;
        private readonly SceneService _sceneService;
        private readonly AudioSystemService _audioSystemService;
        private readonly ScreenPartsServiceFacade _screenPartsServiceFacade;
        private readonly FadeService _fadeService;
        private readonly ScreenPartNextDialogButton _screenPartNextDialogButton;
        private readonly InputService m_inputService;
#if ANALYTIC_ENABLED
        private readonly AnalyticService m_AnalyticService;
#endif //ANALYTIC_ENABLED
#if !GAME_FINAL
        private readonly DebugHelperService _debugHelperService;
#endif //!GAME_FINAL
        private float analyticsSceneStarted;
        private bool _blockClick;
        private bool m_LoadingNewBg;
        
        private ScreenSceneScriptableObject _currentSceneSo;
        private ScreenPart _currentPartSo;

        private Coroutine _changeBgRoutine;

        public void Initialize()
        {
            m_inputService.ForceBlockInput(true);
            CurrentPart = SaveService.GetPart;
            CurrentScene = SaveService.GetScene;
            
            _characterService.HideAllCharactersInstant();
            _screenTextService.HideText();
            _chooseWindowService.SetActive(false);
            _cameraActionService.ChangeVisible(false);
            
            _bgService.Show(SaveService.GetCurrentBg(), null);
            
            GameModel.IsGamePlaying = true;
            DemoAnalytics.SetPaused(false);
            analyticsSceneStarted = DemoAnalytics.ActiveSeconds;
            DemoAnalytics.Track("GameplayEntered", $"GameplayEntered:{CurrentScene}", data:
                new Dictionary<string, object> { { "SceneID", CurrentScene }, { "PartIndex", CurrentPart } });
            
            if (CurrentScene == "scene_0_0" && CurrentPart == 0)
            {
#if ANALYTIC_ENABLED
                m_AnalyticService.ReportEvent(new StartSceneAnalyticEvent("scene_0_0"));
#endif
                _coroutineHelper.StartCoroutine(FirstInit());
                return;
            }
            
            _audioSystemService.StarPlayMusicOnLoop(MusicType.EMBIENT_SLOW);
            _fadeService.FadeOut(GlobalConstant.DEFAULT_FADE_DURATION, () =>
            {
                m_inputService.ForceBlockInput(false);
                ShowScene();
            });
        }

        IEnumerator FirstInit()
        {
            _screenPartNextDialogButton.Visible = false;

            _currentSceneSo = GameModel.GetScene(CurrentScene);
            _bgService.Show(_currentSceneSo.ChangeBackGround.bgEnum, null);

            yield return new WaitForSeconds(1.0f);
            
            _audioSystemService.StarPlayMusicOnLoop(MusicType.RADIO_COPS);
            yield return GameNameAnimation.Inst.StartAnima();
            
            yield return new WaitForSeconds(0.5f);
            
            _audioSystemService.StarPlayMusicOnLoop(MusicType.RADIO_CHANGE);
            _audioSystemService.AddQueueClipToLoop(MusicType.NEBO);
            _audioSystemService.AddQueueClipToLoop(MusicType.EMBIENT_SLOW);
            
            yield return new WaitForSeconds(2.0f);
            
            _fadeService.FadeOut(8.0f);
            
            yield return new WaitForSeconds(8.0f);
            
            m_inputService.ForceBlockInput(false);
            ShowScene();
        }

        private void ClickNextButton()
        {
#if ANALYTIC_ENABLED
            m_AnalyticService.ReportEvent(new InputTypeUsedAnalyticEvent(InputTypeUsed.ARROW_UI_CLICK));
#endif
            ShowNextPart();
        }

        private readonly GamePlayCanvas _canvas;
        private string _pendingScene;

        private void ContinueAfterSpecial(string key)
        {
            if (!_canvas.IsInfoOpen)
            {
                ShowNextScene(key);
                return;
            }

            // Keep the last line on screen. Its end actions and special have already run.
            _pendingScene = key;
            if (CurrentPart == _currentSceneSo.ScreenParts.Length && CurrentPart > 0)
                CurrentPart--;
            _blockClick = false;
        }

        private void ShowNextScene(string key, int part = 0)
        {
            _pendingScene = null;
            DemoAnalytics.Track("SceneTime", $"SceneTime:{CurrentScene}", DemoAnalytics.ActiveSeconds - analyticsSceneStarted,
                new Dictionary<string, object> { { "SceneID", CurrentScene },
                    { "ActiveSeconds", DemoAnalytics.ActiveSeconds - analyticsSceneStarted } });
            analyticsSceneStarted = DemoAnalytics.ActiveSeconds;
            CurrentScene = key;
            CurrentPart = part;
            
            SaveService.SaveScene(CurrentScene);
            SaveService.SavePart(CurrentPart);
            
#if ANALYTIC_ENABLED
            m_AnalyticService.ReportEvent(new StartSceneAnalyticEvent(key));
#endif //ANALYTIC_ENABLED
#if GAME_DEMO
            if (key == GlobalConstant.LAST_DEMO_SCENE_KEY)
            {
#if ANALYTIC_ENABLED
                m_AnalyticService.ReportEvent(new EndDemoAnalyticEvent());
#endif //ANALYTIC_ENABLED
                Debug.Log("You have finished a demo of this game, the full game will be realized soon...");
                
                _characterService.HideAllCharacters();
                _screenTextService.HideText();
                _chooseWindowService.SetActive(false);
                _cameraActionService.ChangeVisible(false);
                
                _sceneService.EndDemoScene();
                GameModel.IsGamePlaying = false;
                return;
            }
#endif//GAME_DEMO
            _characterService.HideAllCharacters();
            _screenTextService.HideText();
            _chooseWindowService.SetActive(false);
            _cameraActionService.ChangeVisible(false);

            ScreenSceneScriptableObject currentSceneSo = GameModel.GetScene(CurrentScene);
            
            if (currentSceneSo.ChangeBackGround.enable)
            {
                _screenPartNextDialogButton.Visible = false;
                m_LoadingNewBg = true;
                _bgService.Show(currentSceneSo.ChangeBackGround.bgEnum, () =>
                {
                    m_LoadingNewBg = false;
                    ShowScene();
                });
                return;
            }
            
            ShowScene();
        }

        private void ShowScene()
        {
            _currentSceneSo = GameModel.GetScene(CurrentScene);
            
            if(_currentSceneSo.ActionsType != null)
            {
                foreach (var actionType in _currentSceneSo.ActionsType)
                {
                    _actionScreenService.Action(actionType);
                }
            }
            
            if(_currentSceneSo.StatusSetter.Enable)
            {
                foreach (var statusesValue in _currentSceneSo.StatusSetter.StatusesValues)
                {
                    SaveService.SetStatusValue(statusesValue.status, statusesValue.value);
                }
            }

            if (_currentSceneSo.CountSetter.Enable)
            {
                int count = SaveService.GetIntValue(_currentSceneSo.CountSetter.Type);
                count += _currentSceneSo.CountSetter.Count;
                
                Debug.Log($"{_currentSceneSo.CountSetter.Type} = {count}");
                SaveService.SetIntValue(_currentSceneSo.CountSetter.Type, count);
            }

            // A save made before a slide was removed can point past the last line.
            int last = _currentSceneSo.ScreenParts.Length - 1;
            if (last >= 0 && CurrentPart > last)
            {
                CurrentPart = last;
                SaveService.SavePart(last);
            }
            ShowPart();
        }

        private void ShowNextPart()
        {
            if(_blockClick || _canvas.BlocksDialogueInput
               || !GameModel.IsGamePlaying 
               || _chooseWindowService.IsActive 
               || _currentPartSo == null 
               || m_LoadingNewBg)
            {
                return;
            }
            
            if (_pendingScene != null)
            {
                ShowNextScene(_pendingScene);
                return;
            }

            if(_currentPartSo.ActionsTypeEnd != null)
            {
                foreach (var actionType in _currentPartSo.ActionsTypeEnd)
                {
                    _actionScreenService.Action(actionType);
                }
            }
            
            CurrentPart++;
            _blockClick = true;

            if (CurrentPart >= _currentSceneSo.ScreenParts.Length )
            {
#if ANALYTIC_ENABLED
                m_AnalyticService.ReportEvent(new EndSceneAnalyticEvent(_currentSceneSo.SceneKey));
#endif
                ChooseNextScene();
                return;
            }
            
            ShowPart();
            
            SaveService.SavePart(CurrentPart);
        }

        private void ForceShowNextPart()
        {
            if (_canvas.BlocksDialogueInput) return;
            if (_pendingScene != null)
            {
                ShowNextScene(_pendingScene);
                return;
            }

            if(_currentPartSo.ActionsTypeEnd != null)
            {
                foreach (var actionType in _currentPartSo.ActionsTypeEnd)
                {
                    _actionScreenService.Action(actionType);
                }
            }
            
            Debug.Log($"SHOW next: {CurrentPart}");
            CurrentPart++;

            if (CurrentPart >= _currentSceneSo.ScreenParts.Length )
            {
                Debug.Log($"End scene: {_currentSceneSo.SceneKey}");
#if ANALYTIC_ENABLED
                m_AnalyticService.ReportEvent(new EndSceneAnalyticEvent(_currentSceneSo.SceneKey));
#endif
                ChooseNextScene();
                return;
            }
            
            ShowPart();
            
            SaveService.SavePart(CurrentPart);
        }
        
        private void ShowPart()
        {
            if (_currentSceneSo.ScreenParts.Length == 0)
            {
                Debug.Log($"End scene: {_currentSceneSo.SceneKey}");
#if ANALYTIC_ENABLED
                m_AnalyticService.ReportEvent(new EndSceneAnalyticEvent(_currentSceneSo.SceneKey));
#endif
                ChooseNextScene();
                return;
            }

            if (CurrentPart >= _currentSceneSo.ScreenParts.Length) return;
            
            _currentPartSo = _currentSceneSo.ScreenParts[CurrentPart];
            OnOpenPart?.Invoke(CurrentPart);
                
            if(_currentPartSo.ActionsType != null)
            {
                foreach (var actionType in _currentPartSo.ActionsType)
                {
                    _actionScreenService.Action(actionType);
                }
            }
                
            _audioSystemService.PlayShotSound(_currentPartSo.MusicTypeOnStart);

            if(_currentPartSo.StatusSetter.Enable)
            {
                foreach (var statusesValue in _currentPartSo.StatusSetter.StatusesValues)
                {
                    SaveService.SetStatusValue(statusesValue.status, statusesValue.value);
                }
            }
                
#if !GAME_FINAL
            _debugHelperService.ShowCharacterName(_currentPartSo.Image);
#endif
            _characterService.ShowCharacter(_currentPartSo.Position, _currentPartSo.Image);

            string key = $"{_currentScene}_part_{CurrentPart + 1}";
            string showText = TranslatorService.GetText(key);
            _screenPartNextDialogButton.Visible = true;
            _screenTextService.SetText(_currentPartSo.CharacterName, showText, _currentPartSo.EndOfText);
                
            _blockClick = true;
        }

        private void ChooseNextScene()
        {
            switch (_currentSceneSo.NextScenes.Length)
            {
                case 0:
                    _sceneService.LoadEndGame();
                    GameModel.IsGamePlaying = false;
                    break;
                
                case 1:
                {
                    NextScene nextScene = _currentSceneSo.NextScenes[0];
                    string nexSceneKey = nextScene.Scene.SceneKey;
                
                    if (nextScene.specialDependent.enable)
                    {
                        foreach (var scriptableObject in nextScene.specialDependent.special)
                        {
                            m_diContainer.Inject(scriptableObject);
                            scriptableObject.SetService = _screenPartsServiceFacade;
                            if (scriptableObject.Check())
                            {
                                nexSceneKey = scriptableObject.NextScene.Scene.SceneKey;
                            }
                        }
                    }
                
                    ContinueAfterSpecial(nexSceneKey);
                    break;
                }
                
                case > 1:
                    Choose();
                    break;
            }
        }

        private void Choose()
        {
            _characterService.HideAllCharacters();
            _screenTextService.HideText();
            _cameraActionService.ChangeVisible(_currentSceneSo.IsActiveCamera);
            
            string key = $"{_currentScene}_part_{CurrentPart}";
            string showText = TranslatorService.GetText(key);

            ShouldReceiveInput = false;
            _screenPartNextDialogButton.Visible = false;
            
            _chooseWindowService.SetChooses(
                PrepareList(false, out bool isCameraAfter), 
                showText, 
                isCameraAfter);
        }

        private void TakePhoto()
        {
            DemoAnalytics.Track("CameraUsed", $"CameraUsed:{CurrentScene}");
            _characterService.HideAllCharacters();
            _screenTextService.HideText();
            
            string key = $"{_currentScene}_part_{CurrentPart}";
            string showText = TranslatorService.GetText(key);
            
            _chooseWindowService.SetChooses(
                PrepareList(true, out bool isCameraAfter), 
                showText, 
                isCameraAfter);
        }

        private NextScene[] PrepareList(bool isCamera, out bool isCameraAfter)
        {
            ChoosesList choosesList = 
                SaveService.GetListFromJson(_currentSceneSo.SceneKey, out bool isFirstInit);
            
            int count = 0;
            
            if (isFirstInit)
            {
                int countChooses = _currentSceneSo.NextScenes.Length;
                
                choosesList.blockKey = _currentSceneSo.SceneKey;
                choosesList.chooseKeys = new string[countChooses];
                choosesList.chooseStatus = new bool[countChooses];
                choosesList.isUseCamera = isCamera;
                
                for (int i = 0; i < countChooses; i++)
                {
                    choosesList.chooseKeys[i] = _currentSceneSo.NextScenes[i].Scene.SceneKey;
                    choosesList.chooseStatus[i] = false;
                }
                
                SaveService.SetChoosesList(_currentSceneSo.SceneKey, choosesList);
            }

            if (choosesList.isUseCamera)
            {
                isCamera = true;
            }
            else
            {
                choosesList.isUseCamera = isCamera;
                SaveService.SetChoosesList(_currentSceneSo.SceneKey, choosesList);
            }
            
            
            List<NextScene> nextScenes = new();

            foreach (var nextScene in _currentSceneSo.NextScenes)
            {
                nextScenes.Add(nextScene);

                bool isRemove = false;
                
                if (nextScene.statusDependent.enable)
                {
                    bool result = true;
                    
                    foreach (var statusValue in nextScene.statusDependent.statusesValues)
                    {
                        bool status = SaveService.GetStatusValue(statusValue.status);
                        result &= status == statusValue.value;
                    }
                    isRemove = !result;
                    
                }
                
                if (nextScene.cameraDependent.enable)
                {
                    if(isCamera)
                        isRemove |= !nextScene.cameraDependent.visibleOnPhoto;
                    else
                        isRemove |= !nextScene.cameraDependent.visibleOutPhoto;
                }
                
                if (nextScene.exclusionDependent.enable)
                {
                    isRemove |= choosesList.chooseStatus[count];
                }
                
                if (nextScene.findDependent.enable)
                {
                    bool result = true;
                    
                    foreach (var statusValue in nextScene.findDependent.statusesValues)
                    {
                        bool status = SaveService.GetStatusValue(statusValue.status);
                        result &= status == statusValue.value;
                    }

                    isRemove |= result;
                }

                if (isRemove) nextScenes.Remove(nextScene);

                count++;
            }

            isCameraAfter = isCamera;
            return nextScenes.ToArray();
        }

        private void OnChooseClick(NextScene chooseScene)
        {
#if ANALYTIC_ENABLED
            int nextSceneIndex = _currentSceneSo.NextScenes.IndexOf(chooseScene);
            m_AnalyticService.ReportEvent(new ChooseCompleteAnalyticEvent(CurrentScene, nextSceneIndex));
#endif
            string nexSceneKey = chooseScene.Scene.SceneKey;
            
            if (chooseScene.exclusionDependent.enable)
            {
                SaveService.SetChoose(_currentSceneSo.SceneKey, chooseScene.Scene.SceneKey);
            }

            ShouldReceiveInput = true;

            // if (chooseScene.findDependent.enable)
            // {
            //     bool result = true;
            //         
            //     foreach (var statusValue in chooseScene.findDependent.statusesValues)
            //     {
            //         bool status = SaveService.GetStatusValue(statusValue.status);
            //         result &= status == statusValue.value;
            //     }
            //     
            //     if(result)
            //     {
            //         Choose();
            //         _actionScreenService.Action(ActionType.ALL_ITEM_WAS_FOUND);
            //         return;
            //     }
            // }

            if (chooseScene.specialDependent.enable)
            {
                foreach (var scriptableObject in chooseScene.specialDependent.special)
                {
                    if (scriptableObject.Check())
                    {
                        nexSceneKey = scriptableObject.NextScene.Scene.SceneKey;
                    }
                }
            }
            
            ContinueAfterSpecial(nexSceneKey);
        }

        private void OnEndTyping()
        {
            _blockClick = false;
        }

        public void OnInputAction(InputAction inputAction)
        {
            if (_blockClick)
            {
                return;
            }
            
            if (inputAction == InputAction.SPACE)
            {
#if ANALYTIC_ENABLED
                m_AnalyticService.ReportEvent(new InputTypeUsedAnalyticEvent(InputTypeUsed.KEBOARD_CLICK));
#endif
                ShowNextPart();
            }
            
            if (inputAction == InputAction.LEFT_MOUSE && SaveService.DialogKeyboardMouseEnabled)
            {
#if ANALYTIC_ENABLED
                m_AnalyticService.ReportEvent(new InputTypeUsedAnalyticEvent(InputTypeUsed.MOUSE_CLICK));
#endif
                ShowNextPart();
            }
        }

        public bool ShouldReceiveInput { get; set; }

        public void Dispose()
        {
            m_inputService.RemoveListener(this);
            
            _screenTextService.OnEndTyping -= OnEndTyping;
            _chooseWindowService.OnChoose -= OnChooseClick;
            _cameraActionService.OnTakePhoto -= TakePhoto;
            _screenPartNextDialogButton.OnClickButton -= ClickNextButton;
            _screenPartsServiceFacade.OnPlayNextPart -= ForceShowNextPart;
            _screenPartsServiceFacade.OnPlayNextScene -= ShowNextScene;
        }
    }
}
