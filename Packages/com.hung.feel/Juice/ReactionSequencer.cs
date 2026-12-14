using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// Orders independent systems' reactions to the same UI event: highest priority first, each
    /// band run to completion before the next starts, equal priorities concurrently.
    ///
    /// Why this exists: when one UI event (a popup closing) is raised synchronously, every
    /// subscriber runs in uncontrolled event-bus order; two systems reacting to it (an icon fly
    /// and a tutorial gate) need "fly first, then tutorial". Origin: PvM BUG-0315.
    ///
    /// Ordering is driven by REACTION COMPLETION, never by popup teardown. A previous attempt
    /// waited on UISCanvas._OnClose (the popup's real deactivation) and measured
    /// popupWentInactive=never across 238 frames — the popup's HIDE tween does not reliably
    /// finish in any bounded window, so anything blocking on it hangs. Do not reintroduce that.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReactionSequencer : MonoBehaviour
    {
        /// <summary>
        /// Per-reaction budget before the band is forced on. Generous by default: the icon fly is
        /// the slowest real enrollee at well under a second, so this only trips on a genuine bug.
        /// Unscaled — reactions play over paused gameplay (the fly's own tween uses SetUpdate(true)).
        /// </summary>
        [SerializeField] float watchdogSeconds = 5f;

        [Tooltip("Log each band start/finish. Noisy; for diagnosing an ordering bug.")]
        [SerializeField] bool verboseLogging;

        static ReactionSequencer _instance;

        /// <summary>
        /// Find-or-create. Enrollees are plain subscribers with no wiring of their own, and the
        /// sequencer holds no scene state worth authoring, so a self-creating host keeps callers
        /// from each having to own a reference. Survives scene loads: a reaction band can outlive
        /// the canvas that enqueued it.
        /// </summary>
        public static ReactionSequencer Instance
        {
            get
            {
                if (_instance != null) return _instance;

                _instance = FindObjectOfType<ReactionSequencer>();
                if (_instance == null)
                {
                    GameObject host = new GameObject(nameof(ReactionSequencer));
                    _instance = host.AddComponent<ReactionSequencer>();
                    DontDestroyOnLoad(host);
                }
                return _instance;
            }
        }

        // Enrolled but not yet started. Collected across the whole synchronous raise and drained
        // on the next tick: ordering is meaningless until every subscriber has had its turn to
        // enqueue, and they all enqueue inside one EventBus raise.
        readonly List<IUiReaction> _pending = new();

        // The band currently running. Reactions that complete are removed; the band is done when
        // this empties (or the watchdog fires).
        readonly List<IUiReaction> _running = new();
        readonly HashSet<IUiReaction> _completedThisBand = new();
        float _bandDeadline;
        bool _bandActive;

        public bool IsIdle => !_bandActive && _pending.Count == 0;

        /// <summary>
        /// Enroll a reaction. Safe to call from inside an EventBus raise (the normal case) and from
        /// inside another reaction's Run — a reaction enqueued mid-band joins a LATER band, never
        /// the running one, so priority ordering cannot be bypassed by enqueue timing.
        /// </summary>
        public void Enqueue(IUiReaction reaction)
        {
            if (reaction == null) return;
            _pending.Add(reaction);
        }

        /// <summary>
        /// Finds a reaction that is enqueued but has NOT started yet, so a caller can fold new work
        /// into it instead of enqueuing a peer.
        ///
        /// BUG-0319: two feature unlocks arriving as two separate ShowUnlockedItems calls each
        /// enqueued a reaction at the SAME priority. Equal priority means one band running
        /// CONCURRENTLY, and both reactions drive the same pooled ShowItemPopups — so the second
        /// ShowItems call cleared the first one's rows and only the last writer was ever visible.
        /// Merging into the pending reaction keeps "features are one popup" true no matter how
        /// many batches the grant arrives in.
        ///
        /// Deliberately searches only _pending: a reaction already running has drawn its popup, so
        /// folding rows into it would not redraw them. Those must wait for the next band.
        /// </summary>
        public T FindPending<T>(Func<T, bool> match) where T : class, IUiReaction
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i] is T typed && (match == null || match(typed))) return typed;
            }
            return null;
        }

        void OnDestroy()
        {
            CancelAll("sequencer destroyed");
            ReactionInputBlock.ReleaseIfHeld();
            if (_instance == this) _instance = null;
        }

        /// <summary>
        /// Drops every running and pending reaction, cancelling those that opted in so they release
        /// their resources. Runs on disable/destroy (Play exit, teardown); public for tests and for
        /// any future explicit reset.
        /// </summary>
        public void CancelAll(string reason)
        {
            List<IUiReaction> abandoned = new List<IUiReaction>(_running);
            abandoned.AddRange(_pending);
            _pending.Clear();
            _running.Clear();
            _completedThisBand.Clear();
            _bandActive = false;
            CancelReactions(abandoned, reason);
        }

        static void CancelReactions(IEnumerable<IUiReaction> reactions, string reason)
        {
            // Copy first: a reaction's Cancel can enqueue or complete, which mutates the source.
            foreach (IUiReaction reaction in new List<IUiReaction>(reactions))
            {
                if (reaction is not IUiReactionCancellable cancellable) continue;
                try
                {
                    cancellable.Cancel(reason);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ReactionSequencer] Cancelling '{reaction.Name}' ({reason}) threw. {e}");
                }
            }
        }

        void Update()
        {
            if (_bandActive)
            {
                TickRunningBand();
                DriveInputBlock();
                return;
            }

            if (_pending.Count > 0) StartNextBand();

            DriveInputBlock();
        }

        /// <summary>
        /// Holds player input down while an opted-in reaction is driving itself unattended, and
        /// lifts it whenever that reaction is waiting on the player.
        ///
        /// Driven from here rather than from each reaction because the block must survive the gap
        /// BETWEEN bands: a band ends before the next starts, so a hold owned by one reaction
        /// would lift between the pet popup (200) and the feature popup (150) — exactly the window
        /// this exists to close. Keeping one owner also keeps the paired Disable/Enable in a single
        /// place, which is what stops SInput's refcount from being stranded.
        ///
        /// Only reactions implementing <see cref="IUiReactionBlocksInput"/> count. The sequencer
        /// also carries gameplay reactions (end-wave hold, level loading) that run while the player
        /// is legitimately playing, and gameplay has its own icon flies — blocking on "any band is
        /// running" would have taken input away during Tomato SP's food-fly.
        /// </summary>
        void DriveInputBlock()
        {
            ReactionInputBlock.Apply(WantsInputBlocked());
        }

        /// <summary>
        /// True when an opted-in reaction wants input held right now.
        ///
        /// Two competing requirements, and getting either wrong is a visible bug:
        ///
        /// 1. The block must SURVIVE the gap between bands. A band that finishes clears _running
        ///    and the next does not start until the following tick, so reading _running alone
        ///    released input for a frame in the 200 -> 150 hand-off — the pet-popup-to-feature-popup
        ///    window this exists to close.
        /// 2. The block must NOT engage for a queued reaction that has never run. A pending
        ///    reaction has not opened its popup yet, so its IsAwaitingUserInput is still false and
        ///    it looks like unattended work. Counting it blocked input while the player was trying
        ///    to tap Confirm on the popup CURRENTLY on screen — the sequence stalled, because the
        ///    tap that would advance it was the very thing being blocked.
        ///
        /// So a pending reaction only sustains an EXISTING hold (_held), and can never start one.
        /// While any running reaction awaits the player, nothing holds — requirement 2 wins,
        /// because a deadlock is worse than a one-frame gap.
        /// </summary>
        bool WantsInputBlocked()
        {
            // A reaction on screen waiting for the player vetoes the block outright: whatever else
            // is queued behind it, the player must be able to answer the popup in front of them.
            if (AnyAwaitingInput(_running)) return false;

            if (AnyWantsBlock(_running)) return true;

            // Nothing running wants it — sustain an existing hold across the band hand-off, but
            // never begin one on the strength of work that has not started.
            return ReactionInputBlock.IsHolding && AnyWantsBlock(_pending);
        }

        static bool AnyAwaitingInput(List<IUiReaction> reactions)
        {
            for (int i = 0; i < reactions.Count; i++)
            {
                if (reactions[i] is IUiReactionAwaitingInput a && a.IsAwaitingUserInput) return true;
            }
            return false;
        }

        static bool AnyWantsBlock(List<IUiReaction> reactions)
        {
            for (int i = 0; i < reactions.Count; i++)
            {
                if (reactions[i] is not IUiReactionBlocksInput blocker) continue;
                if (!blocker.BlocksPlayerInput) continue;

                // A reaction blocked on the player must not also block the player: the popup's own
                // Confirm would become untappable and its band would never end.
                if (reactions[i] is IUiReactionAwaitingInput awaiting && awaiting.IsAwaitingUserInput)
                    continue;

                return true;
            }

            return false;
        }

        // A teardown mid-band (scene load, domain reload, the host destroyed) must not strand the
        // block: SInput is DontDestroyOnLoad and its refcount would stay raised with nothing left
        // alive to lower it, locking the player out for the rest of the session.
        void OnDisable()
        {
            CancelAll("sequencer disabled");
            ReactionInputBlock.ReleaseIfHeld();
        }

        void TickRunningBand()
        {
            if (_running.Count == 0)
            {
                FinishBand(timedOut: false);
                return;
            }

            // A reaction waiting on the player is not stuck — push the deadline out so the
            // watchdog measures only machine time. Without this, any player who took longer than
            // watchdogSeconds to dismiss the reward popup tripped the watchdog, which
            // force-completed the band and released the tutorial while icons were still in flight.
            if (IsAnyRunningReactionAwaitingInput())
            {
                _bandDeadline = Time.unscaledTime + watchdogSeconds;
                return;
            }

            if (Time.unscaledTime >= _bandDeadline)
            {
                // Name the stragglers: a silent force-on would leave the next band's timing
                // unexplained, which is exactly the class of bug this whole system exists to fix.
                for (int i = 0; i < _running.Count; i++)
                {
                    Debug.LogWarning($"[ReactionSequencer] Reaction '{_running[i].Name}' did not "
                                     + $"complete within {watchdogSeconds}s — forcing the band on. Its "
                                     + "Run() must call onComplete exactly once, on every path.");
                }
                FinishBand(timedOut: true);
            }
        }

        /// <summary>
        /// True while any reaction in the running band reports it is blocked on the player.
        /// </summary>
        bool IsAnyRunningReactionAwaitingInput()
        {
            for (int i = 0; i < _running.Count; i++)
            {
                if (_running[i] is IUiReactionAwaitingInput awaiting && awaiting.IsAwaitingUserInput)
                {
                    return true;
                }
            }
            return false;
        }

        void StartNextBand()
        {
            int topPriority = int.MinValue;
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].Priority > topPriority) topPriority = _pending[i].Priority;
            }

            _running.Clear();
            _completedThisBand.Clear();
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (_pending[i].Priority != topPriority) continue;
                _running.Add(_pending[i]);
                _pending.RemoveAt(i);
            }

            _bandActive = true;
            _bandDeadline = Time.unscaledTime + watchdogSeconds;

            if (verboseLogging)
            {
                var names = new System.Text.StringBuilder();
                for (int i = 0; i < _running.Count; i++)
                {
                    if (i > 0) names.Append(", ");
                    names.Append(_running[i].Name);
                }

                // Timestamped so the reward timeline can be read off the console directly: which
                // band ran, in what order, and how long each took relative to the next.
                Debug.Log($"[FeatureReveal] SEQ t={Time.unscaledTime:F2} BAND START priority={topPriority} "
                          + $"count={_running.Count} [{names}] pendingAfter={_pending.Count}");
            }

            // Snapshot before running: a reaction may complete synchronously inside Run, which
            // mutates _running while we iterate it.
            IUiReaction[] band = _running.ToArray();
            for (int i = 0; i < band.Length; i++)
            {
                RunOne(band[i]);
            }

            // Every reaction completed synchronously — settle now rather than idling a frame.
            if (_bandActive && _running.Count == 0) FinishBand(timedOut: false);
        }

        void RunOne(IUiReaction reaction)
        {
            try
            {
                reaction.Run(() => CompleteOne(reaction));
            }
            catch (Exception e)
            {
                // One misbehaving enrollee must not freeze every UI reaction after it.
                Debug.LogError($"[ReactionSequencer] Reaction '{reaction.Name}' threw; treating it "
                               + $"as complete so the queue drains. {e}");
                CancelReactions(new[] { reaction }, "threw");
                CompleteOne(reaction);
            }
        }

        void CompleteOne(IUiReaction reaction)
        {
            // Guard double-completion: a reaction that calls onComplete twice would otherwise
            // remove a LATER band member from _running and end the band early — the subtle version
            // of the very ordering bug this class prevents.
            if (!_completedThisBand.Add(reaction)) return;

            _running.Remove(reaction);
        }

        void FinishBand(bool timedOut)
        {
            if (verboseLogging)
            {
                Debug.Log($"[FeatureReveal] SEQ t={Time.unscaledTime:F2} BAND END timedOut={timedOut} "
                          + $"stillQueued={_pending.Count}");
            }

            // Cancel BEFORE dropping them: a straggler the watchdog gives up on still owns its
            // claims, holds and subscriptions, and nothing else would ever release them.
            if (timedOut) CancelReactions(_running, "watchdog");

            _bandActive = false;
            _running.Clear();
            _completedThisBand.Clear();
        }
    }
}
