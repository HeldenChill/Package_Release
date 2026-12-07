using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Hung.Tutorial.Defaults.Unity;

namespace Tutorial.Tests
{
    public sealed class CoroutineTutorialWaiterTests
    {
        GameObject _host;
        CoroutineTutorialWaiter _waiter;
        float _originalTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _originalTimeScale = Time.timeScale;
            _host = new GameObject("WaiterHost");
            _waiter = _host.AddComponent<CoroutineTutorialWaiter>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = _originalTimeScale;
            if (_host != null) Object.Destroy(_host);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ScaledWait_CompletesAfterDuration()
        {
            bool completed = false;
            _waiter.Wait(0.05f, unscaled: false, completed: () => completed = true);

            yield return new WaitForSeconds(0.15f);

            Assert.That(completed, Is.True);
        }

        [UnityTest]
        public IEnumerator UnscaledWait_CompletesWhileTimeScaleZero()
        {
            Time.timeScale = 0f;
            bool completed = false;
            _waiter.Wait(0.05f, unscaled: true, completed: () => completed = true);

            yield return new WaitForSecondsRealtime(0.15f);

            Assert.That(completed, Is.True);
        }

        [UnityTest]
        public IEnumerator Cancel_BeforeCompletion_PreventsCallback()
        {
            bool completed = false;
            var token = _waiter.Wait(0.1f, unscaled: false, completed: () => completed = true);

            token.Dispose();
            yield return new WaitForSeconds(0.2f);

            Assert.That(completed, Is.False);
        }

        [UnityTest]
        public IEnumerator HostDestruction_CancelsWithoutCallback()
        {
            bool completed = false;
            _waiter.Wait(0.1f, unscaled: false, completed: () => completed = true);

            Object.Destroy(_host);
            _host = null;
            yield return new WaitForSeconds(0.2f);

            Assert.That(completed, Is.False);
        }
    }
}
