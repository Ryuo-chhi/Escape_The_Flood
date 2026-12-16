using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EscapeTheFlood.Player;

namespace EscapeTheFlood.Water
{
    /// <summary>
    /// UnderwaterVisualController: Manages underwater camera post-processing, dynamic depth fog,
    /// and low-breath warning vignette in Unity URP.
    ///
    /// Responsibilities:
    /// 1. Detects when the active camera dips below WaterBody.CurrentWaterY within the water perimeter.
    /// 2. Smoothly blends a URP Global Volume (blue tint, exposure, chromatic aberration) and scene fog.
    /// 3. Pulses a crimson edge vignette whenever the player's breath drops below the warning threshold.
    /// 4. Restores original RenderSettings fog cleanly on disable/destroy so restarts never leave stuck fog.
    /// 5. Emits C# events (OnCameraSubmergedChanged, OnLowBreathWarningChanged) for AudioManager integration.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class UnderwaterVisualController : MonoBehaviour
    {
        public static UnderwaterVisualController Instance { get; private set; }

        [Header("Scene References (Auto-Found if Empty)")]
        [Tooltip("Water simulation source. Defaults to WaterBody.Instance.")]
        [SerializeField] private WaterBody waterBody;

        [Tooltip("Player monitored for low-breath vignette. Defaults to PlayerMovement.Instance.")]
        [SerializeField] private PlayerMovement player;

        [Tooltip("Active gameplay camera. Defaults to Camera.main.")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Optional custom Global Volume. If unassigned, a runtime URP Global Volume is created automatically.")]
        [SerializeField] private Volume underwaterVolume;

        [Header("Camera Submersion Detection")]
        [Tooltip("Vertical offset below water surface before camera counts as underwater (prevents surface jitter).")]
        [SerializeField] private float cameraSurfaceOffset = 0.08f;

        [Tooltip("Horizontal padding around WaterBody bounds so an orbiting camera near walls stays consistent.")]
        [SerializeField] private float horizontalBoundsPadding = 1.5f;

        [Tooltip("Transition speed (per second) when blending into and out of underwater visuals.")]
        [SerializeField, Range(1f, 20f)] private float blendSpeed = 8f;

        [Tooltip("Priority assigned to the runtime underwater URP Global Volume.")]
        [SerializeField] private float volumePriority = 100f;

        [Header("Underwater Color & Fog")]
        [Tooltip("URP ColorAdjustments color filter tint while underwater.")]
        [SerializeField] private Color underwaterColorFilter = new Color(0.55f, 0.84f, 1f, 1f);

        [Tooltip("URP Post Exposure adjustment while underwater (slightly darker for depth feel).")]
        [SerializeField, Range(-2f, 1f)] private float underwaterExposure = -0.35f;

        [Tooltip("URP Saturation adjustment while underwater.")]
        [SerializeField, Range(-50f, 50f)] private float underwaterSaturation = 10f;

        [Tooltip("Subtle URP Chromatic Aberration intensity while underwater.")]
        [SerializeField, Range(0f, 0.5f)] private float underwaterChromaticAberration = 0.14f;

        [Tooltip("Enable dynamic RenderSettings depth fog when the camera is underwater.")]
        [SerializeField] private bool enableUnderwaterFog = true;

        [Tooltip("Fog color when fully submerged.")]
        [SerializeField] private Color underwaterFogColor = new Color(0.05f, 0.30f, 0.48f, 1f);

        [Tooltip("Exponential-squared fog density when fully submerged.")]
        [SerializeField, Range(0.01f, 0.25f)] private float underwaterFogDensity = 0.075f;

        [Header("Vignette & Low-Breath Warning")]
        [Tooltip("Subtle cool edge vignette intensity while underwater with safe breath.")]
        [SerializeField, Range(0f, 0.6f)] private float underwaterVignetteIntensity = 0.24f;

        [Tooltip("Vignette tint color while underwater with healthy breath.")]
        [SerializeField] private Color underwaterVignetteColor = new Color(0.02f, 0.14f, 0.26f, 1f);

        [Tooltip("Normalized breath threshold (0..1) below which the red warning vignette activates.")]
        [SerializeField, Range(0.05f, 0.5f)] private float lowBreathThreshold = 0.25f;

        [Tooltip("Base red vignette color when breath is critically low or player is drowning.")]
        [SerializeField] private Color lowBreathVignetteColor = new Color(0.75f, 0.05f, 0.05f, 1f);

        [Tooltip("Maximum vignette intensity at critical/zero breath.")]
        [SerializeField, Range(0.2f, 0.75f)] private float lowBreathMaxVignette = 0.52f;

        [Tooltip("Heartbeat pulse frequency in cycles per second at low breath.")]
        [SerializeField, Range(0.5f, 4f)] private float lowBreathPulseRate = 1.6f;

        // Public events for AudioManager & other systems
        public event Action<bool> OnCameraSubmergedChanged;
        public event Action<bool> OnLowBreathWarningChanged;

        // Public read-only state
        public bool IsCameraUnderwater { get; private set; }
        public bool IsLowBreath { get; private set; }
        public float SubmersionBlend { get; private set; }

        // Runtime URP Volume overrides
        private VolumeProfile runtimeProfile;
        private ColorAdjustments colorAdjustments;
        private Vignette vignette;
        private ChromaticAberration chromaticAberration;

        // Saved scene RenderSettings for clean restore on exit/reload
        private bool fogStateCaptured;
        private bool originalFogEnabled;
        private Color originalFogColor;
        private FogMode originalFogMode;
        private float originalFogDensity;
        private float originalFogStart;
        private float originalFogEnd;

        private float lowBreathBlend;
        private float pulseTimer;

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            CaptureOriginalFogSettings();
        }

        private void Start()
        {
            ResolveReferences();
            EnsureCameraPostProcessingEnabled();
            SetupVolume();
            ApplyVisuals(0f, 0f);
        }

        private void OnDisable()
        {
            RestoreOriginalFogSettings();
            if (underwaterVolume != null)
            {
                underwaterVolume.weight = 0f;
            }
        }

        private void OnDestroy()
        {
            RestoreOriginalFogSettings();

            if (runtimeProfile != null)
            {
                Destroy(runtimeProfile);
                runtimeProfile = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            // Re-resolve lazily if scene spawned objects after Start
            if (waterBody == null || targetCamera == null || player == null)
            {
                ResolveReferences();
            }

            bool cameraSubmerged = EvaluateCameraSubmerged();
            if (cameraSubmerged != IsCameraUnderwater)
            {
                IsCameraUnderwater = cameraSubmerged;
                OnCameraSubmergedChanged?.Invoke(IsCameraUnderwater);
            }

            float breathUrgency = EvaluateLowBreathUrgency();
            bool lowBreathActive = breathUrgency > 0.001f;
            if (lowBreathActive != IsLowBreath)
            {
                IsLowBreath = lowBreathActive;
                OnLowBreathWarningChanged?.Invoke(IsLowBreath);
            }

            // Use unscaledDeltaTime so transitions settle smoothly even if pause menu opens mid-dive
            float dt = Time.unscaledDeltaTime;
            float targetSubmersion = IsCameraUnderwater ? 1f : 0f;
            SubmersionBlend = Mathf.MoveTowards(SubmersionBlend, targetSubmersion, blendSpeed * dt);
            lowBreathBlend = Mathf.MoveTowards(lowBreathBlend, breathUrgency, blendSpeed * dt);

            if (lowBreathBlend > 0.001f)
            {
                // Heartbeat accelerates as oxygen approaches 0
                float dynamicRate = Mathf.Lerp(lowBreathPulseRate, lowBreathPulseRate * 1.9f, lowBreathBlend);
                pulseTimer += dt * dynamicRate * Mathf.PI * 2f;
            }
            else
            {
                pulseTimer = 0f;
            }

            ApplyVisuals(SubmersionBlend, lowBreathBlend);
        }

        #endregion

        #region Core Evaluation

        /// <summary>
        /// Explicitly binds runtime scene references (useful on player respawn, camera switch, or tests).
        /// </summary>
        public void SetReferences(WaterBody water, PlayerMovement targetPlayer, Camera cam)
        {
            waterBody = water;
            player = targetPlayer;
            targetCamera = cam;
            EnsureCameraPostProcessingEnabled();
        }

        /// <summary>
        /// Checks whether the active camera lens is below the water surface inside the water perimeter.
        /// </summary>
        public bool EvaluateCameraSubmerged()
        {
            if (waterBody == null || targetCamera == null) return false;

            Vector3 camPos = targetCamera.transform.position;
            float surfaceY = waterBody.CurrentWaterY - cameraSurfaceOffset;
            if (camPos.y >= surfaceY) return false;

            Bounds bounds = waterBody.GetWaterBounds();
            bool insideX = camPos.x >= bounds.min.x - horizontalBoundsPadding &&
                           camPos.x <= bounds.max.x + horizontalBoundsPadding;
            bool insideZ = camPos.z >= bounds.min.z - horizontalBoundsPadding &&
                           camPos.z <= bounds.max.z + horizontalBoundsPadding;
            bool aboveBottom = camPos.y >= bounds.min.y - 2f;

            return insideX && insideZ && aboveBottom;
        }

        /// <summary>
        /// Computes normalized low-breath urgency in [0, 1] (0 = safe, 1 = 0% breath / drowning).
        /// </summary>
        public float EvaluateLowBreathUrgency()
        {
            if (player == null || player.IsDead || player.MaxBreath <= 0f) return 0f;

            float breathNormalized = Mathf.Clamp01(player.Breath / player.MaxBreath);
            if (breathNormalized >= lowBreathThreshold) return 0f;

            return Mathf.Clamp01(1f - (breathNormalized / lowBreathThreshold));
        }

        #endregion

        #region URP Volume & Fog Application

        private void ResolveReferences()
        {
            if (waterBody == null)
            {
                waterBody = WaterBody.Instance != null
                    ? WaterBody.Instance
                    : FindAnyObjectByType<WaterBody>();
            }

            if (player == null)
            {
                player = PlayerMovement.Instance != null
                    ? PlayerMovement.Instance
                    : FindAnyObjectByType<PlayerMovement>();
            }

            if (targetCamera == null)
            {
                targetCamera = Camera.main != null
                    ? Camera.main
                    : FindAnyObjectByType<Camera>();

                EnsureCameraPostProcessingEnabled();
            }
        }

        private void EnsureCameraPostProcessingEnabled()
        {
            if (targetCamera == null) return;

            UniversalAdditionalCameraData cameraData = targetCamera.GetUniversalAdditionalCameraData();
            if (cameraData != null && !cameraData.renderPostProcessing)
            {
                cameraData.renderPostProcessing = true;
            }
        }

        private void SetupVolume()
        {
            if (underwaterVolume == null)
            {
                GameObject volObj = new GameObject("Underwater_GlobalVolume");
                volObj.transform.SetParent(transform, false);
                underwaterVolume = volObj.AddComponent<Volume>();
            }

            underwaterVolume.isGlobal = true;
            underwaterVolume.priority = volumePriority;
            underwaterVolume.weight = 0f;

            // Create an isolated runtime profile so we never mutate shared project VolumeProfile assets
            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.name = "Runtime_UnderwaterVolumeProfile";
            underwaterVolume.profile = runtimeProfile;

            colorAdjustments = runtimeProfile.Add<ColorAdjustments>(true);
            colorAdjustments.colorFilter.overrideState = true;
            colorAdjustments.colorFilter.value = Color.white;
            colorAdjustments.postExposure.overrideState = true;
            colorAdjustments.postExposure.value = 0f;
            colorAdjustments.saturation.overrideState = true;
            colorAdjustments.saturation.value = 0f;

            vignette = runtimeProfile.Add<Vignette>(true);
            vignette.color.overrideState = true;
            vignette.color.value = underwaterVignetteColor;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;

            chromaticAberration = runtimeProfile.Add<ChromaticAberration>(true);
            chromaticAberration.intensity.overrideState = true;
            chromaticAberration.intensity.value = 0f;
        }

        private void ApplyVisuals(float underwaterT, float lowBreathT)
        {
            if (underwaterVolume != null)
            {
                bool anyEffectActive = underwaterT > 0.001f || lowBreathT > 0.001f;
                underwaterVolume.weight = anyEffectActive ? 1f : 0f;

                if (colorAdjustments != null)
                {
                    colorAdjustments.colorFilter.value = Color.Lerp(Color.white, underwaterColorFilter, underwaterT);
                    colorAdjustments.postExposure.value = Mathf.Lerp(0f, underwaterExposure, underwaterT);
                    colorAdjustments.saturation.value = Mathf.Lerp(0f, underwaterSaturation, underwaterT);
                }

                if (chromaticAberration != null)
                {
                    chromaticAberration.intensity.value = Mathf.Lerp(0f, underwaterChromaticAberration, underwaterT);
                }

                if (vignette != null)
                {
                    float baseIntensity = underwaterVignetteIntensity * underwaterT;
                    float pulseWave = 0.5f + 0.5f * Mathf.Sin(pulseTimer);
                    float warningIntensity = lowBreathT * Mathf.Lerp(lowBreathMaxVignette * 0.65f, lowBreathMaxVignette, pulseWave);

                    vignette.intensity.value = Mathf.Max(baseIntensity, warningIntensity);
                    vignette.color.value = Color.Lerp(underwaterVignetteColor, lowBreathVignetteColor, lowBreathT);
                }
            }

            ApplyUnderwaterFog(underwaterT);
        }

        private void ApplyUnderwaterFog(float underwaterT)
        {
            if (!enableUnderwaterFog || !fogStateCaptured) return;

            if (underwaterT <= 0.001f)
            {
                RestoreOriginalFogSettings();
                return;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            Color baseColor = originalFogEnabled ? originalFogColor : underwaterFogColor;
            float baseDensity = originalFogEnabled ? originalFogDensity : 0f;

            RenderSettings.fogColor = Color.Lerp(baseColor, underwaterFogColor, underwaterT);
            RenderSettings.fogDensity = Mathf.Lerp(baseDensity, underwaterFogDensity, underwaterT);
        }

        private void CaptureOriginalFogSettings()
        {
            if (fogStateCaptured) return;
            originalFogEnabled = RenderSettings.fog;
            originalFogColor = RenderSettings.fogColor;
            originalFogMode = RenderSettings.fogMode;
            originalFogDensity = RenderSettings.fogDensity;
            originalFogStart = RenderSettings.fogStartDistance;
            originalFogEnd = RenderSettings.fogEndDistance;
            fogStateCaptured = true;
        }

        private void RestoreOriginalFogSettings()
        {
            if (!fogStateCaptured) return;
            RenderSettings.fog = originalFogEnabled;
            RenderSettings.fogColor = originalFogColor;
            RenderSettings.fogMode = originalFogMode;
            RenderSettings.fogDensity = originalFogDensity;
            RenderSettings.fogStartDistance = originalFogStart;
            RenderSettings.fogEndDistance = originalFogEnd;
        }

        #endregion
    }
}
