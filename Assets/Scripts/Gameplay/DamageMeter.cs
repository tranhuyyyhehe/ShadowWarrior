using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Đo sát thương người chơi gây ra (Training Mode): tổng, số lần trúng, DPS trong 5 giây gần nhất.</summary>
    public static class DamageMeter
    {
        public static long Total { get; private set; }
        public static int Hits { get; private set; }
        public static int Last { get; private set; }
        public static bool Enabled;

        static readonly Queue<KeyValuePair<float, int>> window = new Queue<KeyValuePair<float, int>>();
        static int windowSum;

        public static void Reset() { Total = 0; Hits = 0; Last = 0; window.Clear(); windowSum = 0; }

        public static void Add(int amount)
        {
            if (!Enabled) return;
            Total += amount; Hits++; Last = amount;
            window.Enqueue(new KeyValuePair<float, int>(Time.time, amount));
            windowSum += amount;
        }

        public static float Dps
        {
            get
            {
                while (window.Count > 0 && Time.time - window.Peek().Key > 5f) windowSum -= window.Dequeue().Value;
                return windowSum / 5f;
            }
        }
    }
}
