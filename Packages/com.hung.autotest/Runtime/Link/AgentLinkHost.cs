using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Hung.AutoTest.Link
{
    /// <summary>
    /// Opens the agent link when <see cref="StartFile"/> lies in the persistent data folder at launch. Without the file
    /// nothing is created and no port is opened. A player has the link only when built with HUNG_AGENT_LINK as well: some
    /// games keep HUNG_AUTOTEST in store builds. The game sets <see cref="HandlerFactory"/> before the first scene loads.
    /// </summary>
    public sealed class AgentLinkHost : MonoBehaviour
    {
        public const string StartFile = "agent-link.txt";
        public const int DefaultPort = 17817;

        public static Func<IAutoTestLinkHandler> HandlerFactory;

        /// <summary>Optional: closes what covers the game, such as an ad that ignores Back, and returns true when it did.
        /// Called on a link thread attached to Java, because the game itself stands still.</summary>
        public static Func<bool> CloseCovering;

        /// <summary>The start file existed at launch. Valid from BeforeSplashScreen on.</summary>
        public static bool Armed { get; private set; }

#if UNITY_EDITOR || HUNG_AGENT_LINK
        private AgentLinkServer server;
        private AgentLinkSession session;
        private AgentLinkRequest request;
        private IEnumerator routine;
        private readonly AgentLinkClock clock = new AgentLinkClock(() => Time.realtimeSinceStartup);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ReadStartFile()
        {
            HandlerFactory = null;
            CloseCovering = null;
            Armed = File.Exists(Path.Combine(Application.persistentDataPath, StartFile));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!Armed) return;
            if (HandlerFactory == null || AutoTestRunner.SnapshotBuilderFactory == null)
            {
                Debug.LogError("[AgentLink] Start file found, but the game set no HandlerFactory or SnapshotBuilderFactory.");
                return;
            }
            var host = new GameObject("AgentLinkHost");
            DontDestroyOnLoad(host);
            host.AddComponent<AgentLinkHost>();
        }

        /// <summary>The game's own way to close comes first; Back is for everything it does not know.</summary>
        public static void GoBack(Func<bool> closeCovering, Action pressBack)
        {
            if (closeCovering == null || !closeCovering()) pressBack();
        }

        private void Awake()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            AutoTestBootstrapper.ResetKick();
            session = new AgentLinkSession(HandlerFactory(), AutoTestRunner.SnapshotBuilderFactory(), () => clock.Now);
            server = new AgentLinkServer(DefaultPort);
#if UNITY_ANDROID && !UNITY_EDITOR
            server.BackKey = GoBackOnDevice;
#endif
            Debug.Log("[AgentLink] listening on 127.0.0.1:" + server.Port);
        }

        private void Update()
        {
            if (server == null) return;
            bool ready = AutoTestBootstrapper.IsGameplayReady;
            if (!ready && routine == null) AutoTestBootstrapper.TryKickBoot();

            if (routine == null)
            {
                if (!server.TryTake(out request)) return;
                // Only for the first screen: a running game may leave the menu, which the ready check also asks for.
                if (!ready && !everReady)
                {
                    server.Complete(AgentLinkResponse.Create(request.id, AgentLinkStatus.Error, "game not ready"));
                    return;
                }
                everReady = true;
                routine = session.Run(request, server.Complete);
            }

            try
            {
                if (!routine.MoveNext()) routine = null;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                server.Complete(AgentLinkResponse.Create(request.id, AgentLinkStatus.Error, e.ToString()));
                routine = null;
            }
        }

        private bool everReady;

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Android lets an app send keys to its own windows, an ad's full screen included.</summary>
        private static void PressBack()
        {
            const int KeyCodeBack = 4;
            using var instrumentation = new AndroidJavaObject("android.app.Instrumentation");
            instrumentation.Call("sendKeyDownUpSync", KeyCodeBack);
        }

        private static void GoBackOnDevice()
        {
            AndroidJNI.AttachCurrentThread();
            try { GoBack(CloseCovering, PressBack); }
            finally { AndroidJNI.DetachCurrentThread(); }
        }
#endif

        private void OnApplicationPause(bool isPaused)
        {
            if (server != null) server.Paused = isPaused;
            clock.Paused = isPaused;
        }

        private void OnDestroy()
        {
            server?.Dispose();
            session?.Dispose();
        }
#endif
    }
}
