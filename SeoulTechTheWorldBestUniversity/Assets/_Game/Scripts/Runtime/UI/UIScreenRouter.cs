using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.UI
{
    public sealed class UIScreenRouter : MonoBehaviour
    {
        [SerializeField] private UIScreenPanel[] panels;
        private bool received;
        private bool started;
        public UiScreen Current {get;private set;}
        private void Awake()
        {
            var found=new HashSet<UiScreen>();
            if(panels!=null)foreach(var panel in panels)
            {
                if(panel==null||panel.Screen==UiScreen.None||!found.Add(panel.Screen)||
                    (panel.Screen!=UiScreen.Hud&&panel.Screen!=UiScreen.Pause&&panel.Screen!=UiScreen.Menu&&panel.Screen!=UiScreen.Result))
                {Invalid();return;}
            }
            // T16 requires HUD and Pause. T21 supplies Menu and Result without changing this router.
            if(!found.Contains(UiScreen.Hud)||!found.Contains(UiScreen.Pause)){Invalid();return;}
            Apply(UiScreen.None);
        }
        private void Invalid(){Debug.LogError("[UI] Missing or duplicate screen panels.",this);enabled=false;}
        private void OnEnable()
        {
            if(!enabled)return;
            EventManager.StateChanged+=Changed;
            if(started&&GameManager.Instance!=null)Apply(UiScreenRules.Resolve(GameManager.Instance.State));
        }
        private void OnDisable(){EventManager.StateChanged-=Changed;}
        private void Start()
        {
            started=true;
            if(received)return;
            if(GameManager.Instance!=null)Apply(UiScreenRules.Resolve(GameManager.Instance.State));
            else {Debug.LogWarning("[UI] No initial StateChanged; showing Menu.",this);Apply(UiScreen.Menu);}
        }
        private void Changed(GameState from,GameState to){received=true;Apply(UiScreenRules.Resolve(to));}
        private void Apply(UiScreen screens)
        {
            Current=screens;if(panels==null)return;
            foreach(var panel in panels)if(panel!=null)panel.SetVisible((screens&panel.Screen)!=0);
        }
    }
}
