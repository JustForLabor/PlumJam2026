using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class FireNowButtonView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Graphic flashTarget;
        [SerializeField] private Color flashColor=Color.white;
        [SerializeField,Min(0.01f)] private float flashSeconds=0.2f;
        private Color original;
        private float until;
        private bool flashing;
        private void Awake(){if(UiBindings.Required(this,button,flashTarget))original=flashTarget.color;}
        private void OnEnable(){if(!enabled)return;EventManager.FireNowAvailabilityChanged+=SetAvailable;EventManager.Misfired+=FlashMisfire;}
        private void OnDisable(){EventManager.FireNowAvailabilityChanged-=SetAvailable;EventManager.Misfired-=FlashMisfire;if(flashTarget!=null)flashTarget.color=original;flashing=false;}
        public void SetAvailable(bool available){if(enabled)button.interactable=available;}
        public void FlashMisfire(){if(!enabled)return;flashTarget.color=flashColor;until=Time.unscaledTime+flashSeconds;flashing=true;}
        private void Update(){if(flashing&&Time.unscaledTime>=until){flashing=false;flashTarget.color=original;}}
    }
}
