using UnityEngine;

namespace EscapeTheFlood.Environment
{
    /// <summary>
    /// CrumblingPlatform: High-tension Zone 3 rafter/plank obstacle.
    /// When the player lands on it, it shakes with a warm warning tint for shakeDuration seconds,
    /// then collapses (disables collider & renderers) for respawnDelay seconds before cleanly resetting
    /// so the player can never get permanently soft-locked.
    /// </summary>
    [DisallowMultipleComponent]
    public class CrumblingPlatform : MonoBehaviour
    {
        private enum State { Idle, Shaking, Collapsed }

        [Header("Timing")]
        [Tooltip("Seconds the plank shakes after the player steps on it before collapsing.")]
        [SerializeField] private float shakeDuration = 1.2f;

        [Tooltip("Seconds the plank remains gone before respawning.")]
        [SerializeField] private float respawnDelay = 3.5f;

        [Header("Visual Feedback")]
        [Tooltip("Maximum horizontal shake offset in world units while warning.")]
        [SerializeField] private float shakeIntensity = 0.08f;

        [Tooltip("Warning tint applied via MaterialPropertyBlock while shaking.")]
        [SerializeField] private Color warningColor = new Color(1.0f, 0.42f, 0.22f, 1f);

        private State state = State.Idle;
        private float timer;
        private Vector3 originalLocalPos;
        private Collider solidCollider;
        private Renderer[] renderers;
        private MaterialPropertyBlock propBlock;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            originalLocalPos = transform.localPosition;
            solidCollider = GetComponent<Collider>();
            renderers = GetComponentsInChildren<Renderer>(true);
            propBlock = new MaterialPropertyBlock();

            EnsureLandingTrigger();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (state == State.Shaking)
            {
                timer -= Time.deltaTime;

                float jitterX = Mathf.Sin(Time.time * 55f) * shakeIntensity;
                float jitterZ = Mathf.Cos(Time.time * 48f) * shakeIntensity;
                transform.localPosition = originalLocalPos + new Vector3(jitterX, 0f, jitterZ);

                if (timer <= 0f)
                {
                    EnterCollapsedState();
                }
            }
            else if (state == State.Collapsed)
            {
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    RestorePlatform();
                }
            }
        }

        internal void TriggerCrumble()
        {
            if (state != State.Idle) return;

            state = State.Shaking;
            timer = shakeDuration;
            ApplyWarningTint(true);
        }

        private void EnterCollapsedState()
        {
            state = State.Collapsed;
            timer = respawnDelay;
            transform.localPosition = originalLocalPos;

            if (solidCollider != null) solidCollider.enabled = false;
            SetRenderersVisible(false);
        }

        private void RestorePlatform()
        {
            state = State.Idle;
            transform.localPosition = originalLocalPos;
            ApplyWarningTint(false);

            if (solidCollider != null) solidCollider.enabled = true;
            SetRenderersVisible(true);
        }

        private void SetRenderersVisible(bool visible)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = visible;
            }
        }

        private void ApplyWarningTint(bool active)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;

                if (active)
                {
                    r.GetPropertyBlock(propBlock);
                    propBlock.SetColor(BaseColorId, warningColor);
                    propBlock.SetColor(ColorId, warningColor);
                    r.SetPropertyBlock(propBlock);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }

        private void EnsureLandingTrigger()
        {
            Transform existing = transform.Find("LandingTrigger");
            if (existing != null) return;

            GameObject triggerObj = new GameObject("LandingTrigger");
            triggerObj.transform.SetParent(transform, false);
            // Keep the trigger 1 m tall above the plank whatever its Y scale (thin planks made it too short to detect the player)
            float scaleY = Mathf.Max(0.01f, transform.lossyScale.y);
            triggerObj.transform.localPosition = new Vector3(0f, 0.5f + 0.5f / scaleY, 0f);

            BoxCollider trigger = triggerObj.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.02f, 1f / scaleY, 1.02f);

            CrumblingPlatformTriggerRelay relay = triggerObj.AddComponent<CrumblingPlatformTriggerRelay>();
            relay.Owner = this;
        }
    }

    internal class CrumblingPlatformTriggerRelay : MonoBehaviour
    {
        public CrumblingPlatform Owner;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                Owner?.TriggerCrumble();
            }
        }
    }
}
