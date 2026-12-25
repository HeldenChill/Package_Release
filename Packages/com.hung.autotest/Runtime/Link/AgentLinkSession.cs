using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hung.AutoTest.Link
{
    /// <summary>Runs agent link requests on the main thread, one at a time. Knows nothing about sockets.</summary>
    public sealed class AgentLinkSession : IDisposable
    {
        public const int LinkVersion = 1;
        public const float DefaultTimeout = 30f;

        [Serializable]
        private sealed class HelloData
        {
            public string gameId;
            public string appVersion;
            public int linkVersion;
            public string[] actions;
        }

        [Serializable]
        private sealed class LogData
        {
            public List<string> errors = new List<string>();
        }

        private readonly IAutoTestLinkHandler handler;
        private readonly IRuntimeSnapshotBuilder snapshots;
        private readonly Func<float> clock;
        private readonly AutoTestLogCollector logs = new AutoTestLogCollector();
        private bool begun;

        public AgentLinkSession(IAutoTestLinkHandler handler, IRuntimeSnapshotBuilder snapshots, Func<float> clock)
        {
            this.handler = handler ?? throw new ArgumentNullException(nameof(handler));
            this.snapshots = snapshots ?? throw new ArgumentNullException(nameof(snapshots));
            this.clock = clock ?? (() => Time.realtimeSinceStartup);
            logs.Start(null);
        }

        /// <summary>Calls <paramref name="done"/> exactly once.</summary>
        public IEnumerator Run(AgentLinkRequest request, Action<AgentLinkResponse> done)
        {
            AutoTestContext context = new AutoTestContext();
            context.Begin("agent-link", "agent-link", null);
            float timeout = request.timeout > 0f ? request.timeout : DefaultTimeout;
            switch (request.cmd)
            {
                case "hello":
                    done(Reply(request, AgentLinkStatus.Passed, "", JsonUtility.ToJson(new HelloData
                    {
                        gameId = handler.GameId,
                        appVersion = Application.version,
                        linkVersion = LinkVersion,
                        actions = handler.Actions.ToArray()
                    })));
                    return Empty();
                case "state":
                    done(WithSnapshot(request, AgentLinkStatus.Passed, "", context));
                    return Empty();
                case "logs":
                    done(Reply(request, AgentLinkStatus.Passed, "", TakeErrors()));
                    return Empty();
                case "begin":
                    if (begun) return Refuse(request, "A run is already open; send end first.", done);
                    begun = true;
                    return RunHandler(request, () => handler.Begin(request.args, context), context, timeout, done);
                case "end":
                    if (!begun) return Refuse(request, "No run is open; send begin first.", done);
                    begun = false;
                    return RunHandler(request, () => handler.End(context), context, timeout, done);
                case "do":
                    if (!begun) return Refuse(request, "No run is open; send begin first.", done);
                    if (!handler.Actions.Contains(request.name)) return Refuse(request, $"Unknown action '{request.name}'.", done);
                    return RunHandler(request, () => handler.Execute(request.name, request.args, context), context, timeout, done);
                case "check":
                    return RunCheck(request, context, timeout, done);
                default:
                    return Refuse(request, $"Unknown command '{request.cmd}'.", done);
            }
        }

        public void Dispose() => logs.Stop();

        private IEnumerator RunHandler(AgentLinkRequest request, Func<IEnumerator> create, AutoTestContext context, float timeout, Action<AgentLinkResponse> done)
        {
            Exception thrown = null;
            var supervisor = new AutoTestRoutineSupervisor(Guard(create, e => thrown = e), clock() + timeout, realtimeClock: clock, phaseName: request.cmd);
            while (supervisor.MoveNext()) yield return null;

            if (thrown != null)
                done(WithSnapshot(request, AgentLinkStatus.Error, thrown.ToString(), context));
            else if (supervisor.PhaseResult == SupervisorPhaseResult.TimedOut)
                done(WithSnapshot(request, AgentLinkStatus.Failed, $"timeout: {request.name ?? request.cmd} did not finish in {timeout:0.#} s", context));
            else if (supervisor.FirstFailure != null)
                done(WithSnapshot(request, AgentLinkStatus.Error, supervisor.FirstFailure.message, context));
            else if (context.Failures.Count > 0)
                done(WithSnapshot(request, AgentLinkStatus.Failed, string.Join("\n", context.Failures.Select(f => f.message)), context));
            else
                done(WithSnapshot(request, AgentLinkStatus.Passed, "", context));
        }

        // A handler may throw before its first yield; run it inside the supervisor so both cases look the same.
        private static IEnumerator Guard(Func<IEnumerator> create, Action<Exception> onCreateFailed)
        {
            IEnumerator routine = null;
            try { routine = create(); }
            catch (Exception e) { onCreateFailed(e); }
            if (routine != null) yield return routine;
        }

        private IEnumerator RunCheck(AgentLinkRequest request, AutoTestContext context, float timeout, Action<AgentLinkResponse> done)
        {
            IAutoTestAssertion assertion;
            var config = new AutoTestAssertionConfig();
            try
            {
                if (!string.IsNullOrEmpty(request.args)) JsonUtility.FromJsonOverwrite(request.args, config);
                config.assertionId = request.name;
                config.timeoutSeconds = 0f;   // this loop waits; game assertions may answer Passed while their own timeout runs
                assertion = AutoTestAssertionRegistry.TryCreate(request.name, config);
                assertion?.OnTestStarted(context);
            }
            catch (Exception e)
            {
                done(Reply(request, AgentLinkStatus.Error, e.Message));
                yield break;
            }
            if (assertion == null)
            {
                done(Reply(request, AgentLinkStatus.Error, $"Unknown assertion '{request.name}'."));
                yield break;
            }

            float deadline = clock() + timeout;
            while (true)
            {
                AutoTestAssertionResult result;
                try
                {
                    context.LatestSnapshot = snapshots.Build(context);
                    result = assertion.Evaluate(context.LatestSnapshot, context);
                }
                catch (Exception e)
                {
                    done(Reply(request, AgentLinkStatus.Error, e.ToString()));
                    yield break;
                }
                if (result.status == AutoTestAssertionStatus.Passed)
                {
                    done(WithSnapshot(request, AgentLinkStatus.Passed, "", context));
                    yield break;
                }
                if (clock() >= deadline)
                {
                    done(WithSnapshot(request, AgentLinkStatus.Failed, result.message, context));
                    yield break;
                }
                yield return null;
            }
        }

        private static IEnumerator Empty() { yield break; }

        private static IEnumerator Refuse(AgentLinkRequest request, string message, Action<AgentLinkResponse> done)
        {
            done(Reply(request, AgentLinkStatus.Error, message));
            return Empty();
        }

        private AgentLinkResponse WithSnapshot(AgentLinkRequest request, string status, string message, AutoTestContext context)
        {
            string data = "";
            try { data = JsonUtility.ToJson(snapshots.Build(context)); }
            catch (Exception e) { message = (string.IsNullOrEmpty(message) ? "" : message + "\n") + "snapshot failed: " + e.Message; status = AgentLinkStatus.Error; }
            return Reply(request, status, message, data);
        }

        private string TakeErrors()
        {
            var data = new LogData();
            foreach (AutoTestLogEntry entry in logs.Entries)
                if (entry.type == LogType.Error || entry.type == LogType.Exception || entry.type == LogType.Assert)
                    data.errors.Add(entry.condition + "\n" + entry.stackTrace);
            logs.Clear();
            return JsonUtility.ToJson(data);
        }

        private static AgentLinkResponse Reply(AgentLinkRequest request, string status, string message, string data = "") =>
            AgentLinkResponse.Create(request.id, status, message, data);
    }
}
