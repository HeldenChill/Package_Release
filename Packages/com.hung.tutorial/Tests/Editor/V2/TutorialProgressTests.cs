using NUnit.Framework;
using Hung.Tutorial.Core;

namespace Tutorial.Tests
{
    public sealed class TutorialProgressTests
    {
        [Test]
        public void Clone_DeepCopiesCompletedListsAndMetadata()
        {
            TutorialProgress source = new TutorialProgress();
            source.CompletedMandatoryFlowIds.Add("Tut_1");
            source.Metadata.Add(new TutorialProgressMetadata { Key = "k", Value = "v" });

            TutorialProgress clone = source.Clone();
            clone.CompletedMandatoryFlowIds.Add("Tut_2");
            clone.Metadata[0].Value = "changed";

            Assert.That(source.CompletedMandatoryFlowIds, Has.Count.EqualTo(1));
            Assert.That(source.Metadata[0].Value, Is.EqualTo("v"));
        }

        [Test]
        public void MarkCompleted_IsIdempotent()
        {
            TutorialProgress progress = new TutorialProgress();
            progress.MarkCompleted("Tut_1", TutorialFlowKind.Mandatory);
            progress.MarkCompleted("Tut_1", TutorialFlowKind.Mandatory);

            Assert.That(progress.CompletedMandatoryFlowIds, Has.Count.EqualTo(1));
            Assert.That(progress.IsCompleted("Tut_1"), Is.True);
        }

        [Test]
        public void ReplayProgress_DoesNotChangePersistentEnvelope()
        {
            TutorialProgress persisted = new TutorialProgress();
            persisted.MarkCompleted("Tut_1", TutorialFlowKind.Mandatory);

            // A replay operates on a clone and never writes back to the persisted envelope.
            TutorialProgress replayView = persisted.Clone();
            replayView.ActiveFlowId = "Tut_1";
            replayView.CurrentNodeId = "n1";

            Assert.That(persisted.ActiveFlowId, Is.EqualTo(string.Empty));
            Assert.That(persisted.CurrentNodeId, Is.EqualTo(string.Empty));
        }
    }
}
