using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Meta
{
    /// <summary>
    /// 메뉴의 시작 웨이브 선택기(10/29 피드백: 세이브포인트). "◀ 시작 W11 ▶"로 해금한 세이브포인트(1·11·21…) 중 하나를 고른다.
    /// 해금한 세이브포인트가 없으면(1뿐) content를 숨긴다. 고르면 MetaService.SelectStartWave가 바로 저장하고, EnemySpawner가 다음 RoundStarted에 읽는다.
    /// 메뉴로 돌아올 때(StateChanged → Menu)와 켜질 때 다시 그린다(판 중에 새로 해금했을 수 있음).
    /// service는 씬의 MetaService라 UIRoot 프리팹에서는 비어 있고, MainScene의 UIRoot 인스턴스에서 연결한다(ShopScreen과 같음).
    /// </summary>
    public sealed class StartWaveSelectorView : MonoBehaviour
    {
        [Tooltip("씬의 MetaService(MainScene에서 UIRoot 인스턴스에 연결)")]
        [SerializeField] private MetaService service;
        [Tooltip("숨기고 보일 묶음(◀·글자·▶). 이 컴포넌트가 붙은 오브젝트의 자식")]
        [SerializeField] private GameObject content;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string labelFormat = "시작 W{0}";

        private void Awake()
        {
            if (service == null || content == null || previousButton == null || nextButton == null || label == null)
            {
                Debug.LogError("[Meta] StartWaveSelectorView: service·content·previousButton·nextButton·label을 연결하세요(service는 MainScene의 MetaService).", this);
                if (content != null) content.SetActive(false);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (!enabled) return;
            previousButton.onClick.AddListener(Previous);
            nextButton.onClick.AddListener(Next);
            EventManager.StateChanged += OnStateChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (previousButton != null) previousButton.onClick.RemoveListener(Previous);
            if (nextButton != null) nextButton.onClick.RemoveListener(Next);
            EventManager.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState from, GameState to) { if (to == GameState.Menu) Refresh(); }

        private void Previous() => Move(-1);
        private void Next() => Move(1);

        private void Move(int delta)
        {
            service.SelectStartWave(StartWaveRules.Step(service.SelectedStartWave, delta, service.UnlockedStartWave, service.CheckpointEvery));
            Refresh();
        }

        private void Refresh()
        {
            int unlocked = service.UnlockedStartWave;
            int selected = service.SelectedStartWave;
            content.SetActive(unlocked > 1);
            label.text = string.Format(labelFormat, selected);
            previousButton.interactable = selected > 1;
            nextButton.interactable = selected < unlocked;
        }
    }
}
