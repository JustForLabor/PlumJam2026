using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Meta
{
    /// <summary>
    /// 상점 업그레이드 1행. 이름 · "Lv n · 다음 +1"(최대면 MAX) · 비용. 누르면 바로 구매(확인 창·환불 없음).
    /// 재화가 부족하면 비용을 빨간색으로 하고 버튼을 끈다. 실패 사유는 로그만 남긴다. 행 생성·전체 Refresh는 ShopScreen이 한다.
    /// </summary>
    public sealed class UpgradeRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private TMP_Text costLabel;
        [SerializeField] private Button buyButton;
        [SerializeField] private Color costColor = Color.white;
        [Tooltip("재화가 부족할 때 비용 색")]
        [SerializeField] private Color insufficientColor = new Color(1f, 0.32f, 0.3f, 1f);

        private MetaService _service;
        private bool _bound;

        public UpgradeId Id { get; private set; }

        private void Awake()
        {
            if (nameLabel != null && levelLabel != null && costLabel != null && buyButton != null)
                return;
            Debug.LogError("[Meta] UpgradeRowView: nameLabel·levelLabel·costLabel·buyButton을 연결하세요.", this);
            enabled = false;
        }

        private void OnEnable() => buyButton.onClick.AddListener(Purchase);

        private void OnDisable()
        {
            if (buyButton != null)
                buyButton.onClick.RemoveListener(Purchase);
        }

        /// <summary>행을 업그레이드 1종에 묶고 바로 표시를 맞춘다. ShopScreen이 생성 직후 1회 호출.</summary>
        /// <exception cref="ArgumentNullException">service 또는 definition이 null</exception>
        public void Bind(MetaService service, UpgradeDefinition definition)
        {
            _service = service ? service : throw new ArgumentNullException(nameof(service));
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            Id = definition.Id;
            nameLabel.SetText(string.IsNullOrEmpty(definition.DisplayName) ? definition.Id.ToString() : definition.DisplayName);
            _bound = true;
            Refresh();
        }

        /// <summary>현재 레벨·다음 비용·구매 가능 여부로 표시를 맞춘다.</summary>
        /// <exception cref="InvalidOperationException">Bind 전</exception>
        public void Refresh()
        {
            if (!_bound)
                throw new InvalidOperationException($"[Meta] UpgradeRowView({name}): Bind 전에 Refresh를 불렀습니다.");

            int level = _service.GetLevel(Id);
            if (!_service.TryGetNextCost(Id, out int cost))
            {
                levelLabel.SetText($"Lv {level} · MAX");
                costLabel.SetText("MAX");
                costLabel.color = costColor;
                buyButton.interactable = false;
                return;
            }

            bool affordable = _service.CanPurchase(Id);
            levelLabel.SetText($"Lv {level} · 다음 +1");
            costLabel.SetText(NumberFormat.Compact(cost));
            costLabel.color = affordable ? costColor : insufficientColor;
            buyButton.interactable = affordable;
        }

        private void Purchase()
        {
            if (!_bound)
                return;
            // 성공하면 MetaService가 즉시 저장하고 CurrencyChanged·UpgradesChanged를 내며, ShopScreen이 모든 행을 Refresh한다.
            if (!_service.TryPurchase(Id, out PurchaseFailure failure))
                Debug.Log($"[Meta] {Id} 구매 실패: {failure}", this);
        }
    }
}
