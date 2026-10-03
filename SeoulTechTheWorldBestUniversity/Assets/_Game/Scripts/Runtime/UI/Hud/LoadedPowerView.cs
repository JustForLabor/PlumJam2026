using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public sealed class LoadedPowerView : MonoBehaviour
    {
        [SerializeField] private InterfaceRef<IPowerFormula> powerFormula;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject emptyGridIcon;
        private IPowerFormula formula;
        public int Level{get;private set;}
        private void Awake(){formula=powerFormula.Value;if(formula==null){Debug.LogError("[UI] Missing IPowerFormula.",this);enabled=false;return;}UiBindings.Required(this,label,emptyGridIcon);}
        private void OnEnable(){if(!enabled)return;EventManager.LoadedLevelChanged+=SetLevel;formula.Changed+=Recompute;Recompute();}
        private void OnDisable(){EventManager.LoadedLevelChanged-=SetLevel;if(formula!=null)formula.Changed-=Recompute;}
        public void SetLevel(int level){Level=Mathf.Max(0,level);if(enabled)Recompute();}
        private void Recompute()
        {
            bool loaded=Level>0;emptyGridIcon.SetActive(!loaded);label.enabled=loaded;
            label.text=loaded?NumberFormat.Compact(formula.PowerOf(Level)):"";
        }
    }
}
