using UnityEngine;

namespace Hung.Feel.Unity
{
    /// <summary>Ticks <see cref="Feel.Runner"/> with real time and <c>Time.timeScale</c> (Scaled channel). Created on demand, survives scene loads.</summary>
    [AddComponentMenu("")]
    public sealed class FeelDriver : MonoBehaviour
    {
        static FeelDriver instance;

        internal static void Ensure()
        {
            if (instance != null) return;
            // Two drivers would tick every timeline twice. Remove any stray left by an earlier
            // session (domain reload off, or an old HideAndDontSave driver that outlived play).
            foreach (FeelDriver stray in Resources.FindObjectsOfTypeAll<FeelDriver>())
                if (stray != null) { stray.enabled = false; Destroy(stray.gameObject); }
            var go = new GameObject("[FeelDriver]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FeelDriver>();
        }

        void Update() => Feel.Runner.Tick(FeelTime.UnscaledDelta, Time.timeScale);

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
