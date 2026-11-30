using Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Level
{
    /// <summary>
    /// Keeps the camera inside an encounter while it's active. It swaps the confiner's bounding volume for a
    /// box that only allows camera positions whose view stays within the encounter's X range. The range eases
    /// in from the camera's current position so the view doesn't jump.
    /// </summary>
    public class EncounterCameraLock : MonoBehaviour
    {
        [SerializeField] private CinemachineConfiner3D confiner;

        [Tooltip("Normal camera bounds, restored on unlock. Uses the confiner's current volume if empty.")]
        [SerializeField] private Collider defaultBounds;

        [Tooltip("Depth (Z) at which the visible width is measured: the middle of the walkable floor.")]
        [SerializeField] private float laneDepth = 3.25f;

        [Tooltip("Time over which the locked range eases in, in seconds.")]
        [SerializeField, Min(0f)] private float lockBlendTime = 0.5f;

        public bool IsLocked { get; private set; }

        private BoxCollider lockVolume;
        private float targetMinX;
        private float targetMaxX;
        private float startMinX;
        private float startMaxX;
        private float blendElapsed;

        private void Awake()
        {
            if (confiner != null && defaultBounds == null)
            {
                defaultBounds = confiner.BoundingVolume;
            }
        }

        /// <summary>Limits the camera so the view stays between <paramref name="minX"/> and <paramref name="maxX"/>.</summary>
        public void Lock(float minX, float maxX)
        {
            Camera viewCamera = Camera.main;
            if (confiner == null || defaultBounds == null || viewCamera == null)
            {
                return;
            }

            EnsureVolume();

            float halfView = 8f;
            if (CameraViewUtility.TryGetVisibleXRange(viewCamera, laneDepth, out float viewMin, out float viewMax))
            {
                halfView = (viewMax - viewMin) * 0.5f;
            }

            float cameraOffsetX = viewCamera.transform.position.x - (viewMin + viewMax) * 0.5f;
            targetMinX = minX + halfView + cameraOffsetX;
            targetMaxX = maxX - halfView + cameraOffsetX;
            if (targetMinX > targetMaxX)
            {
                float center = (targetMinX + targetMaxX) * 0.5f;
                targetMinX = center;
                targetMaxX = center;
            }

            float cameraX = viewCamera.transform.position.x;
            startMinX = Mathf.Min(cameraX, targetMinX);
            startMaxX = Mathf.Max(cameraX, targetMaxX);
            blendElapsed = 0f;

            ApplyRange(startMinX, startMaxX);
            confiner.BoundingVolume = lockVolume;
            IsLocked = true;
        }

        public void Unlock()
        {
            if (confiner != null && defaultBounds != null)
            {
                confiner.BoundingVolume = defaultBounds;
            }

            IsLocked = false;
        }

        private void Update()
        {
            if (!IsLocked || blendElapsed >= lockBlendTime)
            {
                return;
            }

            blendElapsed += Time.unscaledDeltaTime;
            float t = lockBlendTime > 0f ? Mathf.Clamp01(blendElapsed / lockBlendTime) : 1f;
            float eased = t * t * (3f - 2f * t);
            ApplyRange(Mathf.Lerp(startMinX, targetMinX, eased), Mathf.Lerp(startMaxX, targetMaxX, eased));
        }

        private void EnsureVolume()
        {
            if (lockVolume != null)
            {
                return;
            }

            GameObject volumeObject = new GameObject("EncounterCameraVolume");
            volumeObject.transform.SetParent(transform, false);
            volumeObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            lockVolume = volumeObject.AddComponent<BoxCollider>();
            lockVolume.isTrigger = true;
        }

        private void ApplyRange(float minX, float maxX)
        {
            Bounds original = defaultBounds.bounds;
            Vector3 center = new Vector3((minX + maxX) * 0.5f, original.center.y, original.center.z);
            Vector3 size = new Vector3(Mathf.Max(maxX - minX, 0.01f), original.size.y, original.size.z);

            lockVolume.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            lockVolume.transform.localScale = Vector3.one;
            lockVolume.center = lockVolume.transform.InverseTransformPoint(center);
            lockVolume.size = size;
        }
    }
}
