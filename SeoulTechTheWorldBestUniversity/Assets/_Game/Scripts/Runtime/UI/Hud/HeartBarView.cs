using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// HUD 하트. 최대 하트가 HeartDisplayRules.IconLimit(10) 이하면 아이콘을 늘어놓고(줄 배치는 container의 GridLayoutGroup, 한 줄 5개),
    /// 더 많으면 하트 1개 + countLabel "× 현재/최대"로 보여 준다(10/29 피드백).
    /// </summary>
    public sealed class HeartBarView : MonoBehaviour
    {
        [SerializeField] private Image heartPrefab;
        [SerializeField] private Sprite full,empty;
        [SerializeField] private Color fullColor=new Color32(255,43,37,255),emptyColor=new Color32(66,66,66,255);
        [SerializeField] private Transform container;
        [Tooltip("최대 하트가 많을 때(HeartDisplayRules.IconLimit 초과) 하트 1개 옆에 '× 현재/최대'를 보여 줄 글자")]
        [SerializeField] private TMP_Text countLabel;
        private readonly List<Image> hearts=new List<Image>();
        private int lastIcons=-1;
        private void Awake(){if(UiBindings.Required(this,heartPrefab,full,empty,container,countLabel))countLabel.gameObject.SetActive(false);}
        private void OnEnable(){if(enabled)EventManager.HealthChanged+=Apply;}
        private void OnDisable(){EventManager.HealthChanged-=Apply;}
        public void Apply(int current,int max)
        {
            if(!enabled)return;max=Mathf.Max(0,max);current=Mathf.Clamp(current,0,max);
            bool useCount=HeartDisplayRules.UseCount(max);
            int icons=useCount?1:max;
            if(icons!=lastIcons)
            {
                while(hearts.Count<icons){var heart=Instantiate(heartPrefab,container);heart.gameObject.SetActive(true);hearts.Add(heart);}
                for(int i=0;i<hearts.Count;i++)hearts[i].gameObject.SetActive(i<icons);
                lastIcons=icons;
            }
            if(useCount)
            {
                SetHeart(hearts[0],current>0);
                countLabel.text=HeartDisplayRules.CountLabel(current,max);
            }
            else for(int i=0;i<max;i++)SetHeart(hearts[i],i<current);
            countLabel.gameObject.SetActive(useCount);
        }
        private void SetHeart(Image heart,bool filled){heart.sprite=filled?full:empty;heart.color=filled?fullColor:emptyColor;}
    }
}
