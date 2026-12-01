using UnityEngine;

namespace Core
{
    /// <summary>
    /// The edges of the gameplay screen, used to keep knocked-back enemies in view. Put it on the main camera.
    /// The view is read once per frame; <see cref="Freeze"/> keeps the last gameplay view while a cinematic camera
    /// (like the kill cam) takes over the screen.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ScreenBounds : MonoBehaviour
    {
        /// <summary>The active screen bounds of the scene, or null if there are none.</summary>
        public static ScreenBounds Current { get; private set; }

        public bool IsFrozen { get; private set; }

        private Camera viewCamera;
        private Ray leftEdge;
        private Ray rightEdge;
        private int cachedFrame = -1;

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Gets the visible X range at depth <paramref name="z"/>. Returns false if it can't be worked out.</summary>
        public bool TryGetXRange(float z, out float minX, out float maxX)
        {
            Refresh();
            return CameraViewUtility.TryGetXRange(leftEdge, rightEdge, z, out minX, out maxX);
        }

        /// <summary>Keeps the current view as the screen until <see cref="Unfreeze"/>.</summary>
        public void Freeze()
        {
            Refresh();
            IsFrozen = true;
        }

        public void Unfreeze()
        {
            IsFrozen = false;
        }

        private void Refresh()
        {
            if (IsFrozen || cachedFrame == Time.frameCount || viewCamera == null)
            {
                return;
            }

            CameraViewUtility.GetEdgeRays(viewCamera, out leftEdge, out rightEdge);
            cachedFrame = Time.frameCount;
        }
    }
}
