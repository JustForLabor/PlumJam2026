using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class HeartBarView : MonoBehaviour
    {
        [SerializeField] private Image heartPrefab;
        [SerializeField] private Sprite full,empty;
        [SerializeField] private Color fullColor=new Color32(255,43,37,255),emptyColor=new Color32(66,66,66,255);
        [SerializeField] private Transform container;
        private readonly List<Image> hearts=new List<Image>();
        private int lastMax=-1;
        private void Awake(){UiBindings.Required(this,heartPrefab,full,empty,container);}
        private void OnEnable(){if(enabled)EventManager.HealthChanged+=Apply;}
        private void OnDisable(){EventManager.HealthChanged-=Apply;}
        public void Apply(int current,int max)
        {
            if(!enabled)return;max=Mathf.Max(0,max);current=Mathf.Clamp(current,0,max);
            if(max!=lastMax)
            {
                while(hearts.Count<max){var heart=Instantiate(heartPrefab,container);heart.gameObject.SetActive(true);hearts.Add(heart);}
                for(int i=0;i<hearts.Count;i++)hearts[i].gameObject.SetActive(i<max);
                lastMax=max;
            }
            for(int i=0;i<max;i++){hearts[i].sprite=i<current?full:empty;hearts[i].color=i<current?fullColor:emptyColor;}
        }
    }
}
