using System;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// Player-input block held while a reaction band that blocks input is running. The kit owns no
    /// input system: the game installs <see cref="DefaultSink"/> (true = disable input). Calls only go
    /// through on a change, never twice for the same state.
    /// </summary>
    public static class ReactionInputBlock
    {
        static bool held;

        /// <summary>Game-installed input switch; no-op until a game sets it.</summary>
        public static Action<bool> DefaultSink = _ => { };

        /// <summary>Active sink; tests replace it, <see cref="ResetSinkToDefault"/> restores the game's.</summary>
        public static Action<bool> Sink;

        public static bool IsHolding => held;

        public static void ResetSinkToDefault() => Sink = null;

        public static void Apply(bool shouldBlock) => Set(shouldBlock);

        public static void ReleaseIfHeld() => Set(false);

        static void Set(bool shouldHold)
        {
            if (shouldHold == held) return;
            held = shouldHold;
            (Sink ?? DefaultSink)?.Invoke(shouldHold);
        }
    }
}
