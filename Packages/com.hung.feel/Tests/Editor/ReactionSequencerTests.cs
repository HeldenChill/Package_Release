using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hung.Feel.Juice;
using UnityEngine;

namespace Hung.Feel.Tests
{
    /// <summary>
    /// Ordering guarantees of <see cref="ReactionSequencer"/> (BUG-0315). These are the
    /// properties the icon-fly/tutorial fix depends on; a regression here silently restores the
    /// original bug, where both systems ran in uncontrolled EventBus order.
    /// </summary>
    public class ReactionSequencerTests
    {
        readonly List<GameObject> _spawned = new();

        ReactionSequencer NewSequencer(float watchdogSeconds = 5f)
        {
            GameObject go = new GameObject("SequencerUnderTest");
            _spawned.Add(go);
            ReactionSequencer seq = go.AddComponent<ReactionSequencer>();
            SetPrivateField(seq, "watchdogSeconds", watchdogSeconds);
            return seq;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _spawned.Count; i++)
            {
                if (_spawned[i] != null) UnityEngine.Object.DestroyImmediate(_spawned[i]);
            }
            _spawned.Clear();
        }

        // Update is private and EditMode has no player loop; drive it directly so these tests
        // exercise the real tick logic rather than a reimplementation of it.
        static void Tick(ReactionSequencer seq)
        {
            typeof(ReactionSequencer)
                .GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(seq, null);
        }

        static void SetPrivateField(object target, string field, object value)
        {
            typeof(ReactionSequencer)
                .GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(target, value);
        }

        sealed class FakeReaction : IUiReaction
        {
            readonly Action<FakeReaction> _onRun;
            public FakeReaction(string name, int priority, Action<FakeReaction> onRun = null)
            {
                Name = name;
                Priority = priority;
                _onRun = onRun;
            }

            public int Priority { get; }
            public string Name { get; }
            public bool Started { get; private set; }
            Action _complete;

            public void Run(Action onComplete)
            {
                Started = true;
                _complete = onComplete;
                _onRun?.Invoke(this);
            }

            /// <summary>Finish an intentionally-async reaction.</summary>
            public void Complete() => _complete?.Invoke();
        }

        [Test]
        public void HigherPriorityBand_RunsBeforeLowerPriorityBand()
        {
            ReactionSequencer seq = NewSequencer();
            List<string> order = new();

            FakeReaction low = new("tutorial", 50, r => { order.Add(r.Name); r.Complete(); });
            FakeReaction high = new("fly", 100, r => { order.Add(r.Name); r.Complete(); });

            // Enqueued lowest-first on purpose: this is the bug's shape — arrival order must not
            // decide run order.
            seq.Enqueue(low);
            seq.Enqueue(high);

            Tick(seq); // high band
            Tick(seq); // low band

            Assert.That(order, Is.EqualTo(new[] { "fly", "tutorial" }),
                "Higher priority must run first regardless of enqueue order.");
        }

        [Test]
        public void LowerPriority_DoesNotStart_UntilHigherPriorityCompletes()
        {
            ReactionSequencer seq = NewSequencer();

            FakeReaction slowHigh = new("fly", 100);          // never completes on its own
            FakeReaction low = new("tutorial", 50, r => r.Complete());

            seq.Enqueue(slowHigh);
            seq.Enqueue(low);

            Tick(seq);
            Assert.That(slowHigh.Started, Is.True);
            Assert.That(low.Started, Is.False, "Low band must wait for the high band to finish.");

            Tick(seq);
            Assert.That(low.Started, Is.False, "Still waiting — the high reaction has not completed.");

            slowHigh.Complete();
            Tick(seq); // high band settles
            Tick(seq); // low band starts

            Assert.That(low.Started, Is.True, "Low band must start once the high band completed.");
        }

        [Test]
        public void EqualPriority_RunsConcurrentlyInOneBand()
        {
            ReactionSequencer seq = NewSequencer();

            FakeReaction a = new("a", 100);
            FakeReaction b = new("b", 100);
            seq.Enqueue(a);
            seq.Enqueue(b);

            Tick(seq);

            Assert.That(a.Started && b.Started, Is.True,
                "Equal priorities are one band and start together.");
        }

