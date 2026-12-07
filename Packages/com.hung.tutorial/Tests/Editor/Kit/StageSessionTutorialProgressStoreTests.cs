using Hung.Tutorial.Core;
using NUnit.Framework;
using Hung.Tutorial.Kit;

namespace Hung.Tutorial.Kit.Tests
{
    public sealed class StageSessionTutorialProgressStoreTests
    {
        static readonly StageSessionTutorialProgressStore.LessonCheckpoint[] Lessons =
        {
            new StageSessionTutorialProgressStore.LessonCheckpoint("Tut_3", "Tut_1", "Tut_2", "Tut_3"),
            new StageSessionTutorialProgressStore.LessonCheckpoint("Tut_17", "Tut_17"),
            new StageSessionTutorialProgressStore.LessonCheckpoint("Tut_4", "Tut_4"),
        };

        sealed class CountingStore : ITutorialProgressStore
        {
            public TutorialProgress Progress = new TutorialProgress();
            public int SaveCount;
            public TutorialProgress Load() => Progress.Clone();
            public void Save(TutorialProgress progress) { SaveCount++; Progress = progress.Clone(); }
        }

        [Test]
        public void ActiveStage_ThreeTutorialSavesStayInMemoryAndAreVisibleToLaterFlows()
        {
            var backing = new CountingStore();
            var store = new StageSessionTutorialProgressStore(backing, Lessons);
            store.BeginStage(0);

            // Tut_1 and Tut_2 never finish a lesson on their own; Tut_5 is not a stage-0 lesson.
            foreach (string flowId in new[] { "Tut_1", "Tut_2", "Tut_5" })
            {
                TutorialProgress progress = store.Load();
                progress.MarkCompleted(flowId, TutorialFlowKind.Mandatory);
                store.Save(progress);
            }

            Assert.AreEqual(0, backing.SaveCount);
            Assert.IsTrue(store.Load().IsCompleted("Tut_1"));
            Assert.IsTrue(store.Load().IsCompleted("Tut_5"));
        }

        [Test]
        public void Flush_OnlyMatchingActiveStageWritesOnce_AndDiscardWritesNever()
        {
            var backing = new CountingStore();
            var store = new StageSessionTutorialProgressStore(backing, Lessons);
            store.BeginStage(0);
            TutorialProgress session = store.Load();
            session.MarkCompleted("Tut_1", TutorialFlowKind.Mandatory);
            store.Save(session);

            Assert.IsFalse(store.FlushStage(1));
            Assert.AreEqual(0, backing.SaveCount);
            Assert.IsTrue(store.FlushStage(0));
            Assert.AreEqual(1, backing.SaveCount);
            Assert.IsTrue(backing.Load().IsCompleted("Tut_1"));

            store.BeginStage(0);
            store.Save(store.Load());
            store.DiscardStage(0);
            Assert.AreEqual(1, backing.SaveCount);
        }

        static void CompleteInSession(StageSessionTutorialProgressStore store, string flowId,
            TutorialFlowKind kind = TutorialFlowKind.Mandatory)
        {
            TutorialProgress progress = store.Load();
            progress.MarkCompleted(flowId, kind);
            store.Save(progress);
        }

        // BUG-261019-043c option B: a finished lesson is durable even when the stage is lost.
        [Test]
        public void LessonCheckpoint_OpeningCommitsOnlyWhenTut3Completes()
        {
            var backing = new CountingStore();
            var store = new StageSessionTutorialProgressStore(backing, Lessons);
            store.BeginStage(0);

            CompleteInSession(store, "Tut_1");
            CompleteInSession(store, "Tut_2");
            Assert.AreEqual(0, backing.SaveCount, "a half-finished opening must stay session-only");

            CompleteInSession(store, "Tut_3");

            Assert.AreEqual(1, backing.SaveCount);
            TutorialProgress durable = backing.Load();
            Assert.IsTrue(durable.IsCompleted("Tut_1"));
            Assert.IsTrue(durable.IsCompleted("Tut_2"));
            Assert.IsTrue(durable.IsCompleted("Tut_3"));
            Assert.IsTrue(store.IsActive, "the stage session keeps buffering after a checkpoint");
        }

        [Test]
        public void LessonCheckpoint_CommitsLessonFlowsOnly_AndSurvivesDiscard()
        {
            var backing = new CountingStore();
            var store = new StageSessionTutorialProgressStore(backing, Lessons);
            store.BeginStage(0);

            CompleteInSession(store, "Tut_opt_1", TutorialFlowKind.Contextual);
            TutorialProgress withMetadata = store.Load();
            withMetadata.Metadata.Add(new TutorialProgressMetadata { Key = "k", Value = "v" });
            store.Save(withMetadata);
            CompleteInSession(store, "Tut_17");
            store.DiscardStage(0);

            TutorialProgress durable = backing.Load();
            Assert.IsTrue(durable.IsCompleted("Tut_17"));
            Assert.IsFalse(durable.IsCompleted("Tut_opt_1"), "non-lesson progress still waits for the win");
            Assert.AreEqual(0, durable.Metadata.Count);
            Assert.IsTrue(store.Load().IsCompleted("Tut_17"), "after discard reads come from the durable store");
        }

        [Test]
        public void LessonCheckpoint_WritesOncePerLesson()
        {
            var backing = new CountingStore();
            var store = new StageSessionTutorialProgressStore(backing, Lessons);
            store.BeginStage(0);

            CompleteInSession(store, "Tut_4");
            store.Save(store.Load());
            store.Save(store.Load());
            Assert.AreEqual(1, backing.SaveCount);

            CompleteInSession(store, "Tut_17");
            Assert.AreEqual(2, backing.SaveCount);
            Assert.IsTrue(backing.Load().IsCompleted("Tut_4"));
            Assert.IsTrue(backing.Load().IsCompleted("Tut_17"));
        }

        [Test]
        public void NoActiveStage_SavePassesThroughToBackingStore()
        {
            var backing = new CountingStore();
            var store = new StageSessionTutorialProgressStore(backing, Lessons);
            TutorialProgress progress = store.Load();
            progress.MarkCompleted("Tut_5", TutorialFlowKind.Mandatory);

            store.Save(progress);

            Assert.AreEqual(1, backing.SaveCount);
            Assert.IsTrue(backing.Load().IsCompleted("Tut_5"));
        }
    }
}

