using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class SkillButtonView : MonoBehaviour
    {
        [SerializeField,Min(0)] private int slot;
        [SerializeField] private Image cooldownFill;
        [SerializeField] private InterfaceRef<ISkillStatus> status;
        private ISkillStatus provider;
        private Button button;
        public int Slot=>slot;
        private void Awake(){button=GetComponent<Button>();provider=status.Value;UiBindings.Required(this,cooldownFill);}
        private void Update(){button.interactable=provider==null||provider.IsUsable(slot);SetCooldown01(provider==null?0f:provider.CooldownRemaining01(slot));}
        public void SetCooldown01(float value){if(enabled)cooldownFill.fillAmount=Mathf.Clamp01(value);}
    }
}