        [Test]
        public void Watchdog_ForcesBandOn_WhenReactionNeverCompletes()
        {
            // The failure this guards: a reaction awaiting something that never happens. The
            // refuted _OnClose fix was exactly that — popupWentInactive=never for the whole run.
            ReactionSequencer seq = NewSequencer(watchdogSeconds: 0f);

            FakeReaction stuck = new("stuck", 100);
            FakeReaction low = new("tutorial", 50, r => r.Complete());
            seq.Enqueue(stuck);
            seq.Enqueue(low);

            // The watchdog logs a warning naming the straggler; that is intended output here.
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            Tick(seq); // starts stuck band, deadline already passed
            Tick(seq); // watchdog fires
            Tick(seq); // low band starts

            Assert.That(low.Started, Is.True,
                "A never-completing reaction must not strand the queue forever.");
        }

        /// <summary>A reaction that reports it is blocked on the player, like the reward popup.</summary>
        sealed class AwaitingInputReaction : IUiReaction, IUiReactionAwaitingInput
        {
            public AwaitingInputReaction(string name, int priority)
            {
                Name = name;
                Priority = priority;
                IsAwaitingUserInput = true;
            }

            public int Priority { get; }
            public string Name { get; }
            public bool IsAwaitingUserInput { get; set; }
            public bool Started { get; private set; }
            Action _complete;

            public void Run(Action onComplete)
            {
                Started = true;
                _complete = onComplete;
            }

            public void Complete() => _complete?.Invoke();
        }

        [Test]
        public void Watchdog_DoesNotFire_WhileReactionIsAwaitingUserInput()
        {
            // The live failure this guards (2026-08-30): UnlockPopupReaction's span is
            // popup open -> player taps Confirm -> fly -> land. The middle step is unbounded human
            // reading time, so a player who lingered past watchdogSeconds tripped the watchdog.
            // The band was force-completed and the tutorial (band 25) spoke while the unlock icons
            // were still visibly flying.
            ReactionSequencer seq = NewSequencer(watchdogSeconds: 0f);

            AwaitingInputReaction popup = new("reward-popup", 150);
            FakeReaction tutorial = new("tutorial", 25, r => r.Complete());
            seq.Enqueue(popup);
            seq.Enqueue(tutorial);

            Tick(seq); // starts the popup band; deadline already elapsed
            Tick(seq); // watchdog would fire here if input were not being awaited
            Tick(seq);

            Assert.That(tutorial.Started, Is.False,
                "While a reaction is awaiting the player, the watchdog must NOT force the band on " +
                "and release a lower band.");

            // The player acts: from here it is machine work again and the band completes normally.
            popup.IsAwaitingUserInput = false;
            popup.Complete();
            Tick(seq);
            Tick(seq);

            Assert.That(tutorial.Started, Is.True,
                "Once the player has acted and the reaction completes, the next band runs.");
        }

        [Test]
        public void Watchdog_StillFires_AfterUserInputIsNoLongerAwaited()
        {
            // The hold must not become a way to opt out of the watchdog entirely: once the
            // reaction stops reporting it awaits input, a genuine hang must still be broken.
            ReactionSequencer seq = NewSequencer(watchdogSeconds: 0f);

            AwaitingInputReaction stuck = new("stuck-after-input", 150);
            FakeReaction tutorial = new("tutorial", 25, r => r.Complete());
            seq.Enqueue(stuck);
            seq.Enqueue(tutorial);

            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            Tick(seq);
            Tick(seq);
            Assert.That(tutorial.Started, Is.False, "Held while awaiting input.");

            // Player acted, but the reaction now hangs without ever completing.
            stuck.IsAwaitingUserInput = false;

            Tick(seq); // watchdog fires
            Tick(seq); // next band starts

            Assert.That(tutorial.Started, Is.True,
                "A reaction that hangs AFTER the player acted must still be force-completed.");
        }

