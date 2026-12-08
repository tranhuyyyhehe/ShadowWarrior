using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Giới hạn số quái được đánh cùng lúc để Player không bị đánh dồn.</summary>
    public class AttackCoordinator
    {
        struct Slot { public EnemyController enemy; public float expire; }
        readonly List<Slot> slots = new List<Slot>();
        readonly int max;

        public AttackCoordinator(int maxSimultaneous) { max = Mathf.Max(1, maxSimultaneous); }

        public bool TryBegin(EnemyController e, float seconds)
        {
            for (int i = slots.Count - 1; i >= 0; i--)
                if (slots[i].enemy == null || Time.time >= slots[i].expire) slots.RemoveAt(i);
            if (slots.Count >= max) return false;
            slots.Add(new Slot { enemy = e, expire = Time.time + seconds });
            return true;
        }
    }
}
