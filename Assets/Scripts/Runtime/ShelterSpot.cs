using System.Collections.Generic;
using UnityEngine;

namespace Civ
{
    /// <summary>A place the survivor might shelter for the night. Only one of them is right; the others say why not.
    /// Standing inside one also changes how fast the cold bites (wind on the open road, a wall that blocks it).</summary>
    public class ShelterSpot : MonoBehaviour
    {
        public bool correct;
        public float radius = 5f;
        [Tooltip("Multiplies the warmth decay while the player stands here.")]
        public float coldScale = 1f;
        [Tooltip("Lines said the first time the player walks in. Lines starting with '>' are narration.")]
        public string[] lines;
        public Waypoint waypoint;
        [Tooltip("Short reason shown, marked off, in the objective once the player has seen it is no good.")]
        public string note;

        public bool Visited { get; set; }
        public static readonly List<ShelterSpot> All = new List<ShelterSpot>();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            return d.sqrMagnitude < radius * radius;
        }

        /// <summary>The cold multiplier where the player stands (1 outside every spot).</summary>
        public static float ColdScaleAt(Vector3 p)
        {
            foreach (var s in All)
                if (s && s.Contains(p)) return s.coldScale;
            return 1f;
        }

        public void ShowWaypoint(bool on)
        {
            if (waypoint) waypoint.gameObject.SetActive(on);
        }
    }
}
