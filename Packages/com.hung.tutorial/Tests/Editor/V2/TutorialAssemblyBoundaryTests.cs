using System.Linq;
using NUnit.Framework;

namespace Tutorial.Tests
{
    public sealed class TutorialAssemblyBoundaryTests
    {
        [Test]
        public void PortableAssemblies_DoNotReferenceProjectAssemblies()
        {
            string[] names = typeof(Hung.Tutorial.Core.TutorialCoreAssemblyMarker).Assembly
                .GetReferencedAssemblies().Select(x => x.Name).ToArray();
            Assert.That(names, Does.Not.Contain("PetVsMonster"));
            Assert.That(names, Does.Not.Contain("Hung.Base"));
            Assert.That(names, Does.Not.Contain("Hung.Data"));
            Assert.That(names, Does.Not.Contain("Hung.UI"));
            Assert.That(names, Does.Not.Contain("Hung.Tutorial"));
        }
    }
}
