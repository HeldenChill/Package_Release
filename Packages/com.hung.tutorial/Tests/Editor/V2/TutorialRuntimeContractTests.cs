using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialRuntimeContractTests
    {
        [Test]
        public void FlowRequest_DefaultPriorityMatchesKind()
        {
            Assert.That(TutorialFlowRequest.PriorityFor(TutorialFlowKind.Mandatory), Is.EqualTo(400));
            Assert.That(TutorialFlowRequest.PriorityFor(TutorialFlowKind.Recovery), Is.EqualTo(300));
            Assert.That(TutorialFlowRequest.PriorityFor(TutorialFlowKind.Contextual), Is.EqualTo(200));
            Assert.That(TutorialFlowRequest.PriorityFor(TutorialFlowKind.Replay), Is.EqualTo(100));
        }

        [Test]
        public void NodeResult_UsesExplicitDisposition()
        {
            TutorialNodeResult result = TutorialNodeResult.Defer("target.missing");
            Assert.That(result.Disposition, Is.EqualTo(TutorialNodeDisposition.Defer));
            Assert.That(result.Reason, Is.EqualTo("target.missing"));
        }
    }
}