        [Test]
        public void ThrowingReaction_IsTreatedAsComplete_AndQueueDrains()
        {
            ReactionSequencer seq = NewSequencer();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            FakeReaction thrower = new("bad", 100, _ => throw new InvalidOperationException("boom"));
            FakeReaction low = new("tutorial", 50, r => r.Complete());
            seq.Enqueue(thrower);
            seq.Enqueue(low);

            Tick(seq); // thrower runs, throws, counts as complete; band empties synchronously
            Tick(seq);

            Assert.That(low.Started, Is.True,
                "One throwing enrollee must not freeze every later reaction.");
        }

        [Test]
        public void DoubleCompletion_DoesNotEndTheBandEarly()
        {
            // A reaction calling onComplete twice must not evict a sibling from the running band —
            // that would let a lower band start while a peer is still working.
            ReactionSequencer seq = NewSequencer();

            FakeReaction chatty = new("chatty", 100, r => { r.Complete(); r.Complete(); });
            FakeReaction peer = new("peer", 100);   // same band, still running
            FakeReaction low = new("tutorial", 50, r => r.Complete());

            seq.Enqueue(chatty);
            seq.Enqueue(peer);
            seq.Enqueue(low);

            Tick(seq);
            Assert.That(low.Started, Is.False,
                "Double-completion must not be counted as the peer completing.");

            peer.Complete();
            Tick(seq);
            Tick(seq);
            Assert.That(low.Started, Is.True);
        }

        [Test]
        public void ReactionEnqueuedDuringItsOwnBand_JoinsALaterBand()
        {
            ReactionSequencer seq = NewSequencer();
            ReactionSequencer captured = seq;

            FakeReaction late = new("late", 999, r => r.Complete());
            FakeReaction first = new("first", 100, r =>
            {
                captured.Enqueue(late); // higher priority, but arrives mid-band
                r.Complete();
            });

            seq.Enqueue(first);
            Tick(seq);

            Assert.That(late.Started, Is.False,
                "A reaction enqueued mid-band must not join the running band.");

            Tick(seq);
            Assert.That(late.Started, Is.True, "It runs in the next band.");
        }

        [Test]
        public void IsIdle_TrueWhenNothingQueued()
        {
            ReactionSequencer seq = NewSequencer();
            Assert.That(seq.IsIdle, Is.True);

            seq.Enqueue(new FakeReaction("x", 1, r => r.Complete()));
            Assert.That(seq.IsIdle, Is.False);

            Tick(seq);
            Assert.That(seq.IsIdle, Is.True, "Queue drained — back to idle.");
        }

        // ---------------------------------------------------------------- FindPending (BUG-0319)

        [Test]
        public void FindPending_ReturnsAnEnqueuedReaction_MatchingThePredicate()
        {
            ReactionSequencer seq = NewSequencer();
            FakeReaction features = new FakeReaction("features", 150);
            seq.Enqueue(new FakeReaction("items", 200));
            seq.Enqueue(features);

            FakeReaction found = seq.FindPending<FakeReaction>(r => r.Priority == 150);

            Assert.That(found, Is.SameAs(features),
                "A caller must be able to fold new rows into the not-yet-started reaction of the " +
                "same priority instead of enqueuing a peer that shares its band.");
        }

        [Test]
        public void FindPending_ReturnsNull_WhenNoPendingReactionMatches()
        {
            ReactionSequencer seq = NewSequencer();
            seq.Enqueue(new FakeReaction("items", 200));

            Assert.That(seq.FindPending<FakeReaction>(r => r.Priority == 150), Is.Null,
                "No match means the caller enqueues a fresh reaction.");
        }

        [Test]
        public void FindPending_IgnoresAReactionThatHasAlreadyStarted()
        {
            ReactionSequencer seq = NewSequencer();
            // Never completes, so it is still RUNNING (not pending) when we look.
            seq.Enqueue(new FakeReaction("features", 150));
            Tick(seq);

            Assert.That(seq.FindPending<FakeReaction>(r => r.Priority == 150), Is.Null,
                "A running reaction has already drawn its popup — merging rows into it would not " +
                "redraw them, so it must not be offered as a merge target.");
        }

