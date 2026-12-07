using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Hung.Tutorial.Core;
using Hung.Tutorial.Editor.Authoring;

namespace Hung.Tutorial.Editor.Import
{
    public enum TutorialImportSeverity { Info, Warning, Error }

    [Serializable]
    public sealed class TutorialImportDiagnostic
    {
        public TutorialImportSeverity Severity;
        public string FlowId;
        public string Message;

        public TutorialImportDiagnostic(TutorialImportSeverity severity, string flowId, string message)
        {
            Severity = severity;
            FlowId = flowId;
            Message = message;
        }
    }

    public sealed class TutorialImportResult
    {
        public List<TutorialImportDiagnostic> Diagnostics { get; } = new List<TutorialImportDiagnostic>();
        public int ImportedCount { get; set; }
        public bool HasErrors
        {
            get
            {
                foreach (var d in Diagnostics)
                    if (d.Severity == TutorialImportSeverity.Error) return true;
                return false;
            }
        }
    }

    /// <summary>
    /// RFC4180-safe importer for Tutorial.csv. Merges GD flow rows into a
    /// TutorialCampaignSourceSO by stable flow ID: existing enriched flows (nodes,
    /// editor layout) are preserved, only GD trace fields are refreshed. New flows
    /// get a minimal start/complete node pair; the importer never invents gameplay
    /// commands. Removed GD IDs are marked orphaned, never deleted.
    /// </summary>
    public static class TutorialCsvImporter
    {
        private static readonly Regex FlowIdPattern = new(
            "^Tut_(?:[1-9]|[1-9][0-9]|opt_[1-9])$", RegexOptions.Compiled);

        /// <summary>
        /// Anything shaped like a flow id, used only to tell "GD wrote an out-of-range id" apart
        /// from "this row is prose". Without it an id outside FlowIdPattern vanishes silently.
        /// </summary>
        private static readonly Regex FlowIdShapePattern = new(
            "^Tut_", RegexOptions.Compiled);

        /// <summary>
        /// The header cell that marks the id column. The 2026-09-18 GD sheet renamed it from
        /// "ID step" to "ID" and inserted a "Step" display-order column to its left, so neither
        /// the marker text nor the column index can be assumed — both are discovered per import.
        /// </summary>
        private static readonly string[] HeaderMarkers = { "ID step", "ID" };

        /// <summary>
        /// Sheet id -> campaign id, for rows where GD reused a SHIPPED id for a different lesson.
        ///
        /// Flow ids are persisted verbatim into the canonical save (TutorialProgress.IsCompleted
        /// is a raw string lookup) and nothing translates an old id to a new one at load — the
        /// TutorialIdMigration / ITutorialProgressMigrator pair is declared but has zero readers.
        /// So a reused id silently marks existing players as having completed a lesson they never
        /// saw. Remapping at import keeps the shipped id bound to the lesson players actually
        /// completed, and gives the new lesson an unused id.
        ///
        /// Without this, every re-import would also overwrite the retired flow's trace with the
        /// new lesson's text and warn the replacement id as orphaned.
        ///
        /// 2026-09-18: GD reused Tut_13 (shipped as the Seal upgrade) for the Capy upgrade.
        /// Owner ruling: Capy takes the fresh id Tut_20; Tut_13 stays the retired Seal lesson.
        /// </summary>
        private static readonly Dictionary<string, string> SheetIdRemap =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Tut_13", "Tut_20" },
            };

        /// <summary>
        /// The GD sheet lists the situational flows ("Tutorial tình huống, chỉ phát trong trường
        /// hợp cụ thể") in a second block below Tut_16, under the same header. That marker row is
        /// not a flow row, so it never survives FlowIdPattern — the id prefix is what carries the
        /// distinction into the import. Contextual sits at scheduler priority 200 vs Mandatory's
        /// 400, so a situational flow can never preempt a mandatory one, and it completes into
        /// TutorialProgress.CompletedContextualFlowIds rather than the mandatory list.
        /// </summary>
        private static TutorialFlowKind KindFor(string flowId) =>
            flowId.StartsWith("Tut_opt_", StringComparison.Ordinal)
                ? TutorialFlowKind.Contextual
                : TutorialFlowKind.Mandatory;

