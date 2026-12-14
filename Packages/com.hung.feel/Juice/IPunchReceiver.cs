namespace Hung.Feel.Juice
{
    /// <summary>
    /// Lets a transform with its own feel coordinator own landing punches instead of getting a
    /// separate <see cref="FeelPunch"/> component that fights its other scale effects.
    /// </summary>
    public interface IPunchReceiver
    {
        void PlayPunch(float amplitude, float duration);
    }
}
