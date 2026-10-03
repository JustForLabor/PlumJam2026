using Game.Feedback;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class UiClickSound : MonoBehaviour
    {
        private Button button;
        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => button.onClick.AddListener(Clicked);
        private void OnDisable() { if (button != null) button.onClick.RemoveListener(Clicked); }
        private void Clicked() => AudioManager.PlaySfx(SfxId.UiClick);
    }
}
