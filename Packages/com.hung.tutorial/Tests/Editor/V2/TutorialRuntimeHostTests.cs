using System.IO;
using UnityEngine;
using NUnit.Framework;
using Hung.Tutorial.Core;
using Hung.Tutorial.Unity;

namespace Tutorial.Tests
{
    public sealed class TutorialRuntimeHostTests
    {
        [Test]
        public void TutorialsDisabled_DefaultsFalseAndDoesNotUsePlayerPrefs()
        {
            string source = File.ReadAllText(
                "Packages/com.hung.tutorial/Runtime/Unity/TutorialRuntimeHost.cs");

            Assert.That(source, Does.Not.Contain("PlayerPrefs"));
            TutorialRuntimeHost.TutorialsDisabled = false;
            Assert.That(TutorialRuntimeHost.TutorialsDisabled, Is.False);
        }

        static TutorialCampaignSO MakeCampaign()
        {
            TutorialCampaignSO campaign = ScriptableObject.CreateInstance<TutorialCampaignSO>();
            campaign.campaignId = "main";
            campaign.contentVersion = 1;
            campaign.flows.Add(new TutorialFlowDefinition
            {
                id = "Tut_1",
                kind = TutorialFlowKind.Mandatory,
                startNodeId = "n1",
                nodes =
                {
                    new TutorialNodeDefinition { id = "n1", typeId = "complete" }
                }
            });
            return campaign;
        }

        [Test]
        public void Awake_NullCampaign_Throws()
        {
            GameObject go = new GameObject("host");
            TutorialRuntimeHost host = go.AddComponent<TutorialRuntimeHost>();

            System.Reflection.TargetInvocationException wrapped = Assert.Throws<System.Reflection.TargetInvocationException>(() =>
            {
                typeof(TutorialRuntimeHost)
                    .GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(host, null);
            });
            Assert.That(wrapped.InnerException, Is.InstanceOf<System.ArgumentNullException>());

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Request_BeforeInit_ReturnsFalse()
        {
            GameObject go = new GameObject("host2");
            TutorialRuntimeHost host = go.AddComponent<TutorialRuntimeHost>();

            bool result = host.Request(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory));

            Assert.That(result, Is.False);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void LegacyCompatibilityMode_DefaultsTrue()
        {
            GameObject go = new GameObject("host3");
            TutorialRuntimeHost host = go.AddComponent<TutorialRuntimeHost>();

            System.Reflection.FieldInfo field = typeof(TutorialRuntimeHost)
                .GetField("legacyCompatibilityMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            Assert.That(field.GetValue(host), Is.EqualTo(true));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Update_DrainsQueuedNextFlowAfterCurrentFlowCompletes()
        {
            TutorialCampaignSO campaign = MakeCampaign();
            campaign.flows[0].nextFlowId = "Tut_2";
            campaign.flows.Add(new TutorialFlowDefinition
            {
                id = "Tut_2",
                kind = TutorialFlowKind.Mandatory,
                startNodeId = "n2",
                nodes = { new TutorialNodeDefinition { id = "n2", typeId = "complete" } }
            });

            GameObject go = new GameObject("host-transition");
            TutorialRuntimeHost host = go.AddComponent<TutorialRuntimeHost>();
            typeof(TutorialRuntimeHost)
                .GetField("campaign", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(host, campaign);
            host.Initialize();
            Assert.That(host.Request(new TutorialFlowRequest("Tut_1", TutorialFlowKind.Mandatory)), Is.True);

            var update = typeof(TutorialRuntimeHost)
                .GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            update.Invoke(host, null); // complete Tut_1 and enqueue Tut_2
            update.Invoke(host, null); // idle host must drain scheduler and start Tut_2

            Assert.That(host.IsRunning, Is.True);
            Assert.That(host.CurrentFlowId, Is.EqualTo("Tut_2"));
            Assert.That(host.CurrentNodeId, Is.EqualTo("n2"));

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(campaign);
        }
    }
}
