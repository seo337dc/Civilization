using System;
using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    public class Inventory : MonoBehaviour
    {
        readonly Dictionary<string, int> counts = new();
        public event Action<string, int> Changed;

        public int Count(string id) => counts.TryGetValue(id, out var c) ? c : 0;
        public bool Has(string id, int n) => Count(id) >= n;

        public void Add(string id, int n = 1)
        {
            counts[id] = Count(id) + n;
            Changed?.Invoke(id, counts[id]);
        }

        public bool Remove(string id, int n)
        {
            if (!Has(id, n)) return false;
            counts[id] -= n;
            Changed?.Invoke(id, counts[id]);
            return true;
        }
    }
}
