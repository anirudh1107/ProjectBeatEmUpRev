using UnityEngine;

namespace Core
{
    /// <summary>Helpers for working out what part of the stage the camera can see.</summary>
    public static class CameraViewUtility
    {
        /// <summary>
        /// Gets the world X range the camera sees at depth <paramref name="z"/>, measured at the vertical
        /// middle of the screen. Returns false if the camera can't see that depth.
        /// </summary>
        public static bool TryGetVisibleXRange(Camera camera, float z, out float minX, out float maxX)
        {
            minX = 0f;
            maxX = 0f;

            if (camera == null)
            {
                return false;
            }

            GetEdgeRays(camera, out Ray left, out Ray right);
            return TryGetXRange(left, right, z, out minX, out maxX);
        }

        /// <summary>The rays through the left and right screen edges, at the vertical middle of the screen.</summary>
        public static void GetEdgeRays(Camera camera, out Ray left, out Ray right)
        {
            left = camera.ViewportPointToRay(new Vector3(0f, 0.5f, 0f));
            right = camera.ViewportPointToRay(new Vector3(1f, 0.5f, 0f));
        }

        /// <summary>Intersects two edge rays with the plane at depth <paramref name="z"/> to get the visible X range.</summary>
        public static bool TryGetXRange(Ray left, Ray right, float z, out float minX, out float maxX)
        {
            minX = 0f;
            maxX = 0f;

            Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
            if (!plane.Raycast(left, out float leftDistance) || !plane.Raycast(right, out float rightDistance))
            {
                return false;
            }

            minX = left.GetPoint(leftDistance).x;
            maxX = right.GetPoint(rightDistance).x;
            return true;
        }
    }
}
