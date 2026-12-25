using System;

namespace Hung.AutoTest.Link
{
    /// <summary>One request line from the PC. <see cref="args"/> is JSON text, kept as text so the package needs no JSON tree.</summary>
    [Serializable]
    public sealed class AgentLinkRequest
    {
        public string id;
        public string cmd;
        public string name;
        public string args;
        /// <summary>Real seconds; 0 or less uses <see cref="AgentLinkSession.DefaultTimeout"/>.</summary>
        public float timeout;
    }

    /// <summary>One response line. <see cref="data"/> is JSON text.</summary>
    [Serializable]
    public sealed class AgentLinkResponse
    {
        public string id;
        public string status;
        public string message;
        public string data;

        public static AgentLinkResponse Create(string id, string status, string message = "", string data = "") =>
            new AgentLinkResponse { id = id, status = status, message = message, data = data };
    }

    public static class AgentLinkStatus
    {
        /// <summary>The command ran, or the check holds.</summary>
        public const string Passed = "passed";
        /// <summary>The game did not do what was asked: a finding about the game.</summary>
        public const string Failed = "failed";
        /// <summary>The request itself could not run: unknown name, bad JSON, handler exception.</summary>
        public const string Error = "error";
        /// <summary>The app is in the background, for example behind an ad. Ask again with "wait".</summary>
        public const string Paused = "paused";
    }
}
