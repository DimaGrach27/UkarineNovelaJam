using TMPro;
using UnityEngine;

namespace ReflectionOfAmber.Scripts.DebugHelper
{
    public class DebugHelperService : MonoBehaviour
    {
        [SerializeField] 
        private TextMeshProUGUI debugShowSceneId;
        [SerializeField] 
        private TextMeshProUGUI debugShowPartCount;
        [SerializeField] 
        private TextMeshProUGUI debugCurrentBgName;
        [SerializeField] 
        private TextMeshProUGUI debugCurrentCharacterName;
        [SerializeField] 
        public DebugOpenSceneService debugOpenSceneService;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        // [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void ShowSceneId(string sceneId)
        {
            string show = $"Scene id: [{sceneId}]";
            debugShowSceneId.text = show;
        }
        
        // [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public void ShowPartCount(int part)
        {
            part++;
            string show = $"Part: {part:00}";
            debugShowPartCount.text = show;
        }
        
        public void ShowBgName(Sprite bgName)
        {
            string bgSpriteName = bgName ? bgName.name : "";

            string show = $"BG: {bgSpriteName}";
            debugCurrentBgName.text = show;
        }
        
        public void ShowCharacterName(Sprite characterName)
        {
            string spriteName = characterName ? characterName.name : "";
            string show = $"Character: {spriteName}";
            debugCurrentCharacterName.text = show;
        }
    }
}