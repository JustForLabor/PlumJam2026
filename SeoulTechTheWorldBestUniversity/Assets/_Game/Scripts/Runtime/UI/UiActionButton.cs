using Game.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Game.UI
{
    public enum UiAction { FireNow=0,Skill=1,Pause=2,Resume=3,Restart=4,Menu=5 }
    [RequireComponent(typeof(Button))]
    public sealed class UiActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private UiAction action;
        [SerializeField,Min(0)] private int slot;
        private Button button;
        private Vector3 baseScale;
        private bool pressed;
        public UiAction Action=>action;
        public int Slot=>slot;
        private void Awake(){button=GetComponent<Button>();baseScale=transform.localScale;if(!System.Enum.IsDefined(typeof(UiAction),action)||slot<0){Debug.LogError("[UI] Invalid button action.",this);enabled=false;}}
        private void OnEnable(){if(enabled)button.onClick.AddListener(Clicked);EventManager.RoundStarted+=ResetPress;}
        private void OnDisable(){if(button!=null)button.onClick.RemoveListener(Clicked);EventManager.RoundStarted-=ResetPress;ResetPress();}
        public void OnPointerDown(PointerEventData data)
        {
            if(data.button!=PointerEventData.InputButton.Left||!button.IsInteractable())return;
            pressed=true;transform.localScale=baseScale*.95f;
        }
        public void OnPointerUp(PointerEventData data){if(data.button==PointerEventData.InputButton.Left)pressed=false;}
        public void OnPointerExit(PointerEventData data){pressed=false;}
        private void Update()
        {
            if(!button.IsInteractable()){ResetPress();return;}
            if(!pressed)transform.localScale=Vector3.MoveTowards(transform.localScale,baseScale,baseScale.magnitude*Time.unscaledDeltaTime);
        }
        private void ResetPress(){pressed=false;transform.localScale=baseScale;}
        private void Clicked()
        {
            switch(action)
            {
                case UiAction.FireNow:EventManager.RaiseFireNowRequested();break;
                case UiAction.Skill:EventManager.RaiseSkillRequested(slot);break;
                case UiAction.Pause:EventManager.RaisePauseRequested();break;
                case UiAction.Resume:EventManager.RaiseResumeRequested();break;
                case UiAction.Restart:EventManager.RaiseRestartRequested();break;
                case UiAction.Menu:EventManager.RaiseMenuRequested();break;
            }
        }
    }
}