        public static TutorialImportResult Import(string csvText, TutorialCampaignSourceSO destination)
        {
            if (csvText == null) throw new ArgumentNullException(nameof(csvText));
            if (destination == null) throw new ArgumentNullException(nameof(destination));

            var result = new TutorialImportResult();
            var rows = ParseCsv(csvText);

            if (!FindHeader(rows, out int headerIdx, out int idColumn))
            {
                result.Diagnostics.Add(new TutorialImportDiagnostic(
                    TutorialImportSeverity.Error, null,
                    $"Header row not found (looked for a cell equal to '{string.Join("' or '", HeaderMarkers)}')"));
                return result;
            }

            var existingById = new Dictionary<string, TutorialFlowSource>(StringComparer.Ordinal);
            foreach (var flow in destination.flows)
                if (!string.IsNullOrEmpty(flow.flowId))
                    existingById[flow.flowId] = flow;

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var idsInCsv = new HashSet<string>(StringComparer.Ordinal);

            for (int i = headerIdx + 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count == 0) continue;
                string id = Col(row, idColumn);
                if (id.Length == 0) continue;
                if (!FlowIdPattern.IsMatch(id))
                {
                    // A cell that is shaped like a flow id but outside the accepted range is a GD
                    // authoring signal, not prose. Skipping it silently is how Tut_17/18/19 would
                    // disappear from an import with a clean, green result.
                    if (FlowIdShapePattern.IsMatch(id))
                    {
                        result.Diagnostics.Add(new TutorialImportDiagnostic(
                            TutorialImportSeverity.Info, id,
                            $"Row {i + 1}: flow id '{id}' does not match the accepted id pattern and was skipped"));
                    }
                    continue;
                }

                // Applied after the pattern check so the remapped id is what every downstream
                // step sees: duplicate detection, the flow lookup, and the orphan warning. The
                // retired id is deliberately NOT added to idsInCsv — it is absent from the sheet
                // and must keep reporting as orphaned.
                if (SheetIdRemap.TryGetValue(id, out string remappedId))
                {
                    result.Diagnostics.Add(new TutorialImportDiagnostic(
                        TutorialImportSeverity.Info, id,
                        $"Row {i + 1}: sheet id '{id}' is a shipped id reused for a new lesson; " +
                        $"imported as '{remappedId}' so the shipped save key keeps its original lesson"));
                    id = remappedId;
                }

                idsInCsv.Add(id);

                if (!seenIds.Add(id))
                {
                    result.Diagnostics.Add(new TutorialImportDiagnostic(
                        TutorialImportSeverity.Error, id, $"Duplicate GD flow id '{id}'"));
                    continue;
                }

                string name = Col(row, idColumn + 1);
                string where = Col(row, idColumn + 2);
                string desc = Col(row, idColumn + 3);
                string start = Col(row, idColumn + 4);
                string end = Col(row, idColumn + 5);
                string figma = Col(row, idColumn + 6);

                bool isNew = !existingById.TryGetValue(id, out var flow);
                if (isNew)
                {
                    flow = new TutorialFlowSource
                    {
                        flowId = id,
                        kind = KindFor(id),
                        startNodeId = $"{id}.start",
                        completeNodeId = $"{id}.complete",
                    };
                    flow.nodes.Add(new TutorialNodeSource
                    {
                        nodeId = flow.startNodeId,
                        typeId = "wait.fact",
                    });
                    flow.nodes.Add(new TutorialNodeSource
                    {
                        nodeId = flow.completeNodeId,
                        typeId = "complete",
                    });
                    destination.flows.Add(flow);
                }

                // Also correct an ALREADY-IMPORTED flow: the three Tut_opt_* rows were first
                // imported as Mandatory before this rule existed, and isNew is false for them, so
                // creation-time assignment alone would leave them permanently mis-kinded.
                flow.kind = KindFor(id);

                flow.trace.gdName = name;
                flow.trace.location = where;
                flow.trace.description = desc;
                flow.trace.figmaLink = figma;
                flow.trace.sourceRow = $"{start}|{end}";

                result.ImportedCount++;
            }

            foreach (var kv in existingById)
            {
                if (!idsInCsv.Contains(kv.Key))
                {
                    result.Diagnostics.Add(new TutorialImportDiagnostic(
                        TutorialImportSeverity.Warning, kv.Key,
                        $"GD flow id '{kv.Key}' no longer present in CSV; flow kept as orphaned"));
                }
            }

