using System.IO;
using NUnit.Framework;
using UnityEngine;
using Hung.Tutorial.Core;
using Hung.Tutorial.Editor.Authoring;
using Hung.Tutorial.Editor.Import;

namespace Tutorial.Tests
{
    public class TutorialCsvImporterTests
    {
        private const string FixtureDir = "Packages/com.hung.tutorial/Tests/Editor/V2/Fixtures/Csv";

        private static string LoadFixture(string fileName)
        {
            string projectPath = Directory.GetCurrentDirectory();
            string path = Path.Combine(projectPath, FixtureDir, fileName);
            return File.ReadAllText(path, System.Text.Encoding.UTF8);
        }

        private static TutorialCampaignSourceSO NewSource() =>
            ScriptableObject.CreateInstance<TutorialCampaignSourceSO>();

        [Test]
        public void Import_ReadsAllNineteenFlowIds()
        {
            var source = NewSource();
            try
            {
                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_Full.csv"), source);

                Assert.AreEqual(19, result.ImportedCount);
                Assert.AreEqual(19, source.flows.Count);
                Assert.IsFalse(result.HasErrors);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Reimport_ReorderedRowsPreservesFlowAndNodeIdentity()
        {
            var source = NewSource();
            try
            {
                TutorialCsvImporter.Import(LoadFixture("Tutorial_Reordered.csv"), source);

                var tut1Before = source.flows.Find(f => f.flowId == "Tut_1");
                Assert.IsNotNull(tut1Before);
                tut1Before.nodes.Add(new TutorialNodeSource { nodeId = "Tut_1.custom", typeId = "present" });

                TutorialCsvImporter.Import(LoadFixture("Tutorial_ReimportedTraceOnly.csv"), source);

                Assert.AreEqual(2, source.flows.Count, "reimport must not duplicate flows on reorder");
                var tut1After = source.flows.Find(f => f.flowId == "Tut_1");
                Assert.IsNotNull(tut1After);
                Assert.AreSame(tut1Before, tut1After, "flow identity must be preserved across reimport");
                Assert.IsTrue(tut1After.nodes.Exists(n => n.nodeId == "Tut_1.custom"),
                    "enriched node must survive reimport");
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Reimport_UpdatesTraceFieldsWithoutDeletingEnrichedNodes()
        {
            var source = NewSource();
            try
            {
                TutorialCsvImporter.Import(LoadFixture("Tutorial_Reordered.csv"), source);
                var tut1 = source.flows.Find(f => f.flowId == "Tut_1");
                tut1.nodes.Add(new TutorialNodeSource { nodeId = "Tut_1.custom", typeId = "present" });
                int nodeCountBefore = tut1.nodes.Count;

                TutorialCsvImporter.Import(LoadFixture("Tutorial_ReimportedTraceOnly.csv"), source);

                var tut1After = source.flows.Find(f => f.flowId == "Tut_1");
                Assert.AreEqual("Summon Dog Updated", tut1After.trace.gdName);
                Assert.AreEqual("Where1 Updated", tut1After.trace.location);
                Assert.AreEqual(nodeCountBefore, tut1After.nodes.Count,
                    "reimport must not delete or add nodes, only refresh trace");
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Import_DuplicateIdReturnsBlockingDiagnostic()
        {
            var source = NewSource();
            try
            {
                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_DuplicateId.csv"), source);

                Assert.IsTrue(result.HasErrors);
                Assert.IsTrue(result.Diagnostics.Exists(d =>
                    d.Severity == TutorialImportSeverity.Error && d.FlowId == "Tut_1"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void Reimport_RemovedIdMarksOrphanWithoutDeletingFlow()
        {
            var source = NewSource();
            try
            {
                TutorialCsvImporter.Import(LoadFixture("Tutorial_Reordered.csv"), source);
                Assert.AreEqual(2, source.flows.Count);

                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_RemovedId.csv"), source);

                Assert.AreEqual(2, source.flows.Count, "removed GD id must not delete the flow");
                Assert.IsTrue(result.Diagnostics.Exists(d =>
                    d.Severity == TutorialImportSeverity.Warning && d.FlowId == "Tut_1"));
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void ParseCsv_HandlesMultilineQuotedUtf8Fields()
        {
            var source = NewSource();
            try
            {
                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_MultilineUtf8.csv"), source);

                Assert.AreEqual(1, result.ImportedCount);
                var flow = source.flows[0];
                StringAssert.Contains("Line one", flow.trace.description);
                StringAssert.Contains("Line two with, comma", flow.trace.description);
                StringAssert.Contains("Line three \"quoted\"", flow.trace.description);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [Test]
        public void ApplyApprovedNormalizations_SetsExpectedMarkersForFourFlows()
        {
            var source = NewSource();
            try
            {
                TutorialCsvImporter.Import(LoadFixture("Tutorial_Full.csv"), source);
                TutorialCsvImporter.ApplyApprovedNormalizations(source);

                var tut6 = source.flows.Find(f => f.flowId == "Tut_6");
                Assert.AreEqual("home.stage_2_card_ready", tut6.trace.normalizedStartFact);
                Assert.AreEqual("ui.player_interacted", tut6.trace.normalizedCompleteFact);

                var tut12 = source.flows.Find(f => f.flowId == "Tut_12");
                Assert.AreEqual("hero.item_equipped", tut12.trace.normalizedStartFact);
                Assert.AreEqual("run.stage_4_started", tut12.trace.normalizedCompleteFact);

                var tutOpt1 = source.flows.Find(f => f.flowId == "Tut_opt_1");
                Assert.AreEqual("ui.skill_tree_opened", tutOpt1.trace.normalizedStartFact);
                Assert.AreEqual("skill_tree.node_purchased", tutOpt1.trace.normalizedCompleteFact);

                var tutOpt2 = source.flows.Find(f => f.flowId == "Tut_opt_2");
                Assert.AreEqual("pet.ascend_ready", tutOpt2.trace.normalizedStartFact);
                Assert.AreEqual("pet.ascend_button_clicked", tutOpt2.trace.normalizedCompleteFact);

                // "armed", not "selected": the raise site is HeroSpellButton.OnClick's relocate
                // branch, which calls ArmRelocate. Graph, importer and raise site share one string.
                var tutOpt3 = source.flows.Find(f => f.flowId == "Tut_opt_3");
                Assert.AreEqual("spell.relocate_first_armed", tutOpt3.trace.normalizedStartFact);
                Assert.AreEqual("tutorial.relocate_info_closed", tutOpt3.trace.normalizedCompleteFact);

                var tut15 = source.flows.Find(f => f.flowId == "Tut_15");
                Assert.AreEqual("PetGacha", tut15.trace.normalizedDisplaySubtype);
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// GD lists Tut_opt_1..3 under "Tutorial tình huống, chỉ phát trong trường hợp cụ thể".
        /// Contextual keeps them at scheduler priority 200 (vs Mandatory 400) so a situational
        /// flow can never preempt a mandatory one, and completion lands in
        /// CompletedContextualFlowIds rather than the mandatory list.
        /// </summary>
        [Test]
        public void Import_AssignsContextualKindToOptFlowsAndMandatoryToNumberedFlows()
        {
            var source = NewSource();
            try
            {
                TutorialCsvImporter.Import(LoadFixture("Tutorial_Full.csv"), source);

                foreach (string id in new[] { "Tut_opt_1", "Tut_opt_2", "Tut_opt_3" })
                {
                    var flow = source.flows.Find(f => f.flowId == id);
                    Assert.IsNotNull(flow, $"{id} must import from the GD fixture.");
                    Assert.AreEqual(TutorialFlowKind.Contextual, flow.kind,
                        $"{id} is a situational GD flow and must import as Contextual.");
                }

                foreach (string id in new[] { "Tut_1", "Tut_9", "Tut_16" })
                {
                    var flow = source.flows.Find(f => f.flowId == id);
                    Assert.IsNotNull(flow, $"{id} must import from the GD fixture.");
                    Assert.AreEqual(TutorialFlowKind.Mandatory, flow.kind,
                        $"{id} is a numbered GD flow and must stay Mandatory.");
                }
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// The three Tut_opt_* flows were first imported as Mandatory before the kind rule existed,
        /// so they already exist in the campaign asset and take the importer's isNew == false path.
        /// Creation-time assignment alone would leave them permanently mis-kinded.
        /// </summary>
        [Test]
        public void Import_RekindsAlreadyImportedOptFlowFromMandatoryToContextual()
        {
            var source = NewSource();
            try
            {
                TutorialCsvImporter.Import(LoadFixture("Tutorial_Full.csv"), source);

                var flow = source.flows.Find(f => f.flowId == "Tut_opt_2");
                flow.kind = TutorialFlowKind.Mandatory; // simulate the already-shipped asset state

                TutorialCsvImporter.Import(LoadFixture("Tutorial_Full.csv"), source);

                Assert.AreEqual(TutorialFlowKind.Contextual,
                    source.flows.Find(f => f.flowId == "Tut_opt_2").kind,
                    "Re-import must correct the kind of a flow that already exists.");
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// The 2026-09-18 GD sheet inserted a "Step" display-order column to the LEFT of the ids
        /// and renamed the header cell from "ID step" to "ID". Both the header row and the id
        /// column are discovered per import, so every trace column still lands correctly.
        /// </summary>
        [Test]
        public void Import_ReadsIdsAndTraceWhenAStepColumnPrecedesTheIdColumn()
        {
            var source = NewSource();
            try
            {
                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_StepColumnLayout.csv"), source);

                Assert.IsFalse(result.HasErrors, "Shifted columns must not fail the import.");
                Assert.AreEqual(5, result.ImportedCount,
                    "Tut_1/3/17/19/opt_4 must import; only the out-of-range id is skipped.");

                var tut17 = source.flows.Find(f => f.flowId == "Tut_17");
                Assert.IsNotNull(tut17, "The id column must be located by header, not by index 0.");
                Assert.AreEqual("Speed x2", tut17.trace.gdName,
                    "Trace columns must be read relative to the id column, not from fixed indices.");
                Assert.AreEqual("Where17", tut17.trace.location);
                Assert.AreEqual("Desc17", tut17.trace.description);
                Assert.AreEqual("Figma17", tut17.trace.figmaLink);
                Assert.AreEqual("Start17|End17", tut17.trace.sourceRow);
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// Ids above the old ceiling (Tut_17/18/19, Tut_opt_4) used to fail FlowIdPattern and were
        /// dropped by a bare `continue` with no diagnostic — an import of the new sheet reported
        /// success while silently losing every new flow.
        /// </summary>
        [Test]
        public void Import_AcceptsFlowIdsAboveTheOldSixteenCeiling()
        {
            var source = NewSource();
            try
            {
                TutorialCsvImporter.Import(LoadFixture("Tutorial_StepColumnLayout.csv"), source);

                foreach (var id in new[] { "Tut_17", "Tut_19" })
                    Assert.IsNotNull(source.flows.Find(f => f.flowId == id), $"{id} must import.");

                var opt4 = source.flows.Find(f => f.flowId == "Tut_opt_4");
                Assert.IsNotNull(opt4, "Tut_opt_4 must import.");
                Assert.AreEqual(TutorialFlowKind.Contextual, opt4.kind,
                    "Kind still derives from the Tut_opt_ prefix.");
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// A cell shaped like a flow id but outside the accepted pattern must be reported, not
        /// dropped in silence. Info severity keeps the import non-blocking.
        /// </summary>
        [Test]
        public void Import_OutOfRangeFlowIdRaisesDiagnosticInsteadOfVanishing()
        {
            var source = NewSource();
            try
            {
                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_StepColumnLayout.csv"), source);

                Assert.IsNull(source.flows.Find(f => f.flowId == "Tut_99999"),
                    "An out-of-range id must not be imported as a flow.");
                Assert.IsTrue(result.Diagnostics.Exists(d =>
                        d.Severity == TutorialImportSeverity.Info && d.FlowId == "Tut_99999"),
                    "Skipping an out-of-range flow id must emit a diagnostic.");
                Assert.IsFalse(result.HasErrors, "The diagnostic must not block the import.");
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// Prose rows (GD notes, the situational-block marker) share the sheet with flow rows and
        /// must stay silent — otherwise the diagnostic list drowns in noise on every import.
        /// </summary>
        [Test]
        public void Import_ProseRowsDoNotRaiseSkipDiagnostics()
        {
            var source = NewSource();
            try
            {
                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_StepColumnLayout.csv"), source);

                Assert.AreEqual(1,
                    result.Diagnostics.FindAll(d => d.Severity == TutorialImportSeverity.Info).Count,
                    "Only the out-of-range id row may produce an Info diagnostic.");
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// GD reused Tut_13 — shipped as the Seal upgrade — for the Capy upgrade. Flow ids are
        /// persisted verbatim into the save and nothing translates them at load, so importing the
        /// sheet literally would mark every player who completed Seal as having completed Capy.
        /// Owner ruling 2026-09-18: Capy imports under the unused id Tut_20.
        /// </summary>
        [Test]
        public void Import_RemapsReusedSheetIdToItsReplacementId()
        {
            var source = NewSource();
            try
            {
                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_Full.csv"), source);

                var capy = source.flows.Find(f => f.flowId == "Tut_20");
                Assert.IsNotNull(capy, "The reused sheet id must import under its replacement id.");
                Assert.AreEqual("Upgrade Pet", capy.trace.gdName,
                    "The remapped flow must carry the sheet row's trace.");

                Assert.IsNull(source.flows.Find(f => f.flowId == "Tut_13"),
                    "The shipped id must not be created from the reused sheet row.");

                Assert.IsTrue(result.Diagnostics.Exists(d =>
                        d.Severity == TutorialImportSeverity.Info && d.FlowId == "Tut_13"),
                    "The remap must be reported, not applied silently.");
                Assert.IsFalse(result.HasErrors, "The remap must not block the import.");
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>
        /// The retired flow keeps its shipped id and its authored nodes across re-import: the
        /// sheet row that reused its id lands on the replacement id instead, so a re-import must
        /// neither overwrite the retired flow's trace nor drop it. It stays orphaned because it is
        /// genuinely absent from the sheet.
        /// </summary>
        [Test]
        public void Reimport_RetiredFlowKeepsItsTraceAndIsReportedOrphaned()
        {
            var source = NewSource();
            try
            {
                // The already-shipped campaign state: Tut_13 is the authored Seal lesson.
                var retired = new TutorialFlowSource { flowId = "Tut_13" };
                retired.trace.gdName = "Upgrade Seal";
                retired.nodes.Add(new TutorialNodeSource { nodeId = "Tut_13.upgrade", typeId = "wait.fact" });
                source.flows.Add(retired);

                var result = TutorialCsvImporter.Import(LoadFixture("Tutorial_Full.csv"), source);

                var after = source.flows.Find(f => f.flowId == "Tut_13");
                Assert.IsNotNull(after, "The retired flow must survive re-import.");
                Assert.AreEqual("Upgrade Seal", after.trace.gdName,
                    "The reused sheet row must not overwrite the retired flow's trace.");
                Assert.IsTrue(after.nodes.Exists(n => n.nodeId == "Tut_13.upgrade"),
                    "The retired flow's authored nodes must be preserved.");

                Assert.IsTrue(result.Diagnostics.Exists(d =>
                        d.Severity == TutorialImportSeverity.Warning && d.FlowId == "Tut_13"),
                    "The retired flow is absent from the sheet and must report as orphaned.");
            }
            finally { Object.DestroyImmediate(source); }
        }
    }
}
