using System;

namespace Hung.Tutorial.Core
{
    public interface ITutorialWaiter
    {
        IDisposable Wait(float seconds, bool unscaled, Action completed);
    }
}
