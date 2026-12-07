using System;
using System.Collections.Generic;
using UnityEngine;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.Editor.Authoring
{
    /// <summary>
    /// Editable source-of-truth for a tutorial campaign: GD-imported flows enriched with
    /// authored graph nodes, editor layout positions, and traceability back to the CSV.
    /// The compiler (Task 4) reads this and emits a runtime TutorialCampaignSO; editor-only
    /// fields (editorPosition, trace) are never copied into the compiled output.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialCampaignSource", menuName = "Tutorial/Campaign Source (Editor)")]
    public sealed class TutorialCampaignSourceSO : ScriptableObject
    {
        public int contentVersion = 1;
        public string campaignId = "main";
        public List<TutorialFlowSource> flows = new List<TutorialFlowSource>();
    }

    [Serializable]
    public sealed class TutorialFlowSource
    {
        public string flowId;
        public TutorialFlowKind kind;
        public string startNodeId;
        public string completeNodeId;
        public string eligibilityFact;
        public string nextFlowId;
        public TutorialGdTrace trace = new TutorialGdTrace();
        public List<TutorialNodeSource> nodes = new List<TutorialNodeSource>();
    }

    [Serializable]
    public sealed class TutorialGdTrace
    {
        public string gdName;
        public string location;
        public string description;
        public string figmaLink;

        /// <summary>Raw "start|end" trigger text as written in the GD sheet, unedited.</summary>
        public string sourceRow;

        /// <summary>Approved normalized start marker fact key (empty until normalization runs).</summary>
        public string normalizedStartFact;

        /// <summary>Approved normalized complete marker fact key (empty until normalization runs).</summary>
        public string normalizedCompleteFact;

        /// <summary>Approved normalized display subtype override, e.g. Tut_15 -> "PetGacha" (empty if none).</summary>
        public string normalizedDisplaySubtype;
    }

    [Serializable]
    public sealed class TutorialNodeSource
    {
        public string nodeId;
        public string typeId;
        public bool durableCheckpoint;
        public TutorialInteractionPolicy policy;
        public string targetKey;
        public Vector2 editorPosition;
        public List<TutorialNodeSourceArg> arguments = new List<TutorialNodeSourceArg>();
        public List<TutorialNodeSourceEdge> edges = new List<TutorialNodeSourceEdge>();
    }

    [Serializable] public sealed class TutorialNodeSourceArg { public string key; public string value; }
    [Serializable] public sealed class TutorialNodeSourceEdge { public string outcome; public string nextNodeId; }
}
