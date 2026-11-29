using System;
using UnityEngine;

namespace WhereIsThing
{
    internal static class SkyLabelLayout
    {
        internal static bool TryComputeOffsets(Vector3 firstPosition, Vector3 secondPosition, float minimumSeparation,
            out Vector3 firstOffset, out Vector3 secondOffset)
        {
            firstOffset = Vector3.zero;
            secondOffset = Vector3.zero;
            if (minimumSeparation <= 0f)
            {
                return false;
            }

            float deltaX = secondPosition.x - firstPosition.x;
            float deltaY = secondPosition.y - firstPosition.y;
            float distanceSquared = deltaX * deltaX + deltaY * deltaY;
            float minimumSquared = minimumSeparation * minimumSeparation;
            if (distanceSquared >= minimumSquared)
            {
                return false;
            }

            // The visible glyphs are centered in wide text boxes. Radial
            // separation can move labels sideways while their text still
            // overlaps, so resolve collisions on the vertical axis.
            float direction = deltaY < 0f ? -1f : 1f;
            float push = (minimumSeparation - Math.Abs(deltaY)) * 0.5f;
            firstOffset = new Vector3(0f, -direction * push, 0f);
            secondOffset = new Vector3(0f, direction * push, 0f);
            return true;
        }
    }
}
