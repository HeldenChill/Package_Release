using UICanvas = global::Hung.UI.UICanvas;
using UIAnim = global::Hung.UI.UIAnim;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hung.Tutorial.Core;
using Hung.Tutorial.Kit;
using Hung.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hung.Tutorial.Kit.Tests
{
    public sealed class TutorialUiBridgeTests
    {
        sealed class FakeWorldDisplay : ITutorialWorldDisplay
        {
            public int ShowCount;
            public int HideCount;
            public TutorialWorldHighlightTarget LastTarget;
            public TutorialWorldPlacementGuideTarget LastPlacementGuide;

            public void ShowRectangle(TutorialWorldHighlightTarget target)
            {
                ShowCount++;
                LastTarget = target;
            }

            public void ShowPlacementGuide(TutorialWorldPlacementGuideTarget target)
            {
                ShowCount++;
                LastPlacementGuide = target;
            }

            public void Hide() => HideCount++;
        }


        sealed class FakeUIService : IUIAcquisitionService, ITutorialWorldProjector
        {
            public Dictionary<Type, UICanvas> Instances = new Dictionary<Type, UICanvas>();
            public bool ReturnNullNextCall;
            public bool AlwaysReturnNull;
            public int AddressableRequestCount;
            public RectTransform ParentCanvas;
            public Vector2 ProjectedPosition;
            public Vector3 LastProjectedWorldPosition;

            public RectTransform ParentRect => ParentCanvas;
            public Vector2 WorldToUI(Vector3 worldPosition, RectTransform parent)
            {
                LastProjectedWorldPosition = worldPosition;
                return ProjectedPosition;
            }

            public T GetUI<T>() where T : UICanvas => Instances.TryGetValue(typeof(T), out var v) ? (T)v : null;

            public Task<UIAcquireResult<T>> AcquireAsync<T>(string address) where T : UICanvas
            {
                AddressableRequestCount++;
                if (ReturnNullNextCall || AlwaysReturnNull)
                {
                    ReturnNullNextCall = false;
                    return Task.FromResult(UIAcquireResult<T>.Failed(
                        address, UIAcquireFailure.LoadFailed, "fake load failure"));
                }
                if (!Instances.TryGetValue(typeof(T), out var v))
                {
                    v = new GameObject(typeof(T).Name).AddComponent(typeof(T)) as UICanvas;
                    WireMinimalSerializedFields(v);
                    Instances[typeof(T)] = v;
                }
                return Task.FromResult(UIAcquireResult<T>.Success(address, (T)v));
            }

            static void WireMinimalSerializedFields(UICanvas canvas)
            {
                // UISCanvas.Open/Show/Hide iterate these [SerializeField] arrays. A prefab supplies
                // them; a runtime AddComponent leaves them null, so the show path NREs. Empty arrays
                // give the same behaviour as a canvas authored with no anims/components.
                SetPrivateField(canvas, "anims", new UIAnim[0]);
                SetPrivateField(canvas, "canvasComponent", new UICanvasComponent[0]);

                if (canvas is TutorialActionsCanvas)
                {
                    var handGo = new GameObject("Hand", typeof(RectTransform), typeof(CanvasGroup));
                    handGo.transform.SetParent(canvas.transform, false);
                    SetPrivateField(canvas, "handRectTf", handGo.GetComponent<RectTransform>());
                    SetPrivateField(canvas, "handCanvasGroup", handGo.GetComponent<CanvasGroup>());
                    SetPrivateField(canvas, "rect", canvas.GetComponent<RectTransform>() ?? canvas.gameObject.AddComponent<RectTransform>());
                }
                else if (canvas is CallOutCanvas)
                {
                    var template = new GameObject("CalloutTemplate", typeof(RectTransform), typeof(Image));
                    template.transform.SetParent(canvas.transform, false);
                    template.SetActive(false);
                    var maskGo = new GameObject("BackGround", typeof(RectTransform), typeof(TutorialMaskRaycastImage));
                    maskGo.transform.SetParent(canvas.transform, false);
                    SetPrivateField(canvas, "calloutTemplate", template.GetComponent<RectTransform>());
                    SetPrivateField(canvas, "backgroundMask", maskGo.GetComponent<TutorialMaskRaycastImage>());
                }
            }

            public static void SetPrivateField(object target, string fieldName, object value)
            {
                // Walk up the hierarchy: GetField does not see private/protected fields declared on a
                // BASE type (e.g. UISCanvas.anims under CallOutCanvas), which silently no-opped.
                for (System.Type t = target.GetType(); t != null; t = t.BaseType)
                {
                    var field = t.GetField(fieldName,
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly);
                    if (field != null) { field.SetValue(target, value); return; }
                }
            }


            public void DestroyAll()
            {
                foreach (var kv in Instances)
                    if (kv.Value != null) UnityEngine.Object.DestroyImmediate(kv.Value.gameObject);
                Instances.Clear();
                if (ParentCanvas != null) UnityEngine.Object.DestroyImmediate(ParentCanvas.gameObject);
            }
        }

        FakeUIService _fake;

        [SetUp]
        public void SetUp()
        {
            _fake = new FakeUIService();
            TutorialWorldTargetAnchor.DefaultProjector = _fake;
        }

        [TearDown]
        public void TearDown()
        {
            _fake.DestroyAll();
            TutorialWorldTargetAnchor.DefaultProjector = null;
            Time.timeScale = 1f;
        }

        [Test]
        public void WorldTargetAnchor_FollowProjectsBeforeReturning()
        {
            _fake.ParentCanvas = new GameObject("ParentCanvas", typeof(RectTransform)).GetComponent<RectTransform>();
            _fake.ProjectedPosition = new Vector2(123f, -456f);
            var anchorGo = new GameObject("anchor", typeof(RectTransform), typeof(TutorialWorldTargetAnchor));
            var targetGo = new GameObject("world target");
            try
            {
                var anchor = anchorGo.GetComponent<TutorialWorldTargetAnchor>();

                anchor.Follow(targetGo.transform);

                Assert.AreEqual(_fake.ProjectedPosition, anchor.RectTransform.anchoredPosition,
                    "Follow must project before returning because ShowDrag snapshots this rect in the same frame.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(anchorGo);
                UnityEngine.Object.DestroyImmediate(targetGo);
            }
        }

        [Test]
        public void WorldTargetAnchor_ConfigureWorldPosition_ProjectsBeforeReturning()
        {
            _fake.ParentCanvas = new GameObject("ParentCanvas", typeof(RectTransform)).GetComponent<RectTransform>();
            _fake.ProjectedPosition = new Vector2(123f, -456f);
            var anchorGo = new GameObject("anchor", typeof(RectTransform), typeof(TutorialWorldTargetAnchor));
            try
            {
                var anchor = anchorGo.GetComponent<TutorialWorldTargetAnchor>();

                anchor.ConfigureWorldPosition(new Vector3(8f, 9f, 0f));

                Assert.AreEqual(_fake.ProjectedPosition, anchor.RectTransform.anchoredPosition,
                    "ConfigureWorldPosition must project before returning because ShowDrag snapshots this rect in the same frame.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(anchorGo);
            }
        }

        [Test]
        public void WorldTargetAnchor_CalculateAveragePosition_UsesEveryCell()
        {
            var method = typeof(TutorialWorldTargetAnchor).GetMethod("CalculateAveragePosition",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.That(method, Is.Not.Null);

            var positions = new List<Vector3>
            {
                Vector3.zero,
                new Vector3(2f, 0f, 0f),
                new Vector3(0f, 4f, 0f),
            };
            var center = (Vector3)method.Invoke(null, new object[] { positions });

            Assert.That(center.x, Is.EqualTo(2f / 3f).Within(0.0001f));
            Assert.That(center.y, Is.EqualTo(4f / 3f).Within(0.0001f));
            Assert.That(center.z, Is.Zero.Within(0.0001f));
        }

        [Test]
        public void HandDrag_AuthorsFadeOutBeforeResettingToStart()
        {
            string path = "Packages/com.hung.tutorial/Runtime/UI/TutorialActionsCanvas.cs";
            string source = System.IO.File.ReadAllText(path);
            int showDrag = source.IndexOf("public void ShowDrag", StringComparison.Ordinal);
            int openV2 = source.IndexOf("void OpenV2", showDrag, StringComparison.Ordinal);
            string body = source.Substring(showDrag, openV2 - showDrag);
            int fadeOut = body.IndexOf("DOFade(0, 0.3f)", StringComparison.Ordinal);
            int reset = body.IndexOf("AppendCallback(() => handRectTf.position = startPosition)", StringComparison.Ordinal);

            Assert.That(fadeOut, Is.GreaterThanOrEqualTo(0));
            Assert.That(reset, Is.GreaterThan(fadeOut),
                "Hand must finish its 0.3s fade-out at the destination before resetting invisibly to the Puppy.");
        }

        static T GetPrivateField<T>(object target, string fieldName)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(fieldName,
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly);
                if (field != null) return (T)field.GetValue(target);
            }
            throw new MissingFieldException(target.GetType().FullName, fieldName);
        }

        [Test]
        public void Present_TargetRequired_ComposesHandHighlightAndBlocking()
        {
            var bridge = new TutorialUiBridge(_fake);
            var targetGo = new GameObject("target", typeof(RectTransform));
            var target = targetGo.GetComponent<RectTransform>();
            try
            {
                var lease = bridge.Present(TutorialPresentationKeys.TargetRequired, target, new Dictionary<string, string>());
                Assert.IsNotNull(lease);

                var interaction = bridge.Acquire(TutorialInteractionPolicy.RestrictTargets, new List<object> { target });
                Assert.IsNotNull(interaction);

                interaction.Dispose();
                lease.Dispose();
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(targetGo);
            }
        }

        [Test]
        public void Present_TargetGuide_ComposesHandHighlightWithoutBlocking()
        {
            var bridge = new TutorialUiBridge(_fake);
            var targetGo = new GameObject("target", typeof(RectTransform));
            var target = targetGo.GetComponent<RectTransform>();
            try
            {
                var lease = bridge.Present(TutorialPresentationKeys.TargetGuide, target, new Dictionary<string, string>());
                Assert.IsNotNull(lease);

                var interaction = bridge.Acquire(TutorialInteractionPolicy.Guide, Array.Empty<object>());
                Assert.IsNotNull(interaction);

                interaction.Dispose();
                lease.Dispose();
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(targetGo);
            }
        }

        [Test]
        public void Present_WorldRectangle_UsesWorldDisplayAndLeaseOwnsCleanup()
        {
            var display = new FakeWorldDisplay();
            var bridge = new TutorialUiBridge(_fake, display);
            var target = new TutorialWorldHighlightTarget(new Vector3(6f, 4f, 0f), 1, 1);
            try
            {
                var presentation = bridge.Present(
                    TutorialPresentationKeys.WorldRectangle,
                    target,
                    new Dictionary<string, string>());
                var interaction = bridge.Acquire(
                    TutorialInteractionPolicy.Guide,
                    new List<object> { target });

                Assert.IsNotNull(presentation);
                Assert.IsNotNull(interaction);
                Assert.AreEqual(1, display.ShowCount);
                Assert.AreSame(target, display.LastTarget);
                Assert.AreEqual(0, display.HideCount);

                presentation.Dispose();

                Assert.AreEqual(1, display.HideCount);
                interaction.Dispose();
            }
            finally { bridge.Dispose(); }
        }

        [Test]
        public void Present_WorldPlacementGuide_ShowsCompositeAndLeaseOwnsCleanup()
        {
            var display = new FakeWorldDisplay();
            var bridge = new TutorialUiBridge(_fake, display);
            var source = new GameObject("dragged Puppy").transform;
            var highlight = new TutorialWorldHighlightTarget(Vector3.zero, 2, 2, Vector2.one);
            var target = new TutorialWorldPlacementGuideTarget(source, highlight);
            try
            {
                var presentation = bridge.Present(
                    TutorialPresentationKeys.WorldPlacementGuide,
                    target,
                    new Dictionary<string, string>());

                Assert.IsNotNull(presentation);
                Assert.AreSame(target, display.LastPlacementGuide);
                Assert.AreSame(source, display.LastPlacementGuide.Source);
                Assert.AreEqual(highlight.DisplayCenter, display.LastPlacementGuide.Destination);

                presentation.Dispose();

                Assert.AreEqual(1, display.HideCount);
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(source.gameObject);
            }
        }

        [Test]
        public void WorldHighlightStyle_DefaultsToTwoByTwoUiAtOrder1000()
        {
            var style = TutorialWorldHighlightStyle.Default;

            Assert.AreEqual(new Vector2Int(2, 2), style.Size);
            Assert.AreEqual("UI", style.SortingLayer);
            Assert.AreEqual(1000, style.SortingOrder);
        }

        [Test]
        public void WorldHighlightStyle_ClampsSizeAndPreservesSortingTuning()
        {
            var style = new TutorialWorldHighlightStyle(new Vector2Int(0, -3), "Tutorial", 1200);

            Assert.AreEqual(new Vector2Int(1, 1), style.Size);
            Assert.AreEqual("Tutorial", style.SortingLayer);
            Assert.AreEqual(1200, style.SortingOrder);
        }

        [Test]
        public void WorldHighlightTarget_OneByOneKeepsAnchorCellCenter()
        {
            var target = new TutorialWorldHighlightTarget(
                new Vector3(4f, 7f, 0f), 1, 1, Vector2.one);

            Assert.AreEqual(new Vector3(4f, 7f, 0f), target.DisplayCenter);
            Assert.AreEqual(new Vector2(1f, 1f), target.WorldSize);
        }

        [Test]
        public void WorldHighlightTarget_TwoByTwoExpandsFromAnchorTowardPositiveAxes()
        {
            var target = new TutorialWorldHighlightTarget(
                Vector3.zero, 2, 2, Vector2.one);

            Assert.AreEqual(new Vector3(0.5f, 0.5f, 0f), target.DisplayCenter);
            Assert.AreEqual(new Vector2(2f, 2f), target.WorldSize);
        }

        [Test]
        public void Present_ViewUnavailable_ReturnsNull()
        {
            _fake.ReturnNullNextCall = true;
            var bridge = new TutorialUiBridge(_fake);
            var targetGo = new GameObject("target", typeof(RectTransform));
            var target = targetGo.GetComponent<RectTransform>();
            try
            {
                var lease = bridge.Present(TutorialPresentationKeys.TargetRequired, target, new Dictionary<string, string>());
                Assert.IsNull(lease);
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(targetGo);
            }
        }

        [Test]
        public void Present_HandDrag_GroupUsesPrimaryBundleAndHighlightsBothAuthoredFrames()
        {
            var bridge = new TutorialUiBridge(_fake);
            var startGo = new GameObject("start", typeof(RectTransform));
            var endGo = new GameObject("end", typeof(RectTransform));
            var sourceFrameGo = new GameObject("source frame", typeof(RectTransform));
            try
            {
                RectTransform start = startGo.GetComponent<RectTransform>();
                RectTransform end = endGo.GetComponent<RectTransform>();
                RectTransform sourceFrame = sourceFrameGo.GetComponent<RectTransform>();
                var drag = new TutorialDragPresentationTarget(start, end, sourceFrame);
                var group = new TutorialPresentationTargetGroup(drag, new object[] { sourceFrame, end });

                IDisposable lease = bridge.Present(TutorialPresentationKeys.HandDrag,
                    group, new Dictionary<string, string>());

                Assert.That(lease, Is.Not.Null);
                var callout = _fake.GetUI<CallOutCanvas>();
                Assert.That(GetPrivateField<List<RectTransform>>(callout, "_v2Targets"),
                    Is.EqualTo(new[] { sourceFrame, end }));
                lease.Dispose();
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(startGo);
                UnityEngine.Object.DestroyImmediate(endGo);
                UnityEngine.Object.DestroyImmediate(sourceFrameGo);
            }
        }

        [Test]
        public void Present_HandDrag_AppliesPerCalloutTuningWithoutChangingHandTargets()
        {
            var bridge = new TutorialUiBridge(_fake);
            var startGo = new GameObject("start", typeof(RectTransform));
            var endGo = new GameObject("end", typeof(RectTransform));
            var sourceFrameGo = new GameObject("source frame", typeof(RectTransform));
            try
            {
                RectTransform start = startGo.GetComponent<RectTransform>();
                RectTransform end = endGo.GetComponent<RectTransform>();
                RectTransform sourceFrame = sourceFrameGo.GetComponent<RectTransform>();
                var drag = new TutorialDragPresentationTarget(start, end, sourceFrame);
                var group = new TutorialPresentationTargetGroup(drag, new object[] { sourceFrame, end });
                var args = new Dictionary<string, string>
                {
                    ["callout.1.padding.x"] = "40",
                    ["callout.1.padding.y"] = "30",
                    ["callout.1.offset.x"] = "0",
                    ["callout.1.offset.y"] = "10",
                    ["hand.0.offset.x"] = "3",
                    ["hand.0.offset.y"] = "4",
                    ["hand.1.offset.x"] = "0",
                    ["hand.1.offset.y"] = "10",
                };

                IDisposable lease = bridge.Present(TutorialPresentationKeys.HandDrag, group, args);

                Assert.That(lease, Is.Not.Null);
                var callout = _fake.GetUI<CallOutCanvas>();
                var settings = GetPrivateField<List<TutorialCalloutSettings>>(callout, "_v2Settings");
                Assert.That(settings[0].Offset, Is.EqualTo(Vector2.zero));
                Assert.That(settings[0].Padding, Is.EqualTo(Vector2.zero));
                Assert.That(settings[1].Offset, Is.EqualTo(new Vector2(0f, 10f)));
                Assert.That(settings[1].Padding, Is.EqualTo(new Vector2(40f, 30f)));

                var hand = _fake.GetUI<TutorialActionsCanvas>();
                Assert.That(GetPrivateField<RectTransform>(hand, "_v2DragStart"), Is.SameAs(start));
                Assert.That(GetPrivateField<RectTransform>(hand, "_v2DragEnd"), Is.SameAs(end));
                Assert.That(GetPrivateField<Vector2>(hand, "_v2DragStartOffset"),
                    Is.EqualTo(new Vector2(3f, 4f)));
                Assert.That(GetPrivateField<Vector2>(hand, "_v2DragEndOffset"),
                    Is.EqualTo(new Vector2(0f, 10f)));
                lease.Dispose();
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(startGo);
                UnityEngine.Object.DestroyImmediate(endGo);
                UnityEngine.Object.DestroyImmediate(sourceFrameGo);
            }
        }

        [Test]
        public void Present_HandDrag_WithWorldHighlight_ShowsRectangleAndLeaseOwnsCleanup()
        {
            var display = new FakeWorldDisplay();
            var bridge = new TutorialUiBridge(_fake, display);
            var startGo = new GameObject("start", typeof(RectTransform));
            var endGo = new GameObject("end", typeof(RectTransform));
            var sourceFrameGo = new GameObject("source frame", typeof(RectTransform));
            var highlight = new TutorialWorldHighlightTarget(new Vector3(4f, 3f), 2, 2);
            try
            {
                var drag = (TutorialDragPresentationTarget)Activator.CreateInstance(
                    typeof(TutorialDragPresentationTarget),
                    startGo.GetComponent<RectTransform>(),
                    endGo.GetComponent<RectTransform>(),
                    sourceFrameGo.GetComponent<RectTransform>(),
                    highlight);

                IDisposable lease = bridge.Present(TutorialPresentationKeys.HandDrag,
                    drag, new Dictionary<string, string>());

                Assert.That(lease, Is.Not.Null);
                Assert.That(display.ShowCount, Is.EqualTo(1));
                Assert.That(display.LastTarget, Is.SameAs(highlight));
                Assert.That(display.HideCount, Is.Zero);

                lease.Dispose();

                Assert.That(display.HideCount, Is.EqualTo(1));
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(startGo);
                UnityEngine.Object.DestroyImmediate(endGo);
                UnityEngine.Object.DestroyImmediate(sourceFrameGo);
            }
        }

        [Test]
        public void Present_TargetRequired_GroupPointsAtFirstAndHighlightsAll()
        {
            var bridge = new TutorialUiBridge(_fake);
            var firstGo = new GameObject("first", typeof(RectTransform));
            var secondGo = new GameObject("second", typeof(RectTransform));
            var thirdGo = new GameObject("third", typeof(RectTransform));
            try
            {
                RectTransform first = firstGo.GetComponent<RectTransform>();
                RectTransform second = secondGo.GetComponent<RectTransform>();
                RectTransform third = thirdGo.GetComponent<RectTransform>();
                var group = new TutorialPresentationTargetGroup(new object[] { first, second, third });

                IDisposable lease = bridge.Present(TutorialPresentationKeys.TargetRequired,
                    group, new Dictionary<string, string>());

                Assert.That(lease, Is.Not.Null);
                var hand = _fake.GetUI<TutorialActionsCanvas>();
                var callout = _fake.GetUI<CallOutCanvas>();
                Assert.That(GetPrivateField<RectTransform>(hand, "_v2PointTarget"), Is.SameAs(first));
                Assert.That(GetPrivateField<List<RectTransform>>(callout, "_v2Targets"),
                    Is.EqualTo(new[] { first, second, third }));
                Assert.That(GetPrivateField<List<RectTransform>>(callout, "_runtimeFrames").Count, Is.EqualTo(3));
                lease.Dispose();
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(firstGo);
                UnityEngine.Object.DestroyImmediate(secondGo);
                UnityEngine.Object.DestroyImmediate(thirdGo);
            }
        }

        [Test]
        public void ShowTargets_AppliesIndependentPaddingAndVisualOffset()
        {
            var canvasGo = new GameObject("CalloutCanvas", typeof(RectTransform), typeof(CallOutCanvas));
            var templateGo = new GameObject("CalloutTemplate", typeof(RectTransform), typeof(Image));
            var firstGo = new GameObject("first", typeof(RectTransform));
            var secondGo = new GameObject("second", typeof(RectTransform));
            try
            {
                var canvas = canvasGo.GetComponent<CallOutCanvas>();
                canvasGo.transform.localScale = new Vector3(2f, 2f, 1f);
                templateGo.transform.SetParent(canvasGo.transform, false);
                templateGo.SetActive(false);
                FakeUIService.SetPrivateField(canvas, "anims", new UIAnim[0]);
                FakeUIService.SetPrivateField(canvas, "canvasComponent", new UICanvasComponent[0]);
                FakeUIService.SetPrivateField(canvas, "calloutTemplate", templateGo.GetComponent<RectTransform>());

                RectTransform first = firstGo.GetComponent<RectTransform>();
                RectTransform second = secondGo.GetComponent<RectTransform>();
                first.sizeDelta = new Vector2(100f, 80f);
                second.sizeDelta = new Vector2(120f, 90f);
                first.position = new Vector3(20f, 30f, 0f);
                second.position = new Vector3(200f, 300f, 0f);

                Type settingsType = typeof(CallOutCanvas).Assembly.GetType("Hung.UI.TutorialCalloutSettings");
                Assert.That(settingsType, Is.Not.Null, "Per-callout settings type must exist.");
                Type listType = typeof(List<>).MakeGenericType(settingsType);
                var settings = (System.Collections.IList)Activator.CreateInstance(listType);
                settings.Add(Activator.CreateInstance(settingsType));
                settings.Add(Activator.CreateInstance(settingsType,
                    new object[] { new Vector2(7f, 11f), new Vector2(40f, 30f) }));
                var overload = typeof(CallOutCanvas).GetMethod("ShowTargets",
                    new[] { typeof(IReadOnlyList<RectTransform>), typeof(IReadOnlyList<>).MakeGenericType(settingsType) });
                Assert.That(overload, Is.Not.Null, "Ordered settings overload must exist.");

                bool shown = (bool)overload.Invoke(canvas, new object[]
                {
                    new[] { first, second }, settings
                });
                Assert.That(shown, Is.True);
                typeof(CallOutCanvas).GetMethod("LateUpdate",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(canvas, null);

                var frames = GetPrivateField<List<RectTransform>>(canvas, "_runtimeFrames");
                Assert.That((Vector2)frames[0].position, Is.EqualTo((Vector2)first.position));
                Assert.That(frames[0].sizeDelta, Is.EqualTo(first.rect.size));
                Assert.That((Vector2)frames[1].position,
                    Is.EqualTo((Vector2)second.position + new Vector2(14f, 22f)));
                Assert.That(frames[1].sizeDelta,
                    Is.EqualTo(second.rect.size + new Vector2(40f, 30f)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
                UnityEngine.Object.DestroyImmediate(firstGo);
                UnityEngine.Object.DestroyImmediate(secondGo);
            }
        }

        [Test]
        public void Callout_DestroyedMember_HidesEveryRuntimeFrame()
        {
            var canvasGo = new GameObject("CalloutCanvas", typeof(RectTransform), typeof(CallOutCanvas));
            var templateGo = new GameObject("CalloutTemplate", typeof(RectTransform), typeof(Image));
            var firstGo = new GameObject("first", typeof(RectTransform));
            var secondGo = new GameObject("second", typeof(RectTransform));
            var thirdGo = new GameObject("third", typeof(RectTransform));
            try
            {
                var canvas = canvasGo.GetComponent<CallOutCanvas>();
                templateGo.transform.SetParent(canvasGo.transform, false);
                templateGo.SetActive(false);
                FakeUIService.SetPrivateField(canvas, "anims", new UIAnim[0]);
                FakeUIService.SetPrivateField(canvas, "canvasComponent", new UICanvasComponent[0]);
                FakeUIService.SetPrivateField(canvas, "calloutTemplate", templateGo.GetComponent<RectTransform>());
                canvas.ShowTargets(new[] { firstGo.GetComponent<RectTransform>(), secondGo.GetComponent<RectTransform>(), thirdGo.GetComponent<RectTransform>() });
                typeof(CallOutCanvas).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(canvas, null);
                var frames = GetPrivateField<List<RectTransform>>(canvas, "_runtimeFrames");
                Assert.That(frames.Count, Is.EqualTo(3));
                Assert.That(frames.TrueForAll(frame => frame.gameObject.activeSelf), Is.True);

                UnityEngine.Object.DestroyImmediate(secondGo);
                typeof(CallOutCanvas).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(canvas, null);
                Assert.That(frames.TrueForAll(frame => !frame.gameObject.activeSelf), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
                UnityEngine.Object.DestroyImmediate(firstGo);
                if (secondGo != null) UnityEngine.Object.DestroyImmediate(secondGo);
                UnityEngine.Object.DestroyImmediate(thirdGo);
            }
        }

        [Test]
        public void Present_RepeatedCanvasFailure_IsBoundedAndTerminal()
        {
            _fake.AlwaysReturnNull = true;
            float now = 0f;
            var bridge = new TutorialUiBridge(_fake, realtimeProvider: () => now);
            var targetGo = new GameObject("target", typeof(RectTransform));
            var target = targetGo.GetComponent<RectTransform>();
            try
            {
                Assert.IsNull(bridge.Present(
                    TutorialPresentationKeys.TargetGuide, target,
                    new Dictionary<string, string>()));
                now = 0.5f;
                Assert.IsNull(bridge.Present(
                    TutorialPresentationKeys.TargetGuide, target,
                    new Dictionary<string, string>()));
                now = 1f;

                var exception = Assert.Throws<InvalidOperationException>(() => bridge.Present(
                    TutorialPresentationKeys.TargetGuide, target,
                    new Dictionary<string, string>()));

                Assert.That(_fake.AddressableRequestCount, Is.EqualTo(3));
                Assert.That(exception.Message, Does.Contain("UI/UI.TutorialActionsCanvas.prefab"));
                Assert.That(exception.Message, Does.Contain("3 attempts"));
                Assert.That(exception.Message, Does.Contain(nameof(global::Hung.UI.UIAcquireFailure.LoadFailed)));
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(targetGo);
            }
        }

        [Test]
        public void Present_UnknownKey_Throws()
        {
            var bridge = new TutorialUiBridge(_fake);
            try
            {
                Assert.Throws<InvalidOperationException>(() =>
                    bridge.Present("not.a.real.key", null, new Dictionary<string, string>()));
            }
            finally { bridge.Dispose(); }
        }

        [Test]
        public void Dispose_HidesViewsAndRestoresTimeScale()
        {
            var bridge = new TutorialUiBridge(_fake);
            var targetGo = new GameObject("target", typeof(RectTransform));
            var target = targetGo.GetComponent<RectTransform>();
            try
            {
                float before = Time.timeScale;
                bridge.Present(TutorialPresentationKeys.TargetGuide, target, new Dictionary<string, string>());
                bridge.Acquire(TutorialInteractionPolicy.PauseWorld, Array.Empty<object>());
                Assert.AreEqual(0f, Time.timeScale);

                bridge.Dispose();

                Assert.AreEqual(before, Time.timeScale);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(targetGo);
            }
        }

        [Test]
        public void Acquire_NonRectTransformTarget_ThrowsBeforeChangingUiState()
        {
            var bridge = new TutorialUiBridge(_fake);
            try
            {
                Assert.Throws<InvalidOperationException>(() =>
                    bridge.Acquire(TutorialInteractionPolicy.RestrictTargets, new List<object> { "not a rect transform" }));
            }
            finally { bridge.Dispose(); }
        }

        [Test]
        public void HandDrag_BundleShowsDragAndExpandsAllowedTargets()
        {
            var bridge = new TutorialUiBridge(_fake);
            var startGo = new GameObject("start", typeof(RectTransform));
            var endGo = new GameObject("end", typeof(RectTransform));
            try
            {
                var bundle = new TutorialDragPresentationTarget(
                    startGo.GetComponent<RectTransform>(), endGo.GetComponent<RectTransform>());
                var presentation = bridge.Present(TutorialPresentationKeys.HandDrag, bundle, new Dictionary<string, string>());
                var interaction = bridge.Acquire(TutorialInteractionPolicy.RestrictTargets, new List<object> { bundle });

                Assert.IsNotNull(presentation);
                Assert.IsNotNull(interaction);
                interaction.Dispose();
                presentation.Dispose();
            }
            finally
            {
                bridge.Dispose();
                UnityEngine.Object.DestroyImmediate(startGo);
                UnityEngine.Object.DestroyImmediate(endGo);
            }
        }

        [Test]
        public void Acquire_PauseWorldStacked_RestoresOnlyAfterLastDisposed()
        {
            var bridge = new TutorialUiBridge(_fake);
            try
            {
                float before = Time.timeScale;
                var lease1 = bridge.Acquire(TutorialInteractionPolicy.PauseWorld, Array.Empty<object>());
                var lease2 = bridge.Acquire(TutorialInteractionPolicy.PauseWorld, Array.Empty<object>());
                Assert.AreEqual(0f, Time.timeScale);

                lease1.Dispose();
                Assert.AreEqual(0f, Time.timeScale, "must stay paused while any PauseWorld lease is live");

                lease2.Dispose();
                Assert.AreEqual(before, Time.timeScale);
            }
            finally { bridge.Dispose(); }
        }
    }
}

