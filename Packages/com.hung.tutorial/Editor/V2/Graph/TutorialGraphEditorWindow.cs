using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Hung.Tutorial.Editor.Authoring;
using Hung.Tutorial.Editor.Import;
using Hung.Tutorial.Editor.Compile;
using Hung.Tutorial.Editor.Validation;
using UnityCampaign = Hung.Tutorial.Unity.TutorialCampaignSO;

namespace Hung.Tutorial.Editor.Graph
{
    /// <summary>
    /// Minimal functional editor for TutorialCampaignSourceSO: select a flow/node, edit basic
    /// fields, and drive the Plan C pipeline (import/validate/compile/coverage) via toolbar
    /// buttons. Intentionally list/inspector-based rather than a full drag-and-drop canvas -
    /// see .cursor/plans/design/tutorial-platform-plan-c-authoring-compatibility.md Task 8 for the
    /// scope call. Full canvas UX stays on the legacy Tutorial.EditorTools.TutorialGraphEditorWindow
    /// for the pre-migration TutorialGraphSO asset only.
    /// </summary>
    public sealed class TutorialGraphEditorWindow : EditorWindow
    {
        private TutorialCampaignSourceSO _source;
        [SerializeField] private UnityCampaign _compileTarget;
        private string _csvPath = "Assets/../.task_tracking/GD/csv/Tutorial.csv";
        private readonly TutorialGraphEditorModel _model = new TutorialGraphEditorModel();

        private Vector2 _flowListScroll;
        private Vector2 _nodeListScroll;
        private Vector2 _diagnosticsScroll;
        private string _selectedFlowId;
        private string _selectedNodeId;

        private List<TutorialValidationDiagnostic> _diagnostics = new List<TutorialValidationDiagnostic>();
        private TutorialCoverageResult _coverage;
        private bool _followRuntime;

        [MenuItem("Tools/PetVsMonster/Content/Tutorial/Campaign Source Editor")]
        public static void Open()
        {
            var win = GetWindow<TutorialGraphEditorWindow>("Tutorial Campaign Source");
            win.minSize = new Vector2(760, 420);
            win.Show();
        }

        private void OnEnable()
        {
            if (_source == null && Selection.activeObject is TutorialCampaignSourceSO s) SetSource(s);
            // A domain reload restores _source but not the non-serialized model.
            _model.SetSource(_source);
        }

        private void OnSelectionChange()
        {
            if (Selection.activeObject is TutorialCampaignSourceSO s && s != _source)
            {
                SetSource(s);
                Repaint();
            }
        }

        private void SetSource(TutorialCampaignSourceSO s)
        {
            _source = s;
            _model.SetSource(s);
            _selectedFlowId = null;
            _selectedNodeId = null;
        }

