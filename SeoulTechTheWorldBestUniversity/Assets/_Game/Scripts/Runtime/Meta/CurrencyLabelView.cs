using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Meta
{
    public sealed class CurrencyLabelView : MonoBehaviour
    {
        [SerializeField] private MetaService service;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string prefix = "CURRENCY ";
        private void Awake()
        {
            if (service != null && label != null) return;
            Debug.LogError("[Meta] 재화 표시의 MetaService와 TMP_Text를 연결하세요.", this);
            enabled = false;
        }
        private void OnEnable()
        {
            if (!enabled) return;
            EventManager.CurrencyChanged += Refresh;
            Refresh(service.Currency);
        }
        private void OnDisable() => EventManager.CurrencyChanged -= Refresh;
        private void Refresh(int total) => label.SetText(prefix + total);
    }
}
