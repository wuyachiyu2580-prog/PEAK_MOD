using System;
using UnityEngine;

namespace WhereIsThing
{
    internal static class SkyDirectionProjection
    {
        internal static Vector3 Project(Vector3 cameraDirection, float verticalFieldOfView, float aspect)
        {
            float depth = Math.Abs(cameraDirection.z) < 0.0001f
                ? (cameraDirection.z < 0f ? -0.0001f : 0.0001f)
                : cameraDirection.z;
            float halfHeight = (float)Math.Tan(verticalFieldOfView * Math.PI / 360.0);
            float halfWidth = halfHeight * aspect;
            return new Vector3(
                0.5f + cameraDirection.x / depth / (2f * halfWidth),
                0.5f + cameraDirection.y / depth / (2f * halfHeight),
                0f);
        }
    }
}
