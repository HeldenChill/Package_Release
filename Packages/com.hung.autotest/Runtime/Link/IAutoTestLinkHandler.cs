using System.Collections;
using System.Collections.Generic;

namespace Hung.AutoTest.Link
{
    /// <summary>
    /// What a game implements to be driven over the agent link. Report a failed step with
    /// <see cref="AutoTestContext.AddFailure"/>; routines may yield what <see cref="AutoTestRoutineSupervisor"/> supports.
    /// </summary>
    public interface IAutoTestLinkHandler
    {
        string GameId { get; }
        IReadOnlyList<string> Actions { get; }
        /// <summary>Protects the player's data and puts the game into a test state.</summary>
        IEnumerator Begin(string argsJson, AutoTestContext context);
        IEnumerator Execute(string action, string argsJson, AutoTestContext context);
        /// <summary>Undoes <see cref="Begin"/>.</summary>
        IEnumerator End(AutoTestContext context);
    }
}
