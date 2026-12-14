using System.Collections.Generic;
using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// Makes a scale punch grow and shrink from the middle of what the player sees, not from the pivot.
    /// The pet display module's pivot sits at the pedestal corner (a quarter cell down and left of the
    /// cell centre), and game logic needs it there, so the pivot is not moved. Instead, while the scale
    /// changes, the transform's local position is shifted so the centre of its renderers stays put.
    ///
    /// Call <see cref="Begin"/> when a punch starts, <see cref="Apply"/> after every scale write, and
    /// <see cref="End"/> when the punch is killed or completes. Punches on the same transform can overlap
    /// (the beam squash and the stat spring): the rest scale, rest position and centre are captured by
    /// the first Begin and shared, and the position is restored only when the last End arrives.
    /// </summary>
    public static class FeelPivot
    {
        sealed class State
        {
            public Vector3 restScale;
            public Vector3 restLocalPos;
            public Vector3 centerOffset;
            public int refs;
        }

        static readonly Dictionary<Transform, State> states = new Dictionary<Transform, State>();

        public static bool IsActiveOn(Transform tr) => tr != null && states.ContainsKey(tr);

        public static void Begin(Transform tr)
        {
            if (tr == null) return;
            Begin(tr, tr.localPosition, tr.localScale);
        }

        public static void Begin(Transform tr, Vector3 restLocalPos, Vector3 restScale)
        {
            if (tr == null) return;
            if (states.TryGetValue(tr, out State existing))
            {
                existing.refs++;
                return;
            }

            if (states.Count > 32) Prune();

            states[tr] = new State
            {
                restScale = restScale,
                restLocalPos = restLocalPos,
                centerOffset = ComputeCenterOffset(tr, restLocalPos),
                refs = 1
            };
        }

        /// <summary>
        /// Moves the rest position of a running punch. The centre offset is the body's own shape, so it
        /// stays valid; only the anchor the punch swings around changes (BUG-261204-7dec).
        /// </summary>
        public static void SetRest(Transform tr, Vector3 restLocalPos)
        {
            if (tr == null || !states.TryGetValue(tr, out State s)) return;
            s.restLocalPos = restLocalPos;
        }

        public static void Apply(Transform tr)
        {
            if (tr == null || !states.TryGetValue(tr, out State s)) return;

            float flipX = (tr.localScale.x < 0f) != (s.restScale.x < 0f) ? -1f : 1f;
            Vector3 factor = new Vector3(
                Ratio(Mathf.Abs(tr.localScale.x), Mathf.Abs(s.restScale.x)),
                Ratio(Mathf.Abs(tr.localScale.y), Mathf.Abs(s.restScale.y)),
                Ratio(Mathf.Abs(tr.localScale.z), Mathf.Abs(s.restScale.z)));
            Vector3 effectiveCenter = new Vector3(s.centerOffset.x * flipX, s.centerOffset.y, s.centerOffset.z);

            tr.localPosition = s.restLocalPos + effectiveCenter - Vector3.Scale(effectiveCenter, factor);
        }

        public static void End(Transform tr)
        {
            if (!states.TryGetValue(tr, out State s)) return;
            if (--s.refs > 0) return;

            states.Remove(tr);
            if (tr != null) tr.localPosition = s.restLocalPos;
        }

        static float Ratio(float now, float rest)
        {
            return Mathf.Approximately(rest, 0f) ? 1f : now / rest;
        }

        /// <summary>
        /// Offset from the transform's origin to the middle of its visible renderers, in the parent's
        /// local space and with depth ignored. Particle, trail and line renderers are skipped so a VFX
        /// cannot pull the centre away from the body.
        /// </summary>
        static Vector3 ComputeCenterOffset(Transform tr, Vector3 restLocalPos)
        {
            if (!TryGetVisibleBounds(tr, out Bounds bounds)) return Vector3.zero;

            Vector3 centerLocal = tr.parent != null ? tr.parent.InverseTransformPoint(bounds.center) : bounds.center;
            Vector3 offset = centerLocal - restLocalPos;
            offset.z = 0f;
            return offset;
        }

        static bool TryGetVisibleBounds(Transform tr, out Bounds bounds)
        {
            Renderer[] renderers = tr.GetComponentsInChildren<Renderer>(false);
            bool has = false;
            bounds = new Bounds();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;

                if (!has)
                {
                    bounds = r.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return has;
        }

        static void Prune()
        {
            List<Transform> dead = null;
            foreach (KeyValuePair<Transform, State> pair in states)
            {
                if (pair.Key != null) continue;
                dead ??= new List<Transform>();
                dead.Add(pair.Key);
            }

            if (dead == null) return;
            for (int i = 0; i < dead.Count; i++) states.Remove(dead[i]);
        }
    }
}
