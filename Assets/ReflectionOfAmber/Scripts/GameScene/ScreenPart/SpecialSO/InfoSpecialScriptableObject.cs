using UnityEngine;
using Zenject;

namespace ReflectionOfAmber.Scripts.GameScene.ScreenPart.SpecialSO
{
    [CreateAssetMenu(
        fileName = "Info SO", 
        menuName = "Frog Croaked Team/Special/Create 'Info SO'", 
        order = 0)]
    
    public class InfoSpecialScriptableObject : SpecialScriptableObjectBase
    {
        [SerializeField] private InfoPage[] pages;
        
        [Inject] 
        private InfoDescription.Factory m_infoDescriptionFactory;
        
        public override bool Check()
        {
            InfoDescription infoDesc = m_infoDescriptionFactory.Create();
            infoDesc.SetInfoDescription(pages);
            
            return true;
        }
    }
}