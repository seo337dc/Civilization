using System.Collections;
using UnityEngine;

namespace Civ
{
    /// <summary>EP.0 the last chip bag on the snack aisle: when he takes it off the hook, crumbs and foil bits spill
    /// out of the chewed bottom, and once the card has shown it the empty bag lies dropped on the floor.</summary>
    public class SnackBagScene : MonoBehaviour
    {
        public Transform bag;
        public Transform restPose;
        public Transform[] bits;

        void Start()
        {
            foreach (var b in bits) if (b) b.gameObject.SetActive(false);
        }

        /// <summary>Crumbs and flakes drop out of the bag and settle on the floor.</summary>
        public IEnumerator Spill()
        {
            int n = bits.Length;
            var pos = new Vector3[n];
            var vel = new Vector3[n];
            var spin = new Vector3[n];
            var floor = new float[n];
            var rnd = new System.Random(7);
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < n; i++)
            {
                bits[i].gameObject.SetActive(true);
                pos[i] = bag.TransformPoint(new Vector3(Rf(-0.01f, 0.01f), -0.14f, Rf(-0.08f, 0.08f)));
                vel[i] = new Vector3(Rf(-0.15f, 0.15f), Rf(-0.3f, 0f), Rf(-0.15f, 0.15f));
                spin[i] = new Vector3(Rf(-400f, 400f), Rf(-400f, 400f), Rf(-400f, 400f));
                floor[i] = transform.position.y + 0.045f + i * 0.0003f;
                bits[i].position = pos[i];
            }
            float delay = 0f;
            bool moving = true;
            while (moving)
            {
                moving = false;
                float dt = Time.deltaTime;
                delay += dt;
                for (int i = 0; i < n; i++)
                {
                    if (delay < i * 0.06f) { moving = true; continue; }
                    if (pos[i].y <= floor[i]) continue;
                    moving = true;
                    bool flake = i % 2 == 0;
                    vel[i].y -= (flake ? 3f : 9.8f) * dt;          // foil flakes flutter down slower
                    if (flake) vel[i] *= 1f - dt * 1.5f;
                    pos[i] += vel[i] * dt;
                    if (pos[i].y <= floor[i])
                    {
                        pos[i].y = floor[i];
                        bits[i].rotation = Quaternion.Euler(90f, spin[i].y, 0f);
                    }
                    else bits[i].Rotate(spin[i] * dt, Space.Self);
                    bits[i].position = pos[i];
                }
                yield return null;
            }
        }

        /// <summary>The empty bag lies dropped on the floor.</summary>
        public void Drop() => bag.SetPositionAndRotation(restPose.position, restPose.rotation);
    }
}