        // ---- Input block (unlock reward sequence) ----------------------------------------
        //
        // SInput.Ins is null in EditMode and the block null-guards it, so these assert the block's
        // own held/released state. That IS the property under test: the pairing logic is what can
        // strand SInput's refcount, not the call itself.

        // Outside play mode Singleton<SInput>.Ins auto-creates an instance whose Awake never ran,
        // so its inputActions is null and Disable()/Enable() throw. Swap the sink for a no-op: the
        // property under test is the hold/release PAIRING, which is what can strand SInput's
        // refcount and lock the player out.
        [SetUp]
        public void StubInputSinkBeforeEachTest()
        {
            ReactionInputBlock.Sink = _ => { };
            ReactionInputBlock.ReleaseIfHeld();
        }

        [TearDown]
        public void ReleaseBlockAfterEachTest()
        {
            ReactionInputBlock.ReleaseIfHeld();
            ReactionInputBlock.ResetSinkToDefault();
        }

        /// <summary>Opted into the input block, the way UnlockPopupReaction is.</summary>
        sealed class BlockingReaction : IUiReaction, IUiReactionBlocksInput, IUiReactionAwaitingInput
        {
            public BlockingReaction(string name, int priority)
            {
                Name = name;
                Priority = priority;
            }

            public int Priority { get; }
            public string Name { get; }
            public bool BlocksPlayerInput { get; set; } = true;
            public bool IsAwaitingUserInput { get; set; }
            public bool Started { get; private set; }
            Action _complete;

            public void Run(Action onComplete)
            {
                Started = true;
                _complete = onComplete;
            }

            public void Complete() => _complete?.Invoke();
        }

        [Test]
        public void InputBlock_IsNotTaken_ByAReactionThatDidNotOptIn()
        {
            // Gameplay shares this sequencer (end-wave hold, level loading) and runs its own icon
            // flies — Tomato SP's food-fly. Blocking on "a band is running" would freeze input
            // during ordinary play, which is why the block is opt-in.
            ReactionSequencer seq = NewSequencer();
            seq.Enqueue(new FakeReaction("gameplay-fly", 200));

            Tick(seq);

            Assert.That(ReactionInputBlock.IsHolding, Is.False,
                "A reaction that does not implement IUiReactionBlocksInput must leave input alone.");
        }

        [Test]
        public void InputBlock_StaysHeld_AcrossTheGapBetweenTwoBands()
        {
            // The real reward shape: pet/support popup (200) then feature popup (150). A band ENDS
            // before the next starts, so a per-reaction hold would lift in that gap and let a tap
            // land mid-sequence. This is the window the whole feature exists to close.
            ReactionSequencer seq = NewSequencer();
            BlockingReaction items = new("items", 200);
            BlockingReaction features = new("features", 150);
            seq.Enqueue(items);
            seq.Enqueue(features);

            Tick(seq);
            // The items band is running and NOT awaiting the player (its popup is already
            // dismissed; this is the fly). That is what establishes the hold.
            Assert.That(ReactionInputBlock.IsHolding, Is.True, "Block must engage once a band runs.");

            items.Complete();

            // The hand-off takes TWO ticks, and that is the whole point: this tick only runs
            // FinishBand (items band ends, nothing running), and the features band does not start
            // until the next one. Asserting the block across BOTH ticks is what proves it does not
            // lift in the gap — reading _running alone released it exactly here.
            Tick(seq);
            Assert.That(ReactionInputBlock.IsHolding, Is.True,
                "Block must survive the tick where the items band ended and nothing is running yet.");

            Tick(seq);
            Assert.That(features.Started, Is.True, "Guard: the features band is now running.");
            Assert.That(ReactionInputBlock.IsHolding, Is.True,
                "Input must stay blocked through the 200 -> 150 hand-off, not lift between bands.");

            Assert.That(features.Started, Is.True,
                "Guard: the features band must actually be running before we complete it.");
            features.Complete();

            // Completing empties _running, but _bandActive stays true until a tick runs
            // TickRunningBand -> FinishBand. Tick until genuinely idle rather than assuming a
            // fixed count; the bound just stops a bug here becoming an infinite loop.
            for (int i = 0; i < 5 && !seq.IsIdle; i++) Tick(seq);

            Assert.That(seq.IsIdle, Is.True, "Guard: the queue really is drained.");
            Assert.That(ReactionInputBlock.IsHolding, Is.False,
                "Block must release once the queue is idle.");
        }

