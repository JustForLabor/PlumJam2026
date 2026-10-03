#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI
{
    // Only this personal-scene driver publishes synthetic events owned by other modules.
    [DefaultExecutionOrder(-50)]
    public sealed class DebugEventPanel : MonoBehaviour
    {
        [SerializeField] private FakePowerFormula formula;
        [SerializeField] private TMP_Text hint;
        [SerializeField,Min(1)] private int maxHearts=5;
        private int hearts=5,wave=1,waiting,baseDamage=1;
        private bool available=true;
        private GameState state=GameState.Boot;
        private void Awake()
        {
            if(!gameObject.scene.name.StartsWith("Scene_")||formula==null||maxHearts<1)
            {Debug.LogError("[UI] DebugEventPanel requires a personal Scene_ scene and FakePowerFormula.",this);enabled=false;}
        }
        private void OnEnable()
        {
            if(!enabled)return;
            EventManager.FireNowRequested+=Fire;EventManager.SkillRequested+=Skill;EventManager.PauseRequested+=Pause;
            EventManager.ResumeRequested+=Resume;EventManager.RestartRequested+=Restart;EventManager.MenuRequested+=Menu;
            EventManager.StateChanged+=StateHint;
        }
        private void OnDisable()
        {
            EventManager.FireNowRequested-=Fire;EventManager.SkillRequested-=Skill;EventManager.PauseRequested-=Pause;
            EventManager.ResumeRequested-=Resume;EventManager.RestartRequested-=Restart;EventManager.MenuRequested-=Menu;
            EventManager.StateChanged-=StateHint;
        }
        private void Start()
        {
            hearts=maxHearts;EventManager.RaiseHealthChanged(hearts,maxHearts);EventManager.RaiseWaveStarted(wave,false);
            EventManager.RaiseLoadedLevelChanged(5);EventManager.RaiseFireNowAvailabilityChanged(available);
            EventManager.RaiseMissileQueueChanged(0);SetState(GameState.Playing);
            if(hint!=null)hint.text="HUD 검증\n[ ] 하트 · W/B 웨이브\n0~7 장전 · P 기본 위력\nT/Y 발사 게이지 · Q/E 대기\nA 발사 가능 · M 불발\nF1~F4 상태 · R 결과";
        }
        private void SetState(GameState to){var from=state;state=to;EventManager.RaiseStateChanged(from,to);}
        private void StateHint(GameState from,GameState to){if(hint!=null)hint.enabled=to==GameState.Playing;}
        private void Update()
        {
            var k=Keyboard.current;if(k==null)return;
            if(k.leftBracketKey.wasPressedThisFrame){hearts=Mathf.Max(0,hearts-1);EventManager.RaiseHealthChanged(hearts,maxHearts);}
            if(k.rightBracketKey.wasPressedThisFrame){hearts=Mathf.Min(maxHearts,hearts+1);EventManager.RaiseHealthChanged(hearts,maxHearts);}
            if(k.wKey.wasPressedThisFrame)EventManager.RaiseWaveStarted(++wave,false);
            if(k.bKey.wasPressedThisFrame)EventManager.RaiseWaveStarted(wave,true);
            if(k.digit0Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(0);
            if(k.digit1Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(1);
            if(k.digit2Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(2);
            if(k.digit3Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(3);
            if(k.digit4Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(4);
            if(k.digit5Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(5);
            if(k.digit6Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(6);
            if(k.digit7Key.wasPressedThisFrame)EventManager.RaiseLoadedLevelChanged(7);
            if(k.pKey.wasPressedThisFrame){baseDamage=baseDamage==1?2:1;formula.SetBase(baseDamage);}
            if(k.tKey.wasPressedThisFrame)EventManager.RaiseFireTimerReset(3f);
            if(k.yKey.wasPressedThisFrame)EventManager.RaiseFireTimerReset(1f);
            if(k.qKey.wasPressedThisFrame)EventManager.RaiseMissileQueueChanged(waiting=Mathf.Max(0,waiting-1));
            if(k.eKey.wasPressedThisFrame)EventManager.RaiseMissileQueueChanged(++waiting);
            if(k.aKey.wasPressedThisFrame)EventManager.RaiseFireNowAvailabilityChanged(available=!available);
            if(k.mKey.wasPressedThisFrame)EventManager.RaiseMisfired();
            if(k.f1Key.wasPressedThisFrame)SetState(GameState.Menu);
            if(k.f2Key.wasPressedThisFrame)SetState(GameState.Playing);
            if(k.f3Key.wasPressedThisFrame)SetState(GameState.Paused);
            if(k.f4Key.wasPressedThisFrame)SetState(GameState.GameOver);
            if(k.rKey.wasPressedThisFrame)EventManager.RaiseRoundEnded(new RoundResult(wave,12,12,90f));
        }
        private void Fire(){Debug.Log("[UI] FireNowRequested",this);}
        private void Skill(int slot){Debug.Log("[UI] SkillRequested("+slot+")",this);}
        private void Pause(){Debug.Log("[UI] PauseRequested",this);}
        private void Resume(){Debug.Log("[UI] ResumeRequested",this);}
        private void Restart(){Debug.Log("[UI] RestartRequested",this);}
        private void Menu(){Debug.Log("[UI] MenuRequested",this);}
    }
}
#endif
