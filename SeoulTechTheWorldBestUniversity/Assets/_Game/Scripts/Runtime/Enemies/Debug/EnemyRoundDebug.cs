#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Enemies.Debugging
{
    public sealed class EnemyRoundDebug : MonoBehaviour
    {
        [SerializeField] private EnemyRegistry registry;
        private void Awake()
        {
            if (!gameObject.scene.name.StartsWith("Scene_")) { UnityEngine.Debug.LogError("[Enemies] Debug controls require a personal scene.",this); enabled=false; }
        }
        private void Update()
        {
            var keys=Keyboard.current; if(keys==null)return;
            if(keys.enterKey.wasPressedThisFrame)EventManager.RaiseStartRequested();
            if(keys.pKey.wasPressedThisFrame)EventManager.RaisePauseRequested();
            if(keys.uKey.wasPressedThisFrame)EventManager.RaiseResumeRequested();
            if(keys.rKey.wasPressedThisFrame)EventManager.RaiseRestartRequested();
            if(keys.mKey.wasPressedThisFrame)EventManager.RaiseMenuRequested();
            if(keys.spaceKey.wasPressedThisFrame && registry.TryGetFrontmost(out var target))target.ReceiveHit(2);
        }
        private void OnGUI()
        {
            GUI.Label(new Rect(12,12,700,40), "Enter 시작 / Space 피격 / P 일시정지 / U 이어하기 / R 재시작 / M 메뉴");
            GUI.Label(new Rect(12,40,500,30),GameManager.Instance==null?"":GameManager.Instance.State.ToString());
        }
    }
}
#endif
