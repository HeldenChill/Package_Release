using System;
using System.Collections.Generic;
using System.Linq;

namespace Hung.Tutorial.Core
{
    public sealed class WaitFactHandler : ITutorialNodeHandler
    {
        const string AcquiredStateKey = "wait.fact.target.acquired";

        public string TypeId => "wait.fact";

        public TutorialNodeResult Execute(ITutorialNodeContext context)
        {
            // A wait.fact node may author a targetKey + interactionPolicy (e.g. Tut_1.drag:
            // gameplay.trader.slot.1 / RestrictTargets). Those were previously ignored here, so
            // the authored restriction never applied and nothing ever resolved the target —
            // the node just span on Retry until its assertion timed out. Resolve and lease once
            // (latched like present.until, since this handler re-executes every tick), then fall
            // through to the fact check that actually completes the node.
            if (!string.IsNullOrEmpty(context.TargetKey)
                && !(context.TryGetState(AcquiredStateKey, out bool acquired) && acquired))
            {
                // Retry, NOT Defer: Defer calls RequeueCurrent, which sets IsRunning=false and
                // pushes the flow back onto the scheduler queue — but nothing in production ever
                // drains that queue (TutorialScheduler.TryTakeNext has no runtime caller), so a
                // Defer here kills the flow outright. Retry keeps this node live and re-polls it
                // next tick, which is what "the target has not spawned yet" actually means.
                if (context.Targets == null || !context.Targets.TryResolve(context.TargetKey, out object target))
                    return TutorialNodeResult.Retry("target.unavailable");

                // A controller may reject a target it cannot restrict — PvmTutorialUiBridge
                // THROWS on any non-RectTransform, and a wait.fact target is frequently a world
                // object (gameplay.trader.slot.1 is a trader offer GameObject, not UI). An
                // exception here would propagate to TutorialRunner.Tick, which catches it and
                // calls Stop("exception"), killing the whole flow. Resolving the target is the
                // part this node genuinely needs (it is what the gesture layer waits on); the
                // input lease is best-effort, so a controller that cannot take it must not end
                // the tutorial.
                IDisposable interactionToken = null;
                try
                {
                    interactionToken =
                        context.Interaction?.Acquire(context.InteractionPolicy, new List<object> { target });
                }
                catch (Exception)
                {
                    interactionToken = null;
                }

                if (interactionToken != null) context.Own(interactionToken);
                context.SetState(AcquiredStateKey, true);
            }

            string fact = context.Arguments.TryGetValue("fact", out string f) ? f : string.Empty;
            bool value = context.Facts?.Evaluate(fact, context.Arguments) ?? false;
            return value ? TutorialNodeResult.Success() : TutorialNodeResult.Retry("fact.false");
        }
    }

    public sealed class CommandHandler : ITutorialNodeHandler
    {
        public string TypeId => "command";

        public TutorialNodeResult Execute(ITutorialNodeContext context)
        {
            string command = context.Arguments.TryGetValue("command", out string c) ? c : string.Empty;
            return context.Commands != null
                ? context.Commands.Execute(command, context.Arguments)
                : TutorialNodeResult.Fail("no.command.bus");
        }
    }

