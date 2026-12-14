namespace Hung.Feel
{
    /// <summary>How a looping <see cref="FeelTimeline"/> starts its next pass.</summary>
    public enum LoopMode
    {
        /// <summary>Every pass plays forward from the start.</summary>
        Restart,
        /// <summary>Every second pass plays time-reversed, ending each tween at <c>apply(0f)</c>.</summary>
        Yoyo
    }
}
