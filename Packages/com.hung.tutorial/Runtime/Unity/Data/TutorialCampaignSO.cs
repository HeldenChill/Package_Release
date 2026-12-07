using System;
using System.Collections.Generic;
using UnityEngine;
using Hung.Tutorial.Core;

namespace Hung.Tutorial.Unity
{
    [CreateAssetMenu(fileName = "TutorialCampaign", menuName = "Tutorial/Campaign")]
    public sealed class TutorialCampaignSO : ScriptableObject
    {
        public int contentVersion = 1;
        public string campaignId = "main";
        public List<TutorialFlowDefinition> flows = new List<TutorialFlowDefinition>();
        public List<TutorialIdMigration> migrations = new List<TutorialIdMigration>();
    }

    [Serializable]
    public sealed class TutorialFlowDefinition
    {
        public string id;
        public TutorialFlowKind kind;
        public string startNodeId;
        public string eligibilityFact;
        public string nextFlowId;
        public List<TutorialNodeDefinition> nodes = new List<TutorialNodeDefinition>();
    }

    [Serializable]
    public sealed class TutorialNodeDefinition
    {
        public string id;
        public string typeId;
        public bool durableCheckpoint;
        public TutorialInteractionPolicy interactionPolicy;
        public string targetKey;
        public List<TutorialStringPair> arguments = new List<TutorialStringPair>();
        public List<TutorialEdgeDefinition> edges = new List<TutorialEdgeDefinition>();
    }

    [Serializable] public sealed class TutorialEdgeDefinition { public string outcome; public string nextNodeId; }
    [Serializable] public sealed class TutorialStringPair { public string key; public string value; }
    [Serializable] public sealed class TutorialIdMigration { public string oldId; public string newId; }
}
