using System;
using System.Collections.Generic;
using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialNodeScopeTests
    {
        sealed class RecordingToken : IDisposable
        {
            public readonly List<string> Order;
            readonly string _name;
            public RecordingToken(List<string> order, string name) { Order = order; _name = name; }
            public void Dispose() => Order.Add(_name);
        }

        static TutorialNodeScope MakeScope() => new TutorialNodeScope(
            "Tut_1", "n1", new Dictionary<string, string>(),
            facts: null, commands: null, targets: null, presenter: null, interaction: null, analytics: null);

        [Test]
        public void Dispose_ReleasesOwnedTokensInReverseOrder()
        {
            List<string> order = new List<string>();
            TutorialNodeScope scope = MakeScope();
            scope.Own(new RecordingToken(order, "a"));
            scope.Own(new RecordingToken(order, "b"));

            scope.Dispose();

            Assert.That(order, Is.EqualTo(new[] { "b", "a" }));
        }

        [Test]
        public void Dispose_IsIdempotent()
        {
            List<string> order = new List<string>();
            TutorialNodeScope scope = MakeScope();
            scope.Own(new RecordingToken(order, "a"));

            scope.Dispose();
            scope.Dispose();

            Assert.That(order, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void Own_AfterDispose_DisposesTokenImmediately()
        {
            List<string> order = new List<string>();
            TutorialNodeScope scope = MakeScope();
            scope.Dispose();

            scope.Own(new RecordingToken(order, "late"));

            Assert.That(order, Is.EqualTo(new[] { "late" }));
        }

        [Test]
        public void State_SurvivesRetryAndClearsOnDispose()
        {
            TutorialNodeScope scope = MakeScope();
            scope.SetState("token", 7);

            Assert.That(scope.TryGetState<int>("token", out int value), Is.True);
            Assert.That(value, Is.EqualTo(7));

            scope.Dispose();

            Assert.That(scope.TryGetState<int>("token", out _), Is.False);
        }

        [Test]
        public void SetState_RejectsNullOrEmptyKey()
        {
            TutorialNodeScope scope = MakeScope();
            Assert.Throws<ArgumentException>(() => scope.SetState(null, 1));
            Assert.Throws<ArgumentException>(() => scope.SetState(string.Empty, 1));
        }
    }
}
