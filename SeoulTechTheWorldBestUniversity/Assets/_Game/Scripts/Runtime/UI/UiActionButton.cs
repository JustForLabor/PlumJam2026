using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public enum UiAction { FireNow=0,Skill=1,Pause=2,Resume=3,Restart=4,Menu=5 }
    [RequireComponent(typeof(Button))]
    public sealed class UiActionButton : MonoBehaviour
    {
        [SerializeField] private UiAction action;
        [SerializeField,Min(0)] private int slot;
        private Button button;
        public UiAction Action=>action;
        public int Slot=>slot;
        private void Awake(){button=GetComponent<Button>();if(!System.Enum.IsDefined(typeof(UiAction),action)||slot<0){Debug.LogError("[UI] Invalid button action.",this);enabled=false;}}
        private void OnEnable(){if(enabled)button.onClick.AddListener(Clicked);}
        private void OnDisable(){if(button!=null)button.onClick.RemoveListener(Clicked);}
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
