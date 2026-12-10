using Hung.UI;
using NUnit.Framework;

namespace Hung.Tutorial.Kit.Tests
{
    /// <summary>Success path (a real UIManager resolving the package prefabs) is proven by the consumer
    /// game tests: this assembly may not reference Hung.DesignPattern, which UIManager needs.</summary>
    public sealed class ResourcesTutorialCanvasSourceTests
    {
        [Test]
        public void ResourcesSource_NoService_FailsWithDiagnostic()
        {
            if (UILocator.Service != null) Assert.Inconclusive("a UI service is registered in this editor session");

            var result = ResourcesTutorialCanvasSource.Instance.AcquireAsync<TutorialActionsCanvas>("ignored").Result;

            Assert.IsFalse(result.Succeeded);
            Assert.AreEqual(UIAcquireFailure.LoadFailed, result.Failure);
            StringAssert.Contains("UILocator.Service is not registered", result.Diagnostic);
        }

        [Test]
        public void Bridge_NullCanvasSource_UsesResourcesDefault()
        {
            var bridge = new TutorialUiBridge(null);
            Assert.AreSame(ResourcesTutorialCanvasSource.Instance, bridge.CanvasSource);
        }
    }
}