        [Test]
        public void InputBlock_IsNotTaken_WhileTheOnScreenPopupAwaitsConfirm_WithMoreWorkQueued()
        {
            // Owner-reported stall: "I cannot click confirm to continue the icon fly." The pet
            // popup (200) was on screen awaiting Confirm while the feature popup (150) sat in
            // _pending, never run — so its IsAwaitingUserInput was still false and it read as
            // unattended work. Counting pending reactions unconditionally blocked the very tap
            // that would have advanced the sequence: a deadlock, not a small timing gap.
            ReactionSequencer seq = NewSequencer();
            BlockingReaction onScreen = new("pet-popup", 200) { IsAwaitingUserInput = true };
            BlockingReaction queued = new("feature-popup", 150);
            seq.Enqueue(onScreen);
            seq.Enqueue(queued);

            Tick(seq);

            Assert.That(onScreen.Started, Is.True, "Guard: the pet popup band is the running one.");
            Assert.That(queued.Started, Is.False, "Guard: the feature popup is still only queued.");
            Assert.That(ReactionInputBlock.IsHolding, Is.False,
                "Confirm must stay tappable while a popup awaits the player, however much work is " +
                "queued behind it — otherwise the sequence can never advance.");
        }

        [Test]
        public void InputBlock_ReleasesWhileAReactionAwaitsThePlayer()
        {
            // Option 2, and the reason it was chosen: a reaction awaiting input holds the watchdog
            // off indefinitely. Blocking through that would deadlock — the band waits for a Confirm
            // the player can no longer tap.
            ReactionSequencer seq = NewSequencer();
            BlockingReaction popup = new("reward-popup", 150) { IsAwaitingUserInput = true };
            seq.Enqueue(popup);

            Tick(seq);
            Assert.That(ReactionInputBlock.IsHolding, Is.False,
                "While the sequence waits on the player, input must be free or Confirm is untappable.");

            // Player acted; the machine-driven tail (the fly) must be blocked again.
            popup.IsAwaitingUserInput = false;
            Tick(seq);

            Assert.That(ReactionInputBlock.IsHolding, Is.True,
                "Once the player has acted, the fly runs unattended and must be protected.");
        }

        [Test]
        public void InputBlock_ReleaseIsIdempotent_AndSurvivesADoubleRelease()
        {
            // SInput.Disable/Enable is a REFCOUNT shared with the gate intro and the tutorial. An
            // unpaired Enable would drive it negative and lift a block somebody else is holding —
            // which is why the block tracks its own held state rather than calling through blindly.
            int calls = 0;
            bool lastValue = false;
            ReactionInputBlock.Sink = v => { calls++; lastValue = v; };

            ReactionInputBlock.Apply(true);
            ReactionInputBlock.Apply(true); // already held — must not call through twice
            Assert.That(calls, Is.EqualTo(1), "Re-asserting an existing hold must not re-Disable.");
            Assert.That(lastValue, Is.True);

            ReactionInputBlock.ReleaseIfHeld();
            ReactionInputBlock.ReleaseIfHeld(); // already released — must not call through twice
            Assert.That(calls, Is.EqualTo(2), "A double release must not drive the refcount negative.");
            Assert.That(lastValue, Is.False);
            Assert.That(ReactionInputBlock.IsHolding, Is.False);
        }

        // ---- Cancellation (BUG-261013-ff44) ----------------------------------------------
        //
        // A reaction that holds resources (event bindings, fly claims, feature holds) must release
        // them when the sequencer gives up on it. Before this, a watchdog force-on, a throw, or the
        // host being destroyed dropped the reaction while its claims and holds stayed live.

