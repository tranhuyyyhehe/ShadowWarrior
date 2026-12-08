using System;
using UnityEngine;

namespace ShadowWarrior
{
    public class Health : MonoBehaviour
    {
        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool IsDead { get { return Current <= 0; } }

        public event Action<Health> Changed;
        public event Action<Health> Died;

        public void Init(int max)
        {
            Max = Mathf.Max(1, max);
            Current = Max;
            if (Changed != null) Changed(this);
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            Current = Mathf.Min(Max, Current + amount);
            if (Changed != null) Changed(this);
        }

        public void Damage(int amount)
        {
            if (IsDead || amount <= 0) return;
            Current = Mathf.Max(0, Current - amount);
            if (Changed != null) Changed(this);
            if (Current <= 0 && Died != null) Died(this);
        }
    }
}
