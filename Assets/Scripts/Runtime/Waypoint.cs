using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    /// <summary>A place the story wants the player to go. While active, the HUD draws a small ring with a name over it.</summary>
    public class Waypoint : MonoBehaviour
    {
        public string label;
        public static readonly List<Waypoint> All = new List<Waypoint>();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);
    }
}
