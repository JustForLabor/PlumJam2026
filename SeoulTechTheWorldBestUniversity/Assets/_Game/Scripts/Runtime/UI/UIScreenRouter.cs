using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.UI
{
    // 10/29 패배 연출: GameOver가 되면 결과 화면을 바로 띄우지 않고 DefeatPresentationFinished(포대 패배 연출 끝)를 기다린다.
    // 연출이 없는 씬(개인 씬 등)에서도 결과가 뜨도록 resultFallbackSeconds(unscaled)가 지나면 띄운다.
    public sealed class UIScreenRouter : MonoBehaviour
    {
        [SerializeField] private UIScreenPanel[] panels;
        [Tooltip("패배 연출 끝 신호를 기다리는 최대 시간(초, unscaled). 0이면 기다리지 않고 바로 결과 화면")]
        [SerializeField, Min(0f)] private float resultFallbackSeconds = 3f;
        private bool received;
        private bool started;
        private bool waitingResult;
        private float resultDeadline;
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
            EventManager.DefeatPresentationFinished+=ShowResult;
            if(started&&GameManager.Instance!=null)Apply(UiScreenRules.Resolve(GameManager.Instance.State));
        }
        private void OnDisable(){EventManager.StateChanged-=Changed;EventManager.DefeatPresentationFinished-=ShowResult;waitingResult=false;}
        private void Update(){if(waitingResult&&Time.unscaledTime>=resultDeadline)ShowResult();}
        private void ShowResult(){if(!waitingResult)return;waitingResult=false;Apply(UiScreen.Result);}
        private void Start()
        {
            started=true;
            if(received)return;
            if(GameManager.Instance!=null)Apply(UiScreenRules.Resolve(GameManager.Instance.State));
            else {Debug.LogWarning("[UI] No initial StateChanged; showing Menu.",this);Apply(UiScreen.Menu);}
        }
        private void Changed(GameState from,GameState to)
        {
            received=true;
            UiScreen screens=UiScreenRules.Resolve(to);
            waitingResult=screens==UiScreen.Result&&resultFallbackSeconds>0f;
            if(waitingResult){resultDeadline=Time.unscaledTime+resultFallbackSeconds;Apply(UiScreen.None);return;}
            Apply(screens);
        }
        private void Apply(UiScreen screens)
        {
            Current=screens;if(panels==null)return;
            foreach(var panel in panels)if(panel!=null)panel.SetVisible((screens&panel.Screen)!=0);
        }
    }
}
