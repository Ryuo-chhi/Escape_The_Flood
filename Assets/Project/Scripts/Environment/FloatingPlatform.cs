using UnityEngine;
using EscapeTheFlood.Water;

namespace EscapeTheFlood.Environment
{
    /// <summary>
    /// FloatingPlatform: Dynamic Zone 2 platform that rests at minY until floodwater reaches it,
    /// then smoothly floats upward with WaterBody.CurrentWaterY up to maxY with gentle wave bobbing.
    /// Automatically lifts a standing CharacterController so the platform never clips through the player.
    /// </summary>
    [DisallowMultipleComponent]
    public class FloatingPlatform : MonoBehaviour
    {
        [Header("Water Tracking")]
        [Tooltip("Optional reference to WaterBody. Auto-resolved from WaterBody.Instance if empty.")]
        [SerializeField] private WaterBody waterBody;

        [Tooltip("Minimum world Y resting height (when water is below this level).")]
        [SerializeField] private float minY = 8.4f;

        [Tooltip("Maximum world Y ceiling height so the platform never pushes through the floor above.")]
        [SerializeField] private float maxY = 14.8f;

        [Tooltip("Vertical offset relative to WaterBody.CurrentWaterY while floating.")]
        [SerializeField] private float surfaceOffset = -0.1f;

        [Tooltip("How fast the platform follows the rising water surface.")]
        [SerializeField] private float followSpeed = 3.5f;

        [Header("Wave Bobbing")]
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 1.8f;

        private float phaseOffset;
        private CharacterController ridingPlayer;

        public void ConfigureBounds(float floorMinY, float ceilingMaxY)
        {
            minY = floorMinY;
            maxY = Mathf.Max(floorMinY + 0.5f, ceilingMaxY);
        }

        private void Awake()
        {
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            EnsureTopTrigger();
        }

        private void Start()
        {
            if (waterBody == null)
            {
                waterBody = WaterBody.Instance != null ? WaterBody.Instance : FindFirstObjectByType<WaterBody>();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (waterBody == null)
            {
                waterBody = WaterBody.Instance;
                if (waterBody == null) return;
            }

            float waterTargetY = waterBody.CurrentWaterY + surfaceOffset;
            bool isFloating = waterTargetY > minY + 0.02f;

            float clampedTargetY = Mathf.Clamp(waterTargetY, minY, maxY);
            if (isFloating && bobAmplitude > 0f)
            {
                clampedTargetY += Mathf.Sin(Time.time * bobFrequency + phaseOffset) * bobAmplitude;
                clampedTargetY = Mathf.Clamp(clampedTargetY, minY, maxY);
            }

            Vector3 pos = transform.position;
            float newY = Mathf.MoveTowards(pos.y, clampedTargetY, followSpeed * Time.deltaTime);
            float deltaY = newY - pos.y;

            if (Mathf.Abs(deltaY) > 0.00001f)
            {
                pos.y = newY;
                transform.position = pos;

                // Gently lift a riding CharacterController when rising so the platform stays solid underfoot
                if (deltaY > 0f && ridingPlayer != null && ridingPlayer.enabled)
                {
                    ridingPlayer.Move(new Vector3(0f, deltaY, 0f));
                }
            }
        }

        private void EnsureTopTrigger()
        {
            Transform existing = transform.Find("RiderDetector");
            if (existing != null) return;

            GameObject triggerObj = new GameObject("RiderDetector");
            triggerObj.transform.SetParent(transform, false);
            triggerObj.transform.localPosition = new Vector3(0f, 0.7f, 0f);

            BoxCollider trigger = triggerObj.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.05f, 1.2f, 1.05f);

            FloatingPlatformRiderRelay relay = triggerObj.AddComponent<FloatingPlatformRiderRelay>();
            relay.Owner = this;
        }

        internal void NotifyRiderEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                ridingPlayer = other.GetComponent<CharacterController>();
            }
        }

        internal void NotifyRiderExit(Collider other)
        {
            if (other.CompareTag("Player") && ridingPlayer != null && other.gameObject == ridingPlayer.gameObject)
            {
                ridingPlayer = null;
            }
        }
    }

    internal class FloatingPlatformRiderRelay : MonoBehaviour
    {
        public FloatingPlatform Owner;

        private void OnTriggerEnter(Collider other) => Owner?.NotifyRiderEnter(other);
        private void OnTriggerExit(Collider other) => Owner?.NotifyRiderExit(other);
    }
}
