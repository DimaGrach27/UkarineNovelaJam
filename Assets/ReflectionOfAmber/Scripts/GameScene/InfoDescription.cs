using System.Collections;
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
        [SerializeField] 
        private TextMeshProUGUI text;
        
        [SerializeField] 
        private ClickHelper clickHelper;
        
        [SerializeField] 
        private GameObject m_cameraIcon;
        
        private GamePlayCanvas _canvas;
        private bool _open;
        
        private List<string> _texts;
        private Coroutine _delayWait;
        
        private bool _isReadyToClick;
        private bool _isTyping;

        private InputService m_inputService;
        
        [Inject]
        public void Construct(InputService inputService, GamePlayCanvas canvas)
        {
            m_inputService = inputService;
            _canvas = canvas;
        }
        
        private void Awake()
        {
            clickHelper.OnClick += OnPointerClick;
        }

        public void SetInfoDescription(TranslatorKeys[] textsShow, bool showCameraIcon)
        {
            if (textsShow == null || textsShow.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            if (!_open)
            {
                _open = true;
                _canvas.OpenInfo();
                m_inputService.ForceRedirectInput(this);
            }
            m_cameraIcon.SetActive(showCameraIcon);
            _texts = new List<string>();
            
            foreach (var textShowKey in textsShow)
            {
                string textShow = TranslatorService.GetText(textShowKey);
                _texts.Add(textShow);
            }
            
            if (_texts.Count > 0)
            {
                if(_delayWait != null)
                    StopCoroutine(_delayWait);
                _delayWait = StartCoroutine(TypingRoutine());
            }
        }
        
        private void OnPointerClick()
        {
            if (!_open) return;
            if (_isTyping)
            {
                if(_delayWait != null)
                    StopCoroutine(_delayWait);
                
                text.text = _texts[0];
                _texts.RemoveAt(0);
                _isReadyToClick = true;
                _isTyping = false;
                return;
            }
            
            if(!_isReadyToClick) return;
            
            if (_texts.Count > 0)
            {
                if(_delayWait != null)
                    StopCoroutine(_delayWait);
                _delayWait = StartCoroutine(TypingRoutine());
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
            m_inputService.RemoveForceRedirected(this);
            if (_canvas != null) _canvas.CloseInfo();
        }
        
        
        private IEnumerator TypingRoutine()
        {
            _isReadyToClick = false;
            _isTyping = true;
            string resultText = "";

            foreach (char symbol in _texts[0])
            {
                resultText += symbol;
                text.text = resultText;
                // yield return new WaitForSeconds(GlobalConstant.TYPING_SPEED);
            }
            
            yield return null;

            _texts.RemoveAt(0);
            _isReadyToClick = true;
            _isTyping = false;
        }

        public void OnInputAction(InputAction inputAction)
        {
            if (inputAction == InputAction.SPACE)
            {
                OnPointerClick();
            }
        }
        
        public bool ShouldReceiveInput { get; set; } = true;

        public class Factory : PlaceholderFactory<InfoDescription> { }
    }
}