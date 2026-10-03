#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using Game.Core;
using UnityEngine;

namespace Game.UI
{
    public sealed class FakePowerFormula : MonoBehaviour, IPowerFormula
    {
        [SerializeField,Min(1)] private int baseDamage=1;
        public event Action Changed;
        public int PowerOf(int level)
        {
            if(level<1)throw new ArgumentOutOfRangeException(nameof(level));
            if(level>=32)return int.MaxValue;
            return (int)Math.Min(int.MaxValue,(long)Math.Max(1,baseDamage)*(1L<<(level-1)));
        }
        public void SetBase(int value)
        {
            if(value<1)throw new ArgumentOutOfRangeException(nameof(value));
            baseDamage=value;EventManager.Invoke(Changed);
        }
    }
}
#endif