        private void OnGUI()
        {
            DrawToolbar();

            EditorGUI.BeginChangeCheck();
            var picked = (TutorialCampaignSourceSO)EditorGUILayout.ObjectField("Campaign Source", _source, typeof(TutorialCampaignSourceSO), false);
            if (EditorGUI.EndChangeCheck()) SetSource(picked);
            _compileTarget = (UnityCampaign)EditorGUILayout.ObjectField("Compile Target", _compileTarget, typeof(UnityCampaign), false);

            if (_source == null)
            {
                EditorGUILayout.HelpBox("Select or assign a TutorialCampaignSourceSO asset to edit.", MessageType.Info);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            DrawFlowList();
            DrawNodeList();
            DrawDiagnostics();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Import GD", EditorStyles.toolbarButton, GUILayout.Width(78))) ImportGd();
            if (GUILayout.Button("Validate", EditorStyles.toolbarButton, GUILayout.Width(66))) Validate();
            using (new EditorGUI.DisabledScope(_diagnostics.Exists(d => d.Severity == TutorialDiagnosticSeverity.Error)))
            {
                if (GUILayout.Button("Compile", EditorStyles.toolbarButton, GUILayout.Width(66))) Compile();
            }
            if (GUILayout.Button("Coverage", EditorStyles.toolbarButton, GUILayout.Width(70))) BuildCoverage();
            if (GUILayout.Button("Migrate Legacy Layout", EditorStyles.toolbarButton, GUILayout.Width(150))) MigrateLegacyLayout();
            _followRuntime = GUILayout.Toggle(_followRuntime, "Follow Runtime", EditorStyles.toolbarButton, GUILayout.Width(100));

            GUILayout.FlexibleSpace();
            GUILayout.Label($"Diagnostics: {_diagnostics.Count}", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void ImportGd()
        {
            if (_source == null) return;
            string fullPath = System.IO.Path.GetFullPath(_csvPath);
            if (!System.IO.File.Exists(fullPath))
            {
                Debug.LogError($"TutorialGraphEditorWindow: CSV not found at {fullPath}");
                return;
            }
            string csvText = System.IO.File.ReadAllText(fullPath, System.Text.Encoding.UTF8);
            Undo.RecordObject(_source, "Import GD Flows");
            var result = TutorialCsvImporter.Import(csvText, _source);
            TutorialCsvImporter.ApplyApprovedNormalizations(_source);
            EditorUtility.SetDirty(_source);
            Debug.Log($"TutorialGraphEditorWindow: imported {result.ImportedCount} flows, {result.Diagnostics.Count} diagnostics.");
        }

        private void Validate()
        {
            if (_source == null) return;
            var manifest = BuildDefaultManifest();
            _diagnostics = TutorialCampaignValidator.Validate(_source, manifest);
        }

        private void Compile()
        {
            if (_source == null) return;
            if (_compileTarget == null)
            {
                Debug.LogWarning("TutorialGraphEditorWindow: assign Compile Target (TutorialCampaign_Main) before compiling.");
                return;
            }
            var result = TutorialCampaignCompiler.Compile(_source, _compileTarget);
            if (!result.Success)
            {
                foreach (var e in result.Errors) Debug.LogError($"Compile error [{e.FlowId}/{e.NodeId}]: {e.Message}");
            }
            else
            {
                AssetDatabase.SaveAssets();
                Debug.Log("TutorialGraphEditorWindow: compile succeeded.");
            }
        }

        private void BuildCoverage()
        {
            if (_source == null) return;
            _coverage = TutorialCoverageReport.Build(_source);
            _diagnostics = _coverage.Diagnostics;
        }

        private void MigrateLegacyLayout()
        {
            Debug.Log("TutorialGraphEditorWindow: legacy layout migration menu action lives on the pre-migration " +
                "Tutorial.EditorTools.TutorialGraphEditorWindow (Tools/PetVsMonster/Content/Tutorial/Graph Editor) " +
                "until TutorialGraph_Level0.asset positions are migrated per Task 8 Step 2.");
        }

        private static TutorialCapabilityManifest BuildDefaultManifest()
        {
            var m = new TutorialCapabilityManifest();
            m.HandlerTypeIds.Add("wait.fact");
            m.HandlerTypeIds.Add("command");
            m.HandlerTypeIds.Add("present");
            m.HandlerTypeIds.Add("present.until");
            m.HandlerTypeIds.Add("control");
            m.HandlerTypeIds.Add("branch");
            m.HandlerTypeIds.Add("checkpoint");
            m.HandlerTypeIds.Add("complete");
            m.HandlerTypeIds.Add("legacy.step");
            return m;
        }

        private void DrawFlowList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(220));
            EditorGUILayout.LabelField("Flows", EditorStyles.boldLabel);
            _flowListScroll = EditorGUILayout.BeginScrollView(_flowListScroll);
            foreach (var flow in _source.flows)
            {
                bool selected = flow.flowId == _selectedFlowId;
                var style = selected ? EditorStyles.helpBox : GUI.skin.label;
                if (GUILayout.Button(flow.flowId, style))
                {
                    _selectedFlowId = flow.flowId;
                    _selectedNodeId = null;
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawNodeList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(260));
            EditorGUILayout.LabelField("Nodes", EditorStyles.boldLabel);
            var flow = _model.FindFlow(_selectedFlowId);
            if (flow == null)
            {
                EditorGUILayout.HelpBox("Select a flow.", MessageType.None);
                EditorGUILayout.EndVertical();
                return;
            }

            _nodeListScroll = EditorGUILayout.BeginScrollView(_nodeListScroll);
            foreach (var rank in _model.CalculateRanksAsList(flow))
            {
                var node = flow.nodes.Find(n => n.nodeId == rank.NodeId);
                if (node == null) continue;
                bool selected = node.nodeId == _selectedNodeId;
                var style = selected ? EditorStyles.helpBox : GUI.skin.label;
                if (GUILayout.Button($"[{rank.Rank}] {node.nodeId} ({node.typeId})", style))
                    _selectedNodeId = node.nodeId;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        // Key/value rows for the selected node. Goes through SerializedObject for undo and dirty.
        private void DrawNodeArguments()
        {
            if (string.IsNullOrEmpty(_selectedNodeId)) return;
            int flowIndex = _source.flows.FindIndex(f => f.flowId == _selectedFlowId);
            int nodeIndex = flowIndex < 0 ? -1 : _source.flows[flowIndex].nodes.FindIndex(n => n.nodeId == _selectedNodeId);
            if (nodeIndex < 0) return;

            var serialized = new SerializedObject(_source);
            SerializedProperty args = serialized.FindProperty("flows").GetArrayElementAtIndex(flowIndex)
                .FindPropertyRelative("nodes").GetArrayElementAtIndex(nodeIndex)
                .FindPropertyRelative("arguments");

            EditorGUILayout.LabelField($"Arguments: {_selectedNodeId}", EditorStyles.boldLabel);
            for (int i = 0; i < args.arraySize; i++)
            {
                SerializedProperty arg = args.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(arg.FindPropertyRelative("key"), GUIContent.none);
                EditorGUILayout.PropertyField(arg.FindPropertyRelative("value"), GUIContent.none);
                bool remove = GUILayout.Button("x", GUILayout.Width(22));
                EditorGUILayout.EndHorizontal();
                if (remove)
                {
                    args.DeleteArrayElementAtIndex(i);
                    break;
                }
            }
            if (GUILayout.Button("Add Argument")) args.arraySize++;
            serialized.ApplyModifiedProperties();
            EditorGUILayout.Space();
        }

        private void DrawDiagnostics()
        {
            EditorGUILayout.BeginVertical();
            _diagnosticsScroll = EditorGUILayout.BeginScrollView(_diagnosticsScroll);
            DrawNodeArguments();
            EditorGUILayout.LabelField("Diagnostics", EditorStyles.boldLabel);

            foreach (var d in _diagnostics)
            {
                if (_selectedNodeId != null && d.NodeId != _selectedNodeId && d.FlowId != _selectedFlowId) continue;
                var icon = d.Severity == TutorialDiagnosticSeverity.Error ? MessageType.Error : MessageType.Warning;
                EditorGUILayout.HelpBox($"[{d.Code}] {d.FlowId}/{d.NodeId}: {d.Message}", icon);
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }
    }
}
