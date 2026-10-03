using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class FireGaugeView : MonoBehaviour
    {
        [SerializeField] private Image fill;
        private readonly FireGauge gauge=new FireGauge();
        private void Awake(){if(UiBindings.Required(this,fill))fill.fillAmount=0f;}
        private void OnEnable(){if(enabled)EventManager.FireTimerReset+=Begin;}
        private void OnDisable(){EventManager.FireTimerReset-=Begin;}
        public void Begin(float interval)
        {
            if(!enabled)return;if(!gauge.TryBegin(interval)){Debug.LogWarning("[UI] Invalid fire interval ignored.",this);return;}
            fill.fillAmount=gauge.Remaining01;
        }
        private void Update(){gauge.Tick(Time.deltaTime);fill.fillAmount=gauge.Remaining01;}
    }
}
