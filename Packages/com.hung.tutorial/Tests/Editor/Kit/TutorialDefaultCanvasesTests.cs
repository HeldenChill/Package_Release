using System.Linq;
using Hung.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hung.Tutorial.Kit.Tests
{
    /// <summary>The package ships its own tutorial canvases; games must not need a copy.</summary>
    public sealed class TutorialDefaultCanvasesTests
    {
        const string PackageRoot = "Packages/com.hung.tutorial/";

        static readonly string[] AllowedRoots =
        {
            // The package itself, its package.json dependencies, Unity packages and built-ins: never a game's Assets/.
            PackageRoot, "Packages/com.hung.ui/", "Packages/com.hung.base/", "Packages/com.hung.data/",
            "Packages/com.hung.designpattern/", "Packages/com.hung.utilities/",
            "Packages/com.unity.", "Resources/unity_builtin_extra", "Library/unity default resources"
        };

        static string PrefabPath<T>() where T : UICanvas
        {
            T[] matches = Resources.LoadAll<UICanvas>("UI/").OfType<T>().ToArray();
            Assert.AreEqual(1, matches.Length, $"expected exactly one Resources/UI {typeof(T).Name}");
            return AssetDatabase.GetAssetPath(matches[0]);
        }

        [Test]
        public void Resources_ContainsPackageTutorialCanvases()
        {
            StringAssert.StartsWith(PackageRoot, PrefabPath<TutorialActionsCanvas>());
            StringAssert.StartsWith(PackageRoot, PrefabPath<CallOutCanvas>());
        }

        [Test]
        public void PackageCanvases_HaveNoMissingScripts()
        {
            foreach (string path in new[] { PrefabPath<TutorialActionsCanvas>(), PrefabPath<CallOutCanvas>() })
            {
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject),
                        $"missing script on {path} / {t.name}");
            }
        }

        /// <summary>A game only has the sorting layers it defines; a canvas on an unknown layer is not drawn
        /// over the game UI. Package canvases therefore stay on Default (id 0) and sort by order.</summary>
        [Test]
        public void PackageCanvases_UseDefaultSortingLayer()
        {
            foreach (string path in new[] { PrefabPath<TutorialActionsCanvas>(), PrefabPath<CallOutCanvas>() })
            {
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                    Assert.AreEqual(0, canvas.sortingLayerID, $"{path} / {canvas.name} uses sorting layer {canvas.sortingLayerID}, not Default");
            }
        }

        [Test]
        public void PackageCanvases_ReferenceOnlyPackageAssets()
        {
            foreach (string path in new[] { PrefabPath<TutorialActionsCanvas>(), PrefabPath<CallOutCanvas>() })
            {
                foreach (string dep in AssetDatabase.GetDependencies(path, true))
                    Assert.IsTrue(AllowedRoots.Any(dep.StartsWith), $"{path} depends on {dep}, outside the package");
            }
        }
    }
}
