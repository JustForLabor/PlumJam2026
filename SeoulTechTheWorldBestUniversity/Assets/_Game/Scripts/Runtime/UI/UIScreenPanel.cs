using UnityEngine;

namespace Game.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIScreenPanel : MonoBehaviour
    {
        [SerializeField] private UiScreen screen=UiScreen.Hud;
        private CanvasGroup group;
        public UiScreen Screen=>screen;
        public bool IsVisible {get;private set;}
        private void Awake(){group=GetComponent<CanvasGroup>();}
        public void SetVisible(bool visible)
        {
            if(group==null)group=GetComponent<CanvasGroup>();
            IsVisible=visible;group.alpha=visible?1f:0f;group.interactable=visible;group.blocksRaycasts=visible;
        }
    }
}
