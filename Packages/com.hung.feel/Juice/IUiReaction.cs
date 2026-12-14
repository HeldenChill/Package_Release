using System;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// One system's response to a UI event, ordered against other systems' responses to the SAME
    /// event by <see cref="ReactionSequencer"/>.
    ///
    /// Exists because an EventBus raise runs every subscriber synchronously in subscription order,
    /// which nothing controls — so two independent systems reacting to one popup close (the icon
    /// fly and the tutorial's await_reward_closed gate) had no way to say "fly first, tutorial
    /// after". See .cursor/plans/design/ui-reaction-sequencer.md and BUG-0315.
    /// </summary>
    public interface IUiReaction
    {
        /// <summary>Higher runs first. Equal priorities run concurrently, as one band.</summary>
        int Priority { get; }

        /// <summary>
        /// Short label for logs — which reaction stalled, jumped a band, or threw. Keep it stable;
        /// diagnostics are matched on it by eye, not by code.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Do the work, then call <paramref name="onComplete"/> — exactly once, whenever finished.
        /// Calling it synchronously is fine (a reaction with nothing to wait for should).
        ///
        /// A reaction that never completes does NOT stall the queue forever: the sequencer's
        /// watchdog forces the band on. That is a safety net for a bug, not a supported way to
        /// opt out — a reaction that cannot do its work should complete immediately instead.
        /// </summary>
        void Run(Action onComplete);
    }

    /// <summary>
    /// Opt-in for a reaction whose duration legitimately includes waiting on the PLAYER.
    ///
    /// The watchdog exists to break a reaction stuck on a bug, and its budget is sized for machine
    /// work — the icon fly is well under a second. But a reaction that shows a popup and waits for
    /// Confirm owns an unbounded human read time, so it blew the budget whenever the player paused
    /// to read, force-completing the band and releasing the tutorial while icons were still flying.
    ///
    /// A reaction reporting true here has its deadline held off. That is NOT a licence to never
    /// complete: it must return false the moment the player has acted, so the watchdog resumes
    /// guarding the machine-driven part.
    /// </summary>
    public interface IUiReactionAwaitingInput
    {
        /// <summary>True while this reaction is blocked on the player, not on a bug.</summary>
        bool IsAwaitingUserInput { get; }
    }

    /// <summary>
    /// Opt-in for a reaction whose unattended stretches must run with player input held down.
    ///
    /// OPT-IN, never blanket: the sequencer also carries reactions that run during normal gameplay
    /// — the end-wave hold, level loading — and gameplay has its own icon flies (Tomato SP's
    /// food-fly) that must NOT take input away from the player. Blocking on "a band is running"
    /// would have locked input during those. Only the unlock reward chain, whose whole point is
    /// that the player must not act until the icons have landed, sets this.
    ///
    /// The block is lifted automatically whenever the reaction also reports
    /// <see cref="IUiReactionAwaitingInput.IsAwaitingUserInput"/> — otherwise a popup waiting on
    /// Confirm would deadlock against its own block.
    /// </summary>
    public interface IUiReactionBlocksInput
    {
        /// <summary>
        /// True while this reaction wants player input held. Read every tick, so a reaction may
        /// block only part of its span (e.g. the fly, but not the popup it opened first).
        /// </summary>
        bool BlocksPlayerInput { get; }
    }

    /// <summary>
    /// Opt-in for a reaction that holds resources (event bindings, fly claims, feature holds) which
    /// must be released when the sequencer gives up on it instead of waiting for its onComplete: a
    /// watchdog force-on, a throw inside Run, or the sequencer being disabled or destroyed (Play
    /// exit, teardown). BUG-261013-ff44: before this, those paths dropped the reaction while its
    /// claim, binding and holds stayed live.
    ///
    /// Called at most once per reaction, also for a reaction still PENDING (never run), because a
    /// reaction may take resources when constructed or merged. After Cancel the sequencer has
    /// already dropped the reaction, so it must not rely on its onComplete running anything. Cancel
    /// must not report success facts (a landed fly, a confirmed popup) that did not happen.
    /// </summary>
    public interface IUiReactionCancellable
    {
        void Cancel(string reason);
    }
}
