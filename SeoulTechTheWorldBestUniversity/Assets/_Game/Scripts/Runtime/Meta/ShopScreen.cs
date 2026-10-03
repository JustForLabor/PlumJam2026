using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Meta
{
    /// <summary>
    /// 메뉴 위 상점 오버레이(UiScreen 플래그가 아닌 로컬 CanvasGroup). 메뉴의 상점 버튼(MenuScreenView.shopRequested)이 Open을 부른다.
    /// 행은 config 순서대로 Awake에 1회 생성하고 최대 레벨 0인 항목은 만들지 않는다.
    /// 구매 후 MetaService의 CurrencyChanged·UpgradesChanged로 재화 표시와 모든 행을 Refresh한다.
    /// Menu가 아닌 상태가 되면 닫고, 뒤로가기(Escape, Android 뒤로 버튼)로도 닫는다.
    /// service는 씬의 MetaService라 UIRoot 프리팹에서는 비어 있고, MainScene의 UIRoot 인스턴스에서 연결한다.
    /// </summary>
    public sealed class ShopScreen : MonoBehaviour
    {
        [Tooltip("씬의 MetaService(MainScene에서 UIRoot 인스턴스에 연결)")]
        [SerializeField] private MetaService service;
        [Tooltip("행 이름·순서. MetaService와 같은 에셋")]
        [SerializeField] private MetaConfig config;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private UpgradeRowView rowPrefab;
        [SerializeField] private Transform rowsRoot;
        [SerializeField] private TMP_Text currencyLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private string currencyPrefix = "보유 ";

        private readonly List<UpgradeRowView> _rows = new List<UpgradeRowView>();

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (service == null || config == null || group == null || rowPrefab == null || rowsRoot == null || currencyLabel == null || closeButton == null)
            {
                Debug.LogError("[Meta] ShopScreen: service·config·group·rowPrefab·rowsRoot·currencyLabel·closeButton을 연결하세요(service는 MainScene의 MetaService).", this);
                if (group != null)
                    Hide(group);
                enabled = false;
                return;
            }

            IReadOnlyList<UpgradeDefinition> definitions = config.Upgrades;
            if (definitions != null)
            {
                foreach (UpgradeDefinition definition in definitions)
                {
                    if (definition == null || definition.MaxLevel <= 0)
                        continue;
                    UpgradeRowView row = Instantiate(rowPrefab, rowsRoot, false);
                    row.name = $"Row {definition.Id}";
                    row.gameObject.SetActive(true);
                    row.Bind(service, definition);
                    _rows.Add(row);
                }
            }

            Hide(group);
        }

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            EventManager.StateChanged += OnStateChanged;
            EventManager.CurrencyChanged += OnCurrencyChanged;
            EventManager.UpgradesChanged += RefreshRows;
        }

        private void OnDisable()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
            EventManager.StateChanged -= OnStateChanged;
            EventManager.CurrencyChanged -= OnCurrencyChanged;
            EventManager.UpgradesChanged -= RefreshRows;
            Close();
        }

        private void Update()
        {
            if (!IsOpen)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Close();
        }

        /// <summary>상점을 연다. 메뉴(Menu 상태)에서만 열린다.</summary>
        public void Open()
        {
            if (!isActiveAndEnabled || IsOpen)
                return;
            GameManager manager = GameManager.Instance;
            if (manager != null && manager.State != GameState.Menu)
                return;

            IsOpen = true;
            OnCurrencyChanged(service.Currency);
            RefreshRows();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        /// <summary>상점을 닫는다. 이미 닫혀 있으면 아무것도 하지 않는다.</summary>
        public void Close()
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            Hide(group);
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to != GameState.Menu)
                Close();
        }

        private void OnCurrencyChanged(int total)
        {
            currencyLabel.SetText(currencyPrefix + NumberFormat.Compact(total));
            RefreshRows();
        }

        private void RefreshRows()
        {
            foreach (UpgradeRowView row in _rows)
                row.Refresh();
        }

        private static void Hide(CanvasGroup canvasGroup)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }
}