        /// <summary>Opted into cancellation the way UnlockPopupReaction is; records every cancel.</summary>
        sealed class CancellableReaction : IUiReaction, IUiReactionCancellable
        {
            readonly Action<CancellableReaction> _onRun;
            Action _complete;

            public CancellableReaction(string name, int priority, Action<CancellableReaction> onRun = null)
            {
                Name = name;
                Priority = priority;
                _onRun = onRun;
            }

            public int Priority { get; }
            public string Name { get; }
            public bool Started { get; private set; }
            public List<string> CancelReasons { get; } = new();

            public void Run(Action onComplete)
            {
                Started = true;
                _complete = onComplete;
                _onRun?.Invoke(this);
            }

            public void Complete() => _complete?.Invoke();
            public void Cancel(string reason) => CancelReasons.Add(reason);
        }

        [Test]
        public void Watchdog_CancelsACancellableStraggler_BeforeForcingTheBandOn()
        {
            ReactionSequencer seq = NewSequencer(watchdogSeconds: 0f);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            CancellableReaction stuck = new("stuck-fly", 150);
            FakeReaction low = new("tutorial", 50, r => r.Complete());
            seq.Enqueue(stuck);
            seq.Enqueue(low);

            Tick(seq); // starts the stuck band, deadline already passed
            Tick(seq); // watchdog fires
            Tick(seq); // low band starts

            Assert.That(stuck.CancelReasons, Is.EqualTo(new[] { "watchdog" }),
                "A reaction the watchdog gives up on must be told, so it releases its claims and holds.");
            Assert.That(low.Started, Is.True);
        }

        [Test]
        public void CompletedReaction_IsNeverCancelled()
        {
            ReactionSequencer seq = NewSequencer(watchdogSeconds: 0f);
            CancellableReaction done = new("done", 150, r => r.Complete());
            seq.Enqueue(done);

            Tick(seq);
            Tick(seq);

            Assert.That(done.CancelReasons, Is.Empty,
                "Cancel is for abandoned work only; a reaction that completed must not be cancelled.");
        }

        [Test]
        public void ThrowingCancellableReaction_IsCancelled_SoItsResourcesAreReleased()
        {
            ReactionSequencer seq = NewSequencer();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            CancellableReaction thrower = new("bad", 100, _ => throw new InvalidOperationException("boom"));
            seq.Enqueue(thrower);
            Tick(seq);

            Assert.That(thrower.CancelReasons, Is.EqualTo(new[] { "threw" }));
        }

        [Test]
        public void CancelAll_CancelsRunningAndPendingCancellables_AndLeavesTheSequencerIdle()
        {
            ReactionSequencer seq = NewSequencer();
            CancellableReaction running = new("feature-popup", 150);
            CancellableReaction pending = new("later-popup", 100);
            FakeReaction plain = new("plain", 100);
            seq.Enqueue(running);
            seq.Enqueue(pending);
            seq.Enqueue(plain);

            Tick(seq);
            Assert.That(running.Started, Is.True, "Guard: the 150 band is running.");

            seq.CancelAll("test teardown");

            Assert.That(running.CancelReasons, Is.EqualTo(new[] { "test teardown" }));
            Assert.That(pending.CancelReasons, Is.EqualTo(new[] { "test teardown" }),
                "A pending reaction can already own holds taken at construction; it must be cancelled too.");
            Assert.That(seq.IsIdle, Is.True);

            Tick(seq);
            Assert.That(pending.Started, Is.False, "A cancelled pending reaction must never run.");
            Assert.That(plain.Started, Is.False, "Cancelled work must not resume on the next tick.");
        }


        // NOTE: the teardown safety net (OnDisable/OnDestroy releasing a stranded block) is NOT
        // covered by an EditMode test. A component added outside play mode never receives
        // OnEnable, so DestroyImmediate does not invoke OnDisable/OnDestroy — verified directly:
        // the block was still held after DestroyImmediate, with the release wired correctly. A
        // test asserting it here would be red by design against working code. It needs PlayMode.
    }
}
