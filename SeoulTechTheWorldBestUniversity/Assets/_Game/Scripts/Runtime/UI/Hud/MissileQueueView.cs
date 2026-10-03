using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MissileQueueView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        private CanvasGroup group;
        private void Awake(){group=GetComponent<CanvasGroup>();if(UiBindings.Required(this,label))SetCount(0);}
        private void OnEnable(){if(enabled)EventManager.MissileQueueChanged+=SetCount;}
        private void OnDisable(){EventManager.MissileQueueChanged-=SetCount;}
        public void SetCount(int waiting){if(!enabled)return;group.alpha=waiting>0?1f:0f;group.interactable=group.blocksRaycasts=false;label.text=waiting>0?"대기 "+NumberFormat.Compact(waiting):"";}
    }
}
