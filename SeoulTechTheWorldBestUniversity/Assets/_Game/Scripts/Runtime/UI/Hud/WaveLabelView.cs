using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public sealed class WaveLabelView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private string waveFormat="WAVE {0}",bossFormat="BOSS WAVE {0}";
        private void Awake(){UiBindings.Required(this,label);}
        private void OnEnable(){if(enabled)EventManager.WaveStarted+=SetWave;}
        private void OnDisable(){EventManager.WaveStarted-=SetWave;}
        public void SetWave(int wave,bool isBoss){if(enabled)label.SetText(isBoss?bossFormat:waveFormat,wave);}
    }
}
