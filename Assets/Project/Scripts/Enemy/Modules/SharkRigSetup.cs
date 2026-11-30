using UnityEngine;
using EscapeTheFlood.Water;

namespace EscapeTheFlood.Enemy
{
    /// <summary>
    /// Resolves and initializes the shark's transform hierarchy, rigidbodies, collider fit,
    /// tail-wave component, renderer visibility cache, and body dimensions.
    /// </summary>
    public class SharkRigSetup
    {
        public Transform MoveTransform { get; private set; }
        public Transform SharkModel { get; private set; }
        public Rigidbody RootRigidbody { get; private set; }
        public Renderer SharkRenderer { get; private set; }
        public SharkTailWave TailWave { get; private set; }
        public Quaternion InitialModelLocalRotation { get; private set; }
        public bool HasModelOffset { get; private set; }
        public float BodyLength { get; private set; } = 1.8f;
        public float BodyHalfHeight { get; private set; } = 0.5f;

        private Renderer[] cachedRenderers;

        /// <summary>
        /// Sets up root/model hierarchy, detaches from any WaterBody parent, re-centers root,
        /// fits trigger collider, locates/creates SharkTailWave, and configures kinematic rigidbodies.
        /// </summary>
        public void InitializeHierarchy(
            Component owner,
            Transform assignedModel,
            Renderer assignedRenderer,
            SharkTailWave assignedTailWave)
        {
            Transform self = owner.transform;

            // 1. Determine moving transform (Root vs Child Model)
            if (self.parent != null && (self.parent.name.Contains("Shark") || self.parent.name.Contains("Root")))
            {
                MoveTransform = self.parent;
                SharkModel = self;
            }
            else
            {
                MoveTransform = self;
                SharkModel = assignedModel;
                if (SharkModel == null && self.childCount > 0)
                {
                    SharkModel = self.GetChild(0);
                }
            }

            // 2. Unparent from water if accidentally parented under water
            if (MoveTransform.parent != null && MoveTransform.GetComponentInParent<WaterBody>() != null)
            {
                Debug.LogWarning("[SharkAI] Shark was parented under WaterBody! Unparenting to prevent inheriting water scale and position.", owner);
                MoveTransform.SetParent(null);
            }

            // 2b. Re-center root onto offset child model so AI measures from the visible mesh
            if (SharkModel != null && SharkModel != MoveTransform && SharkModel.localPosition.sqrMagnitude > 0.0001f)
            {
                Vector3 modelWorldPos = SharkModel.position;
                MoveTransform.position = modelWorldPos;
                SharkModel.localPosition = Vector3.zero;
                Debug.Log($"[SharkAI] Model was offset from its AI root; re-centered root on the model at {modelWorldPos}.", owner);
            }

            // 2c. Fit the model's trigger collider to the actual mesh size
            if (SharkModel != null)
            {
                BoxCollider modelCollider = SharkModel.GetComponent<BoxCollider>();
                MeshFilter modelMesh = SharkModel.GetComponent<MeshFilter>();
                if (modelCollider != null && modelMesh != null && modelMesh.sharedMesh != null)
                {
                    modelCollider.center = modelMesh.sharedMesh.bounds.center;
                    modelCollider.size = modelMesh.sharedMesh.bounds.size;
                }
            }

            // 3. Preserve child model local rotation offset (e.g. Y = 90 when model faces +X)
            if (SharkModel != null && SharkModel != MoveTransform)
            {
                InitialModelLocalRotation = SharkModel.localRotation;
                HasModelOffset = true;
            }
            else
            {
                InitialModelLocalRotation = Quaternion.identity;
                HasModelOffset = false;
            }

            // 4. Locate or auto-attach SharkTailWave
            TailWave = ResolveOrAttachTailWave(owner, assignedTailWave);

            // 5. Locate Renderer
            SharkRenderer = assignedRenderer != null ? assignedRenderer : owner.GetComponentInChildren<Renderer>();

            // 6. Ensure kinematic Rigidbodies on root and children for trigger queries without gravity
            RootRigidbody = MoveTransform.GetComponent<Rigidbody>();
            if (RootRigidbody == null)
            {
                RootRigidbody = MoveTransform.gameObject.AddComponent<Rigidbody>();
            }
            ConfigureKinematicRigidbody(RootRigidbody);

            foreach (Rigidbody rb in MoveTransform.GetComponentsInChildren<Rigidbody>())
            {
                ConfigureKinematicRigidbody(rb);
            }
        }

        /// <summary>
        /// Ensures the shark is not parented under the specified WaterBody.
        /// </summary>
        public void EnsureDetachedFromWater(Component owner, WaterBody waterBody)
        {
            if (MoveTransform != null && MoveTransform.parent != null && waterBody != null && MoveTransform.IsChildOf(waterBody.transform))
            {
                Debug.LogWarning("[SharkAI] Shark was parented under WaterBody! Unparenting to prevent inheriting water scale and position.", owner);
                MoveTransform.SetParent(null);
            }
        }

        /// <summary>
        /// Computes body length and half-height from renderer/collider bounds and caches child renderers.
        /// </summary>
        public void CacheRenderersAndCalculateDimensions(Component owner, float minTurnRadiusMultiplier)
        {
            float length = 0f;
            if (SharkRenderer != null)
            {
                Vector3 size = SharkRenderer.bounds.size;
                length = Mathf.Max(size.x, size.z);
                BodyHalfHeight = Mathf.Max(0.2f, size.y * 0.5f);
            }

            if (length <= 0.1f)
            {
                BoxCollider box = owner.GetComponentInChildren<BoxCollider>();
                if (box != null)
                {
                    Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
                    length = Mathf.Max(size.x, size.z);
                }
            }

            BodyLength = (length > 0.1f) ? length : 1.8f;

            float minTurnRadius = BodyLength * Mathf.Max(minTurnRadiusMultiplier, 0.2f);
            Debug.Log($"[SharkAI] Body Length: {BodyLength:F2}m | Initial Min Turn Radius: {minTurnRadius:F2}m", owner);

            if (MoveTransform != null)
            {
                cachedRenderers = MoveTransform.GetComponentsInChildren<Renderer>(true);
            }
        }

        /// <summary>
        /// Enables or disables all cached renderers on the shark hierarchy.
        /// </summary>
        public void SetVisible(bool visible)
        {
            if (cachedRenderers == null) return;
            foreach (Renderer r in cachedRenderers)
            {
                if (r != null) r.enabled = visible;
            }
        }

        private SharkTailWave ResolveOrAttachTailWave(Component owner, SharkTailWave assignedTailWave)
        {
            SharkTailWave resolved = assignedTailWave;
            if (resolved == null) resolved = owner.GetComponent<SharkTailWave>();
            if (resolved == null) resolved = owner.GetComponentInChildren<SharkTailWave>();
            if (resolved == null && MoveTransform != owner.transform)
            {
                resolved = MoveTransform.GetComponentInChildren<SharkTailWave>();
            }

            if (resolved == null)
            {
                MeshFilter mf = owner.GetComponent<MeshFilter>() ?? owner.GetComponentInChildren<MeshFilter>();
                if (mf == null && MoveTransform != null)
                {
                    mf = MoveTransform.GetComponentInChildren<MeshFilter>();
                }

                if (mf != null)
                {
                    resolved = mf.gameObject.AddComponent<SharkTailWave>();
                    resolved.headAtPositiveEnd = false;
                    Debug.Log($"[SharkAI] Auto-added SharkTailWave to '{mf.gameObject.name}'.", owner);
                }
            }

            return resolved;
        }

        private static void ConfigureKinematicRigidbody(Rigidbody rb)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }
}
