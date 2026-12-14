using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// Merges rapid hits on one target into floating numbers: hits with the same key inside a
    /// window add into one number (with a merge punch); a second key splits the stack left/right;
    /// further keys fan out into slots 3 and 4. The game supplies the spawn (pooling, styling).
    /// </summary>
    public sealed class DamageNumberMerge
    {
        const float MinDamage = 0.0001f;

        enum Phase { Solo, Split, Fan }

        sealed class ActiveNumber
        {
            public bool IsCrit;
            public float Total;
            public float WindowEnd;
            public IDamageNumberView View;
        }

        sealed class Cluster
        {
            public readonly GameObject Target;
            public readonly List<int> Order = new List<int>();
            public readonly Dictionary<int, ActiveNumber> Numbers = new Dictionary<int, ActiveNumber>();
            public Phase Phase = Phase.Solo;

            public Cluster(GameObject target) => Target = target;
        }

        public delegate IDamageNumberView SpawnNumber(GameObject target, int key, float damage, Vector3 worldPos, bool isCrit);

        readonly Dictionary<int, Cluster> clusters = new Dictionary<int, Cluster>();
        readonly SpawnNumber spawn;
        DamageNumberMergeConfig config;

        /// <summary>Clock for merge windows; tests replace it.</summary>
        public Func<float> Now = () => Time.time;

        public DamageNumberMerge(SpawnNumber spawn, DamageNumberMergeConfig config = null)
        {
            this.spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
            this.config = config ?? new DamageNumberMergeConfig();
        }

        public DamageNumberMergeConfig Config => config;

        public void Configure(DamageNumberMergeConfig newConfig)
        {
            if (newConfig != null) config = newConfig;
        }

        public Vector3 GetAnchor(GameObject target) => FloaterSlotLayout.GetAnchor(target, config.AnchorOffset);

        public void Clear() => clusters.Clear();

        public void ShowMerged(float damage, GameObject target, int key, float mergeWindowSeconds, bool isCrit = false)
        {
            if (target == null || damage < MinDamage) return;

            PruneClusters();
            int id = target.GetInstanceID();
            if (!clusters.TryGetValue(id, out Cluster cluster) || !IsTargetValid(cluster.Target))
            {
                cluster = new Cluster(target);
                clusters[id] = cluster;
            }

            PruneExpired(cluster);
            if (TryAccumulate(cluster, key, damage, isCrit)) return;

            if (cluster.Numbers.Count == 0) { SpawnSolo(cluster, key, damage, mergeWindowSeconds, isCrit); return; }
            if (cluster.Phase == Phase.Solo && cluster.Numbers.Count == 1) { PlaySplitStack(cluster, key, damage, mergeWindowSeconds, isCrit); return; }
            if (cluster.Numbers.Count >= 2) { SpawnFanSlot(cluster, key, damage, mergeWindowSeconds, isCrit); return; }
            SpawnSolo(cluster, key, damage, mergeWindowSeconds, isCrit);
        }

        bool TryAccumulate(Cluster cluster, int key, float damage, bool isCrit)
        {
            if (!cluster.Numbers.TryGetValue(key, out ActiveNumber n)) return false;
            if (Now() >= n.WindowEnd) return false;
            n.Total += damage;
            // Sticky crit: once any hit in this window was a crit, the merged number stays crit-styled.
            n.IsCrit |= isCrit;
            n.View.Refresh(key, n.IsCrit, n.Total);
            n.View.PunchOnMerge();
            return true;
        }

        ActiveNumber Spawn(Cluster cluster, int key, float damage, float window, bool isCrit)
        {
            var n = new ActiveNumber
            {
                IsCrit = isCrit,
                Total = damage,
                WindowEnd = Now() + window,
                View = spawn(cluster.Target, key, damage, GetAnchor(cluster.Target), isCrit),
            };
            cluster.Numbers[key] = n;
            if (!cluster.Order.Contains(key)) cluster.Order.Add(key);
            return n;
        }

        void SpawnSolo(Cluster cluster, int key, float damage, float window, bool isCrit)
        {
            ActiveNumber n = Spawn(cluster, key, damage, window, isCrit);
            n.View.ShowAtAnchor();
            n.View.PlayFloatAnim();
            // Appear punch AFTER PlayFloatAnim: a float that cancels running animations would cancel
            // a punch played first. The punch is scale, the float is position/fade, so they coexist.
            n.View.PlayAppearPunch();
            cluster.Phase = Phase.Solo;
        }

        void PlaySplitStack(Cluster cluster, int newKey, float damage, float window, bool isCrit)
        {
            if (cluster.Order.Count == 0 || !cluster.Numbers.TryGetValue(cluster.Order[0], out ActiveNumber existing))
            {
                SpawnSolo(cluster, newKey, damage, window, isCrit);
                return;
            }
            Vector3 anchor = GetAnchor(cluster.Target);
            Vector3 leftPos = FloaterSlotLayout.GetSplitLeft(anchor, config.SplitHorizontalOffset, config.SplitVerticalBump);
            Vector3 rightPos = FloaterSlotLayout.GetSplitRight(anchor, config.SplitHorizontalOffset, config.SplitVerticalBump);

            existing.View.CancelAnimations();
            existing.View.TweenToPosition(leftPos, config.SplitDuration, () =>
            {
                if (existing.View.IsAlive) existing.View.PlayFloatAnim();
            });

            ActiveNumber added = Spawn(cluster, newKey, damage, window, isCrit);
            added.View.ShowAtAnchor();
            MoveAfterEmergence(added, rightPos, config.SplitDuration);
            cluster.Phase = Phase.Split;
        }

        void SpawnFanSlot(Cluster cluster, int key, float damage, float window, bool isCrit)
        {
            int fanIndex = cluster.Order.Count - 2;
            if (fanIndex < 0)
            {
                SpawnSolo(cluster, key, damage, window, isCrit);
                return;
            }
            if (fanIndex > 1) fanIndex = 1;
            Vector3 fanPos = FloaterSlotLayout.GetFanSlot(GetAnchor(cluster.Target), fanIndex, config.FanSlot3Offset, config.FanSlot4Offset);
            ActiveNumber n = Spawn(cluster, key, damage, window, isCrit);
            n.View.ShowAtAnchor();
            MoveAfterEmergence(n, fanPos, config.FanMoveDuration);
            cluster.Phase = Phase.Fan;
        }

        void MoveAfterEmergence(ActiveNumber n, Vector3 to, float moveDuration)
        {
            n.View.PlaySplitEmergence(config.EmergenceDuration, () =>
            {
                if (!n.View.IsAlive) return;
                n.View.TweenToPosition(to, moveDuration, () =>
                {
                    if (n.View.IsAlive) n.View.PlayFloatAnim();
                });
            });
        }

        void PruneExpired(Cluster cluster)
        {
            float now = Now();
            List<int> expired = null;
            foreach (KeyValuePair<int, ActiveNumber> pair in cluster.Numbers)
            {
                if (now >= pair.Value.WindowEnd) (expired ??= new List<int>()).Add(pair.Key);
            }
            if (expired == null) return;
            foreach (int key in expired)
            {
                cluster.Numbers.Remove(key);
                cluster.Order.Remove(key);
            }
            cluster.Phase = cluster.Numbers.Count <= 1 ? Phase.Solo : cluster.Numbers.Count == 2 ? Phase.Split : Phase.Fan;
        }

        bool IsExpired(Cluster cluster)
        {
            if (cluster.Numbers.Count == 0) return true;
            float now = Now();
            foreach (ActiveNumber n in cluster.Numbers.Values)
            {
                if (now < n.WindowEnd) return false;
            }
            return true;
        }

        void PruneClusters()
        {
            List<int> remove = null;
            foreach (KeyValuePair<int, Cluster> pair in clusters)
            {
                Cluster cluster = pair.Value;
                if (!IsTargetValid(cluster.Target)) { (remove ??= new List<int>()).Add(pair.Key); continue; }
                PruneExpired(cluster);
                if (cluster.Numbers.Count == 0 || IsExpired(cluster)) (remove ??= new List<int>()).Add(pair.Key);
            }
            if (remove == null) return;
            foreach (int id in remove) clusters.Remove(id);
        }

        static bool IsTargetValid(GameObject target) => target != null && target.activeInHierarchy;
    }
}
