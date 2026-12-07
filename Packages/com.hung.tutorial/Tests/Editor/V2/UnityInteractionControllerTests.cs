using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Hung.Tutorial.Core;
using Hung.Tutorial.Defaults.Unity;

namespace Tutorial.Tests
{
    public sealed class UnityInteractionControllerTests
    {
        float _originalTimeScale;

        [SetUp]
        public void SetUp()
        {
            _originalTimeScale = Time.timeScale;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _originalTimeScale;
        }

        [Test]
        public void PauseWorld_FirstTokenStoresTimeScaleAndLastDisposeRestoresIt()
        {
            Time.timeScale = 1f;
            UnityInteractionController controller = new UnityInteractionController();

            IDisposable token = controller.Acquire(TutorialInteractionPolicy.PauseWorld, Array.Empty<object>());
            Assert.That(Time.timeScale, Is.EqualTo(0f));

            token.Dispose();
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void NestedPauseTokens_DoNotRestoreEarly()
        {
            Time.timeScale = 1f;
            UnityInteractionController controller = new UnityInteractionController();

            IDisposable outer = controller.Acquire(TutorialInteractionPolicy.PauseWorld, Array.Empty<object>());
            IDisposable inner = controller.Acquire(TutorialInteractionPolicy.PauseWorld, Array.Empty<object>());

            inner.Dispose();
            Assert.That(Time.timeScale, Is.EqualTo(0f), "still paused while outer token alive");

            outer.Dispose();
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void BlockAllInput_ReferenceCountsShield()
        {
            UnityInteractionController controller = new UnityInteractionController();

            IDisposable a = controller.Acquire(TutorialInteractionPolicy.BlockAllInput, Array.Empty<object>());
            IDisposable b = controller.Acquire(TutorialInteractionPolicy.BlockAllInput, Array.Empty<object>());

            Assert.That(controller.BlockAllInputActive, Is.True);

            a.Dispose();
            Assert.That(controller.BlockAllInputActive, Is.True, "still blocked while second token alive");

            b.Dispose();
            Assert.That(controller.BlockAllInputActive, Is.False);
        }

        [Test]
        public void RestrictTargets_ReplacesAllowedSetOnlyWithinTokenLifetime()
        {
            UnityInteractionController controller = new UnityInteractionController();
            object targetA = new object();
            object targetB = new object();

            IDisposable tokenA = controller.Acquire(TutorialInteractionPolicy.RestrictTargets, new List<object> { targetA });
            CollectionAssert.AreEquivalent(new[] { targetA }, controller.AllowedTargets);

            IDisposable tokenB = controller.Acquire(TutorialInteractionPolicy.RestrictTargets, new List<object> { targetB });
            CollectionAssert.AreEquivalent(new[] { targetB }, controller.AllowedTargets);

            tokenB.Dispose();
            tokenA.Dispose();
            Assert.That(controller.AllowedTargets, Is.Empty);
        }

        [Test]
        public void Dispose_IsIdempotent()
        {
            UnityInteractionController controller = new UnityInteractionController();
            IDisposable token = controller.Acquire(TutorialInteractionPolicy.PauseWorld, Array.Empty<object>());

            Assert.DoesNotThrow(() =>
            {
                token.Dispose();
                token.Dispose();
            });
        }
    }
}
