using UnityEngine;

namespace Game.UI
{
    internal static class UiBindings
    {
        internal static bool Required(MonoBehaviour owner, params Object[] values)
        {
            foreach(var value in values)if(value==null)
            {Debug.LogError("[UI] Missing reference on "+owner.GetType().Name,owner);owner.enabled=false;return false;}
            return true;
        }
    }
}