            return result;
        }

        private static string Col(List<string> row, int index) =>
            index < row.Count ? (row[index] ?? string.Empty).Trim() : string.Empty;

        /// <summary>
        /// Approved GD normalizations for flows whose sheet-authored start/complete markers
        /// are missing or ambiguous. Applied after Import; does not touch trace.sourceRow.
        /// </summary>
        public static void ApplyApprovedNormalizations(TutorialCampaignSourceSO destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));

            foreach (var flow in destination.flows)
            {
                switch (flow.flowId)
                {
                    case "Tut_6":
                        flow.trace.normalizedStartFact = "home.stage_2_card_ready";
                        // Optional guidance ("ko force" in the GD row): the hand points at Play,
                        // but ANY interaction ends the step — not specifically entering stage 2.
                        flow.trace.normalizedCompleteFact = "ui.player_interacted";
                        break;
                    case "Tut_12":
                        flow.trace.normalizedStartFact = "hero.item_equipped";
                        flow.trace.normalizedCompleteFact = "run.stage_4_started";
                        break;
                    case "Tut_opt_1":
                        flow.trace.normalizedStartFact = "ui.skill_tree_opened";
                        // Owner ruling: opt_1 FORCE-unlocks the first node, so it completes on the
                        // purchase landing — not on the GD row's "khi user tắt popup" dismiss,
                        // which has no production chokepoint and would stall manual play.
                        flow.trace.normalizedCompleteFact = "skill_tree.node_purchased";
                        break;
                    case "Tut_opt_2":
                        flow.trace.normalizedStartFact = "pet.ascend_ready";
                        flow.trace.normalizedCompleteFact = "pet.ascend_button_clicked";
                        break;
                    case "Tut_opt_3":
                        // "armed", not "selected": HeroSpellButton.OnClick's relocate branch calls
                        // ArmRelocate — arming IS the first tap. The graph and the raise site use
                        // this same string; a mismatch here fails silently.
                        flow.trace.normalizedStartFact = "spell.relocate_first_armed";
                        flow.trace.normalizedCompleteFact = "tutorial.relocate_info_closed";
                        break;
                    case "Tut_15":
                        flow.trace.normalizedDisplaySubtype = "PetGacha";
                        break;
                }
            }
        }

        /// <summary>
        /// Locates the header row AND the column the flow ids live in. Every other GD column is
        /// read relative to that index, so a column inserted to the left of the id (the "Step"
        /// display-order column added 2026-09-18) shifts the whole row without any index edits.
        /// </summary>
        private static bool FindHeader(List<List<string>> rows, out int headerIdx, out int idColumn)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                for (int c = 0; c < row.Count; c++)
                {
                    string cell = row[c]?.Trim() ?? string.Empty;
                    foreach (var marker in HeaderMarkers)
                    {
                        if (!string.Equals(cell, marker, StringComparison.Ordinal)) continue;
                        headerIdx = i;
                        idColumn = c;
                        return true;
                    }
                }
            }

            headerIdx = -1;
            idColumn = -1;
            return false;
        }

        /// <summary>RFC4180 parser: quoted fields may contain commas, newlines, and escaped quotes ("").</summary>
        public static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            var currentRow = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;
            int i = 0;
            int len = text.Length;
            bool rowHasContent = false;

            while (i < len)
            {
                char c = text[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < len && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i += 2;
                            continue;
                        }
                        inQuotes = false;
                        i++;
                        continue;
                    }
                    field.Append(c);
                    i++;
                    continue;
                }

                switch (c)
                {
                    case '"':
                        inQuotes = true;
                        rowHasContent = true;
                        i++;
                        break;
                    case ',':
                        currentRow.Add(field.ToString());
                        field.Clear();
                        rowHasContent = true;
                        i++;
                        break;
                    case '\r':
                        i++;
                        break;
                    case '\n':
                        currentRow.Add(field.ToString());
                        field.Clear();
                        rows.Add(currentRow);
                        currentRow = new List<string>();
                        rowHasContent = false;
                        i++;
                        break;
                    default:
                        field.Append(c);
                        rowHasContent = true;
                        i++;
                        break;
                }
            }

            if (field.Length > 0 || currentRow.Count > 0 || rowHasContent)
            {
                currentRow.Add(field.ToString());
                rows.Add(currentRow);
            }

            return rows;
        }
    }
}
