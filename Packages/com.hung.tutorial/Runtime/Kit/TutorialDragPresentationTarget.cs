using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hung.Tutorial.Kit
{
    public class TutorialWorldHighlightStyle
    {
        public static TutorialWorldHighlightStyle Default { get; } =
            new TutorialWorldHighlightStyle(new Vector2Int(2, 2), "UI", 1000);

        public Vector2Int Size { get; }
        public string SortingLayer { get; }
        public int SortingOrder { get; }

        public TutorialWorldHighlightStyle(Vector2Int size, string sortingLayer, int sortingOrder)
        {
            Size = new Vector2Int(Mathf.Max(1, size.x), Mathf.Max(1, size.y));
            SortingLayer = sortingLayer;
            SortingOrder = sortingOrder;
        }
    }

    public class TutorialWorldHighlightTarget
    {
        public Vector3 Center { get; }
        public int Width { get; }
        public int Height { get; }
        public Vector2 CellSize { get; }
        public Vector3 DisplayCenter => Center + new Vector3(
            (Width - 1) * CellSize.x * 0.5f,
            (Height - 1) * CellSize.y * 0.5f,
            0f);
        public Vector2 WorldSize => new Vector2(Width * CellSize.x, Height * CellSize.y);

        public TutorialWorldHighlightTarget(Vector3 center, int width, int height)
            : this(center, width, height, Vector2.one)
        {
        }

        public TutorialWorldHighlightTarget(Vector3 center, int width, int height, Vector2 cellSize)
        {
            Center = center;
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
            CellSize = new Vector2(Mathf.Max(0.0001f, cellSize.x), Mathf.Max(0.0001f, cellSize.y));
        }
    }

    public class TutorialWorldPlacementGuideTarget
    {
        public Transform Source { get; }
        public TutorialWorldHighlightTarget Highlight { get; }
        public Vector3 Destination => Highlight.DisplayCenter;

        public TutorialWorldPlacementGuideTarget(
            Transform source,
            TutorialWorldHighlightTarget highlight)
        {
            Source = source;
            Highlight = highlight;
        }
    }

    public class TutorialDragPresentationTarget
    {
        public RectTransform Start { get; }
        public RectTransform End { get; }

        /// <summary>
        /// The UGUI frame to highlight, when it differs from <see cref="Start"/>. The hand tracks the
        /// pet itself (Start), but the callout should frame the trader SLOT holding it. Null falls back
        /// to Start.
        /// </summary>
        public RectTransform HighlightFrame { get; }

        public TutorialWorldHighlightTarget WorldHighlight { get; }

        public IReadOnlyList<RectTransform> AllowedTargets { get; }

        /// <summary>Optional pet icon the drag hand "carries" (faded, trailing). Null shows none.</summary>
        public Sprite GhostSprite { get; }

        public TutorialDragPresentationTarget(
            RectTransform start,
            RectTransform end,
            RectTransform highlightFrame = null,
            TutorialWorldHighlightTarget worldHighlight = null,
            Sprite ghostSprite = null)
        {
            GhostSprite = ghostSprite;
            Start = start;
            End = end;
            HighlightFrame = highlightFrame != null ? highlightFrame : start;
            WorldHighlight = worldHighlight;
            AllowedTargets = Array.FindAll(new[] { HighlightFrame, end }, target => target != null);
        }
    }
}
