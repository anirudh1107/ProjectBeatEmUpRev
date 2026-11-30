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

            Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
            Ray left = camera.ViewportPointToRay(new Vector3(0f, 0.5f, 0f));
            Ray right = camera.ViewportPointToRay(new Vector3(1f, 0.5f, 0f));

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
