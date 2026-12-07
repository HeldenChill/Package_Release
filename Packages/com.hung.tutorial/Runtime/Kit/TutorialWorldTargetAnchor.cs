using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hung.Tutorial.Kit
{
    /// <summary>Projects world positions into the UI canvas that tutorial overlays live on.</summary>
    public interface ITutorialWorldProjector
    {
        /// <summary>Canvas rect the anchors parent under; null while the UI is not ready.</summary>
        RectTransform ParentRect { get; }
        Vector2 WorldToUI(Vector3 worldPosition, RectTransform parent);
    }

    /// <summary>
    /// Invisible UI target that follows a world object, a fixed world position, a grid cell or a
    /// grid region. Games supply the projector (<see cref="DefaultProjector"/> or an override) and,
    /// for grid targets, <see cref="TryGetCellWorldPosition"/>.
    /// </summary>
    public class TutorialWorldTargetAnchor : MonoBehaviour
    {
        static readonly Vector2 CenterAnchor = new Vector2(0.5f, 0.5f);

        /// <summary>Projector used when a subclass does not override <see cref="Projector"/>.</summary>
        public static ITutorialWorldProjector DefaultProjector { get; set; }

        RectTransform _rect;
        Vector2Int _cell;
        bool _hasCell;
        Transform _followTarget;
        Func<Vector3> _followCenter;
        Vector3? _fixedWorldPosition;
        Vector2 _projectionOffset;
        readonly List<Vector2Int> _regionOffsets = new List<Vector2Int>();
        readonly List<Vector3> _regionWorldPositions = new List<Vector3>();

        public RectTransform RectTransform => _rect;

        protected virtual ITutorialWorldProjector Projector => DefaultProjector;

        /// <summary>World centre of a grid cell, or null when the cell or grid does not exist.</summary>
        protected virtual Vector3? TryGetCellWorldPosition(Vector2Int cell) => null;

        /// <summary>
        /// Per-node nudge in UI units, added after every projection. Stored on the anchor so a
        /// following target keeps the offset on every LateUpdate re-projection.
        /// </summary>
        public void SetProjectionOffset(Vector2 offset)
        {
            _projectionOffset = offset;
            if (_followTarget != null) ProjectFollowTarget();
        }

        /// <summary>Applies an offset to whichever anchor owns this rect; a plain rect is left untouched.</summary>
        public static void SetProjectionOffset(RectTransform rect, Vector2 offset)
        {
            if (rect == null) return;
            TutorialWorldTargetAnchor anchor = rect.GetComponent<TutorialWorldTargetAnchor>();
            if (anchor != null) anchor.SetProjectionOffset(offset);
        }

        public void Configure(Vector2Int cell)
        {
            _cell = cell;
            _hasCell = true;
            ClearFollow();
            _fixedWorldPosition = null;
            _regionOffsets.Clear();
            EnsureParented();
        }

        public void ConfigureRegion(Vector2Int anchorCell, IReadOnlyList<Vector2Int> footprintOffsets)
        {
            _cell = anchorCell;
            _hasCell = true;
            ClearFollow();
            _fixedWorldPosition = null;
            _regionOffsets.Clear();
            if (footprintOffsets != null)
                for (int i = 0; i < footprintOffsets.Count; i++)
                    _regionOffsets.Add(footprintOffsets[i]);
            if (_regionOffsets.Count == 0)
                _regionOffsets.Add(Vector2Int.zero);
            EnsureParented();
            ProjectConfiguredRegion();
        }

        public static Vector3 CalculateAveragePosition(IReadOnlyList<Vector3> positions)
        {
            if (positions == null || positions.Count == 0)
                throw new ArgumentException("Region positions must not be empty.", nameof(positions));

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < positions.Count; i++)
                sum += positions[i];
            return sum / positions.Count;
        }

        /// <summary>Project a fixed world position into UI space.</summary>
        public void ConfigureWorldPosition(Vector3 worldPosition)
        {
            _fixedWorldPosition = worldPosition;
            _hasCell = false;
            ClearFollow();
            _regionOffsets.Clear();
            EnsureParented();
            ProjectFixedWorldPosition();
        }

        /// <summary>Track a live world object.</summary>
        public void Follow(Transform worldTarget) => Follow(worldTarget, null);

        /// <summary>
        /// Track a live world object whose visual centre is supplied by <paramref name="centerProvider"/>
        /// (e.g. a multi-cell footprint). Falls back to the transform position when the provider
        /// returns the float.MinValue sentinel.
        /// </summary>
        public void Follow(Transform worldTarget, Func<Vector3> centerProvider)
        {
            _fixedWorldPosition = null;
            _hasCell = false;
            _regionOffsets.Clear();
            // Anchors are reused across flows; drop the previous node's offset only on an ACTUAL
            // target change — resolvers re-call Follow every poll tick.
            if (!ReferenceEquals(_followTarget, worldTarget))
                _projectionOffset = Vector2.zero;
            _followTarget = worldTarget;
            _followCenter = centerProvider;
            EnsureParented();
            ProjectFollowTarget();
        }

        void ClearFollow()
        {
            _followTarget = null;
            _followCenter = null;
        }

        void EnsureParented()
        {
            _rect = transform as RectTransform;
            RectTransform parent = Projector?.ParentRect;
            if (_rect == null || parent == null) return;
            if (_rect.parent != parent) _rect.SetParent(parent, false);

            // A stretched rect derives anchoredPosition from sizeDelta; pin anchors to the centre
            // so size and position stay independent.
            if (_rect.anchorMin != CenterAnchor || _rect.anchorMax != CenterAnchor)
            {
                _rect.anchorMin = CenterAnchor;
                _rect.anchorMax = CenterAnchor;
                _rect.pivot = CenterAnchor;
            }
        }

        protected virtual void LateUpdate()
        {
            if (_rect == null || Projector?.ParentRect == null)
                return;

            // Configure/Follow can run before the UI exists; retry parenting every frame.
            EnsureParented();
            // Unity fake-null: a destroyed target still holds a non-null C# reference.
            if (_followTarget == null && !ReferenceEquals(_followTarget, null))
                ClearFollow();

            if (_followTarget != null) { ProjectFollowTarget(); return; }
            if (_fixedWorldPosition.HasValue) { ProjectFixedWorldPosition(); return; }
            if (_regionOffsets.Count > 0) { ProjectConfiguredRegion(); return; }
            if (!_hasCell) return;

            Vector3? cellPosition = TryGetCellWorldPosition(_cell);
            if (!cellPosition.HasValue) return;
            _rect.anchoredPosition = Projector.WorldToUI(cellPosition.Value, Projector.ParentRect)
                + _projectionOffset;
        }

        void ProjectConfiguredRegion()
        {
            RectTransform parent = Projector?.ParentRect;
            if (_rect == null || parent == null || _regionOffsets.Count == 0)
                return;

            _regionWorldPositions.Clear();
            for (int i = 0; i < _regionOffsets.Count; i++)
            {
                Vector3? position = TryGetCellWorldPosition(_cell + _regionOffsets[i]);
                if (!position.HasValue)
                {
                    _regionWorldPositions.Clear();
                    return;
                }
                _regionWorldPositions.Add(position.Value);
            }

            Vector3 center = CalculateAveragePosition(_regionWorldPositions);
            _rect.anchoredPosition = Projector.WorldToUI(center, parent) + _projectionOffset;
        }

        void ProjectFixedWorldPosition()
        {
            RectTransform parent = Projector?.ParentRect;
            if (_rect == null || parent == null || !_fixedWorldPosition.HasValue)
                return;

            _rect.anchoredPosition = Projector.WorldToUI(_fixedWorldPosition.Value, parent) + _projectionOffset;
        }

        static bool IsSentinel(Vector3 p) => p.x <= float.MinValue * 0.5f || p.y <= float.MinValue * 0.5f;

        void ProjectFollowTarget()
        {
            RectTransform parent = Projector?.ParentRect;
            if (_rect == null || _followTarget == null || parent == null)
                return;

            Vector3 worldPosition = _followCenter != null ? _followCenter() : _followTarget.position;

            // A centre provider may return the float.MinValue sentinel (finite, so NaN checks miss
            // it) when its grid is gone; fall back to the transform instead of projecting off-frustum.
            if (IsSentinel(worldPosition))
            {
                worldPosition = _followTarget.position;
                if (IsSentinel(worldPosition)) return;
            }

            _rect.anchoredPosition = Projector.WorldToUI(worldPosition, parent) + _projectionOffset;
        }
    }
}