    static class TutorialPresentationTargetResolver
    {
        public static TutorialNodeResult TryResolve(ITutorialNodeContext context,
            out object presentationTarget, out List<object> targets)
        {
            presentationTarget = null;
            targets = new List<object>();
            bool hasSingle = context.Arguments.TryGetValue("target", out string single) && !string.IsNullOrWhiteSpace(single);
            bool hasMany = context.Arguments.TryGetValue("targets", out string many) && !string.IsNullOrWhiteSpace(many);
            object primary = null;
            if (hasSingle && (context.Targets == null || !context.Targets.TryResolve(single.Trim(), out primary)))
                return TutorialNodeResult.Retry("target.unavailable");

            string[] keys = hasMany ? many.Split('|') : Array.Empty<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string rawKey in keys)
            {
                string key = rawKey.Trim();
                if (key.Length == 0 || !seen.Add(key))
                    return TutorialNodeResult.Fail("presentation.targets.invalid");
                if (context.Targets == null || !context.Targets.TryResolve(key, out object resolved))
                    return TutorialNodeResult.Retry("target.unavailable");
                targets.Add(resolved);
            }
            if (hasSingle) targets.Insert(0, primary);
            presentationTarget = hasSingle && hasMany
                ? new TutorialPresentationTargetGroup(primary, targets.GetRange(1, targets.Count - 1))
                : hasSingle ? primary
                : targets.Count > 0 ? new TutorialPresentationTargetGroup(targets) : null;
            return TutorialNodeResult.Success();
        }
    }

    public sealed class PresentHandler : ITutorialNodeHandler
    {
        public string TypeId => "present";

        public TutorialNodeResult Execute(ITutorialNodeContext context)
        {
            string presentation = context.Arguments.TryGetValue("presentation", out string p) ? p : string.Empty;
            TutorialNodeResult resolved = TutorialPresentationTargetResolver.TryResolve(
                context, out object target, out _);
            if (resolved.Disposition != TutorialNodeDisposition.Success) return resolved;

            IDisposable token = context.Presenter?.Present(presentation, target, context.Arguments);
            if (token != null) context.Own(token);

            return TutorialNodeResult.Success();
        }
    }

    public sealed class PresentUntilHandler : ITutorialNodeHandler
    {
        public const string TypeId = "present.until";
        const string StateKey = "present.until.acquired";

        string ITutorialNodeHandler.TypeId => PresentUntilHandler.TypeId;

        public TutorialNodeResult Execute(ITutorialNodeContext context)
        {
            context.Arguments.TryGetValue("presentation", out string presentation);
            if (string.IsNullOrEmpty(presentation))
                return TutorialNodeResult.Fail("presentation.required");

            context.Arguments.TryGetValue("until.fact", out string untilFact);
            context.Arguments.TryGetValue("until.target", out string untilTarget);
            bool hasFact = !string.IsNullOrEmpty(untilFact);
            bool hasTarget = !string.IsNullOrEmpty(untilTarget);
            if (hasFact == hasTarget)
                return TutorialNodeResult.Fail("completion.argument.invalid");

            if (!context.TryGetState(StateKey, out bool acquired) || !acquired)
            {
                TutorialNodeResult targetResult = TutorialPresentationTargetResolver.TryResolve(
                    context, out object primaryTarget, out List<object> interactionTargets);
                if (targetResult.Disposition != TutorialNodeDisposition.Success)
                {
                    // Retry, NOT Defer — same contract as WaitFactHandler above. Defer calls
                    // RequeueCurrent (IsRunning=false + enqueue) and nothing in production drains
                    // that queue, so a Defer here kills the flow permanently. "Not resolvable yet"
                    // is a transient condition; Retry keeps the node live and re-polls next tick.
                    return targetResult;
                }

                // Presentation canvases load asynchronously (PvmTutorialUiBridge.EnsureHandRequested
                // → Locator.UI.GetAddressableUI), so Present returns null for the first frame or
                // more after the node is entered. That is a transient load, not a failure.
                IDisposable presentationToken = context.Presenter?.Present(presentation, primaryTarget, context.Arguments);
                if (presentationToken == null)
                    return TutorialNodeResult.Retry("presentation.unavailable");

                context.Arguments.TryGetValue("policy", out string policyRaw);
                if (string.IsNullOrEmpty(policyRaw) ||
                    !Enum.TryParse(policyRaw, ignoreCase: true, out TutorialInteractionPolicy policy))
                {
                    presentationToken.Dispose();
                    return TutorialNodeResult.Fail("policy.invalid");
                }

                IDisposable interactionToken = context.Interaction?.Acquire(policy, interactionTargets);
                if (interactionToken == null && policy != TutorialInteractionPolicy.Guide)
                {
                    presentationToken.Dispose();
                    return TutorialNodeResult.Retry("interaction.unavailable");
                }

                context.Own(presentationToken);
                if (interactionToken != null) context.Own(interactionToken);
                context.SetState(StateKey, true);
            }

            // Optional early exit: the player took another way out (Tut_22: Start pressed instead of
            // a buy). Leaves through the "exit" edge so the graph can skip the remaining steps.
            if (context.Arguments.TryGetValue("until.exit_fact", out string exitFact)
                && !string.IsNullOrEmpty(exitFact)
                && (context.Facts?.Evaluate(exitFact, context.Arguments) ?? false))
                return TutorialNodeResult.Success("exit");

            bool complete = hasFact
                ? context.Facts?.Evaluate(untilFact, context.Arguments) ?? false
                : context.Targets?.TryResolve(untilTarget, out _) ?? false;

            return complete ? TutorialNodeResult.Success() : TutorialNodeResult.Retry("completion.pending");
        }
    }

    public sealed class ControlHandler : ITutorialNodeHandler
    {
        public string TypeId => "control";

        public TutorialNodeResult Execute(ITutorialNodeContext context)
        {
            List<object> targets = new List<object>();
            if (context.Arguments.TryGetValue("targets", out string targetsRaw) && !string.IsNullOrEmpty(targetsRaw))
            {
                foreach (string key in targetsRaw.Split('|'))
                {
                    if (context.Targets != null && context.Targets.TryResolve(key, out object target))
                        targets.Add(target);
                }
            }

            TutorialInteractionPolicy policy = TutorialInteractionPolicy.Guide;
            if (context.Arguments.TryGetValue("policy", out string policyRaw)
                && Enum.TryParse(policyRaw, out TutorialInteractionPolicy parsed))
            {
                policy = parsed;
            }

            IDisposable token = context.Interaction?.Acquire(policy, targets);
            if (token != null) context.Own(token);

            return TutorialNodeResult.Success();
        }
    }

    public sealed class BranchHandler : ITutorialNodeHandler
    {
        public string TypeId => "branch";
        const string Prefix = "when.";

        public TutorialNodeResult Execute(ITutorialNodeContext context)
        {
            foreach (string key in context.Arguments.Keys.Where(k => k.StartsWith(Prefix, StringComparison.Ordinal)).OrderBy(k => k, StringComparer.Ordinal))
            {
                string factKey = context.Arguments[key];
                if (context.Facts != null && context.Facts.Evaluate(factKey, context.Arguments))
                {
                    string edge = key.Substring(Prefix.Length);
                    return TutorialNodeResult.Success(edge);
                }
            }

            return TutorialNodeResult.Retry("branch.no_match");
        }
    }

    public sealed class CheckpointHandler : ITutorialNodeHandler
    {
        public string TypeId => "checkpoint";
        public TutorialNodeResult Execute(ITutorialNodeContext context) => TutorialNodeResult.Success();
    }

    public sealed class CompleteHandler : ITutorialNodeHandler
    {
        public string TypeId => "complete";
        public TutorialNodeResult Execute(ITutorialNodeContext context) => TutorialNodeResult.Success();
    }

    public static class TutorialBuiltInHandlers
    {
        public static void RegisterAll(TutorialHandlerRegistry registry)
        {
            registry.Register(new WaitFactHandler());
            registry.Register(new CommandHandler());
            registry.Register(new PresentHandler());
            registry.Register(new PresentUntilHandler());
            registry.Register(new ControlHandler());
            registry.Register(new BranchHandler());
            registry.Register(new CheckpointHandler());
            registry.Register(new CompleteHandler());
        }
    }
}
