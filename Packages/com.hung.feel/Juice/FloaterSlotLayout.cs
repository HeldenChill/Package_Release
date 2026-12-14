using UnityEngine;

namespace Hung.Feel.Juice
{
    /// <summary>
    /// Stateless floater placement geometry, shared by the damage-text cluster and the stat
    /// floater/preview columns.
    ///
    /// Shared by DamageNumberMerge and any column of floaters so both paths compute positions from one place. Holds
    /// no state and knows nothing about what it is positioning — callers own their own config structs
    /// and pass the values in.
    /// </summary>
    public static class FloaterSlotLayout
    {
        /// <summary>
        /// World anchor for a target's floaters. X/Y are offset from the target; Z is taken from the
        /// offset outright so every floater sits on one fixed plane regardless of target depth.
        /// </summary>
        public static Vector3 GetAnchor(GameObject target, Vector3 anchorOffset)
        {
            return GetAnchor(target.transform.position, anchorOffset);
        }

        /// <summary>
        /// World anchor from an already-resolved visual centre, such as a multi-cell footprint.
        /// </summary>
        public static Vector3 GetAnchor(Vector3 targetPosition, Vector3 anchorOffset)
        {
            return new Vector3(
                targetPosition.x + anchorOffset.x,
                targetPosition.y + anchorOffset.y,
                anchorOffset.z);
        }

        public static Vector3 GetSplitLeft(Vector3 anchor, float horizontalOffset, float verticalBump)
        {
            return anchor + new Vector3(-horizontalOffset, verticalBump, 0f);
        }

        public static Vector3 GetSplitRight(Vector3 anchor, float horizontalOffset, float verticalBump)
        {
            return anchor + new Vector3(horizontalOffset, verticalBump, 0f);
        }

        /// <summary>
        /// Damage-text fan slots 3 and 4. NOTE the overflow: any index past 1 collapses onto slot 4.
        /// Damage text never reaches that (4 elements in practice), but it is why stat floaters use
        /// GetColumnSlot instead — five tracked stats would stack two labels on one point.
        /// </summary>
        public static Vector3 GetFanSlot(Vector3 anchor, int fanIndex, Vector3 slot3Offset, Vector3 slot4Offset)
        {
            switch (fanIndex)
            {
                case 0: return anchor + slot3Offset;
                case 1: return anchor + slot4Offset;
                default: return anchor + slot4Offset;
            }
        }

        /// <summary>
        /// Vertical column slot. Unlike GetFanSlot this has NO overflow case — slot N is always
        /// distinct from slot N-1 — so an arbitrary number of simultaneous rows never collide.
        /// Stat floaters use this because all five tracked stats can change in a single placement,
        /// which overruns the 4-slot damage fan.
        /// </summary>
        public static Vector3 GetColumnSlot(Vector3 anchor, int slotIndex, float rowHeight)
        {
            return anchor + new Vector3(0f, slotIndex * rowHeight, 0f);
        }
    }
}
