using System;
using UnityEngine;
using UnityEngine.Rendering;
using EscapeTheFlood.Player;

namespace EscapeTheFlood.Water
{
    /// <summary>
    /// WaterVFXController: Drives water entry/exit splash bursts, swimming surface spray,
    /// and underwater rising bubble particles synced to WaterBody and PlayerMovement.
    ///
    /// Features:
    /// 1. Accepts optional custom ParticleSystem references in the Inspector.
    /// 2. Automatically generates clean URP-compatible procedural splash & bubble systems if unassigned.
    /// 3. Clamps bubble particles strictly below WaterBody.CurrentWaterY so bubbles pop at the surface
    ///    and never float upward into dry air.
    /// 4. Emits OnPlayerSplash(worldPosition, isEntry) for AudioManager integration.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaterVFXController : MonoBehaviour
    {
        public static WaterVFXController Instance { get; private set; }

        [Header("Scene References (Auto-Found if Empty)")]
        [SerializeField] private WaterBody waterBody;
        [SerializeField] private PlayerMovement player;

        [Header("Optional Custom Particle Systems (Auto-Created if Empty)")]
        [Tooltip("Burst particle system spawned at the water surface on entry/exit.")]
        [SerializeField] private ParticleSystem splashParticles;

        [Tooltip("Looping bubble particle system rising from the submerged player.")]
        [SerializeField] private ParticleSystem bubbleParticles;

        [Header("Splash Settings")]
        [Tooltip("Particles emitted when the player plunges into water.")]
        [SerializeField, Range(5, 80)] private int entrySplashCount = 28;

        [Tooltip("Particles emitted when the player leaps out of water.")]
        [SerializeField, Range(5, 60)] private int exitSplashCount = 16;

        [Tooltip("Small spray burst count while actively swimming at the water surface.")]
        [SerializeField, Range(0, 20)] private int swimSprayCount = 4;

        [Tooltip("Interval in seconds between surface swimming spray bursts.")]
        [SerializeField, Range(0.1f, 1.5f)] private float swimSprayInterval = 0.35f;

        [Tooltip("Minimum horizontal distance moved to emit swimming spray.")]
        [SerializeField] private float minSwimMoveDistance = 0.08f;

        [Header("Bubble Settings")]
        [Tooltip("Vertical offset from player feet where bubbles originate (scaled by player lossyScale.y).")]
        [SerializeField] private float bubbleHeightOffset = 1.25f;

        [Tooltip("Normal bubble emission rate (particles per second) while submerged.")]
        [SerializeField, Range(1f, 30f)] private float normalBubbleRate = 8f;

        [Tooltip("Increased bubble emission rate when breath falls below 25%.")]
        [SerializeField, Range(5f, 60f)] private float lowBreathBubbleRate = 22f;

        [Tooltip("Normalized breath threshold for frantic bubble emission.")]
        [SerializeField, Range(0.05f, 0.5f)] private float lowBreathThreshold = 0.25f;

        // Event hook for AudioManager splash SFX: (worldPosition, isEntry)
        public event Action<Vector3, bool> OnPlayerSplash;

        private bool wasPlayerUnderwater;
        private bool initializedPlayerState;
        private Vector3 lastPlayerPosition;
        private float swimSprayTimer;

        // Reusable particle buffer (zero per-frame GC allocation)
        private ParticleSystem.Particle[] bubbleBuffer;

        // Runtime generated assets cleaned up on destroy
        private Texture2D proceduralSoftCircleTex;
        private Texture2D proceduralBubbleRingTex;
        private Material runtimeSplashMaterial;
        private Material runtimeBubbleMaterial;

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            ResolveReferences();
            EnsureParticleSystems();

            if (player != null)
            {
                wasPlayerUnderwater = player.IsUnderwater;
                lastPlayerPosition = player.transform.position;
                initializedPlayerState = true;
            }
        }

        private void OnDestroy()
        {
            if (runtimeSplashMaterial != null) Destroy(runtimeSplashMaterial);
            if (runtimeBubbleMaterial != null) Destroy(runtimeBubbleMaterial);
            if (proceduralSoftCircleTex != null) Destroy(proceduralSoftCircleTex);
            if (proceduralBubbleRingTex != null) Destroy(proceduralBubbleRingTex);

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            if (waterBody == null || player == null)
            {
                ResolveReferences();
                if (waterBody == null || player == null) return;
            }

            if (!initializedPlayerState)
            {
                wasPlayerUnderwater = player.IsUnderwater;
                lastPlayerPosition = player.transform.position;
                initializedPlayerState = true;
            }

            float waterY = waterBody.CurrentWaterY;
            Vector3 playerPos = player.transform.position;
            bool isUnderwater = player.IsUnderwater;

            // 1. Entry / Exit Splash Transition
            if (isUnderwater != wasPlayerUnderwater)
            {
                Vector3 splashPos = new Vector3(playerPos.x, waterY + 0.05f, playerPos.z);
                EmitSplash(splashPos, isUnderwater);
                wasPlayerUnderwater = isUnderwater;
            }

            // 2. Subtle Surface Swimming Spray
            if (isUnderwater && swimSprayCount > 0)
            {
                Vector2 horizDelta = new Vector2(playerPos.x - lastPlayerPosition.x, playerPos.z - lastPlayerPosition.z);
                bool isMoving = horizDelta.sqrMagnitude >= (minSwimMoveDistance * minSwimMoveDistance);
                float distToSurface = Mathf.Abs(waterY - (playerPos.y + player.transform.lossyScale.y));

                if (isMoving && distToSurface < 2.2f)
                {
                    swimSprayTimer += Time.deltaTime;
                    if (swimSprayTimer >= swimSprayInterval)
                    {
                        swimSprayTimer = 0f;
                        Vector3 sprayPos = new Vector3(playerPos.x, waterY + 0.04f, playerPos.z);
                        EmitSurfaceSpray(sprayPos);
                    }
                }
            }
            else
            {
                swimSprayTimer = 0f;
            }

            // 3. Underwater Rising Bubbles (Strictly Clamped Below Water Surface)
            UpdateBubbles(playerPos, waterY, isUnderwater);

            lastPlayerPosition = playerPos;
        }

        #endregion

        #region Public API

        /// <summary>
        /// Explicitly binds runtime scene references (useful on player respawn or tests).
        /// </summary>
        public void SetReferences(WaterBody water, PlayerMovement targetPlayer)
        {
            waterBody = water;
            player = targetPlayer;
        }

        /// <summary>
        /// Triggers a water splash burst at the specified world position.
        /// </summary>
        public void EmitSplash(Vector3 worldPosition, bool isEntry)
        {
            if (splashParticles != null)
            {
                splashParticles.transform.position = worldPosition;
                int count = isEntry ? entrySplashCount : exitSplashCount;
                splashParticles.Emit(count);
            }

            OnPlayerSplash?.Invoke(worldPosition, isEntry);
        }

        #endregion

        #region Internal VFX Logic

        private void EmitSurfaceSpray(Vector3 worldPosition)
        {
            if (splashParticles == null) return;
            splashParticles.transform.position = worldPosition;
            splashParticles.Emit(swimSprayCount);
        }

        private void UpdateBubbles(Vector3 playerPos, float waterY, bool isUnderwater)
        {
            if (bubbleParticles == null) return;

            float scaleY = Mathf.Max(0.1f, player.transform.lossyScale.y);
            Vector3 emitterPos = new Vector3(
                playerPos.x,
                Mathf.Min(playerPos.y + (bubbleHeightOffset * scaleY), waterY - 0.15f),
                playerPos.z
            );
            bubbleParticles.transform.position = emitterPos;

            ParticleSystem.EmissionModule emission = bubbleParticles.emission;
            bool shouldEmit = isUnderwater && !player.IsDead && emitterPos.y < (waterY - 0.08f);

            if (shouldEmit)
            {
                float breathRatio = player.MaxBreath > 0f ? player.Breath / player.MaxBreath : 1f;
                bool isLowBreath = player.IsHeadSubmerged && breathRatio < lowBreathThreshold;
                emission.rateOverTime = isLowBreath ? lowBreathBubbleRate : normalBubbleRate;
            }
            else
            {
                emission.rateOverTime = 0f;
            }

            // Kill any rising bubbles that reach or breach the water surface so they pop realistically
            int aliveCount = bubbleParticles.particleCount;
            if (aliveCount > 0)
            {
                if (bubbleBuffer == null || bubbleBuffer.Length < bubbleParticles.main.maxParticles)
                {
                    bubbleBuffer = new ParticleSystem.Particle[bubbleParticles.main.maxParticles];
                }

                int count = bubbleParticles.GetParticles(bubbleBuffer);
                bool modified = false;
                float surfaceCapY = waterY - 0.03f;

                for (int i = 0; i < count; i++)
                {
                    if (bubbleBuffer[i].position.y >= surfaceCapY)
                    {
                        bubbleBuffer[i].remainingLifetime = 0f;
                        modified = true;
                    }
                }

                if (modified)
                {
                    bubbleParticles.SetParticles(bubbleBuffer, count);
                }
            }
        }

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
        }

        #endregion

        #region Procedural URP Particle Builders

        private void EnsureParticleSystems()
        {
            if (splashParticles == null)
            {
                splashParticles = CreateSplashParticleSystem();
            }

            if (bubbleParticles == null)
            {
                bubbleParticles = CreateBubbleParticleSystem();
            }
        }

        private ParticleSystem CreateSplashParticleSystem()
        {
            GameObject go = new GameObject("Water_Splash_VFX");
            go.transform.SetParent(transform, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 0.94f, 1f, 0.9f),
                new Color(0.95f, 0.99f, 1f, 0.95f)
            );
            main.gravityModifier = 1.45f;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.45f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // Emit upward (+Y)

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient fadeOut = new Gradient();
            fadeOut.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.95f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = fadeOut;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(0.3f, 1.0f),
                new Keyframe(1f, 0.2f)
            );
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            runtimeSplashMaterial = CreateURPParticleMaterial(new Color(0.85f, 0.96f, 1f, 0.9f), isRing: false);
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sharedMaterial = runtimeSplashMaterial;

            return ps;
        }

        private ParticleSystem CreateBubbleParticleSystem()
        {
            GameObject go = new GameObject("Water_Bubbles_VFX");
            go.transform.SetParent(transform, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.70f, 0.92f, 1f, 0.55f),
                new Color(0.92f, 0.99f, 1f, 0.75f)
            );
            main.gravityModifier = -0.22f; // Buoyant upward drift
            main.maxParticles = 160;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 1.2f;
            noise.scrollSpeed = 0.5f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient bubbleFade = new Gradient();
            bubbleFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.15f), new GradientAlphaKey(0.6f, 0.85f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = bubbleFade;

            runtimeBubbleMaterial = CreateURPParticleMaterial(new Color(0.82f, 0.96f, 1f, 0.75f), isRing: true);
            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sharedMaterial = runtimeBubbleMaterial;

            ps.Play();
            return ps;
        }

        private Material CreateURPParticleMaterial(Color tint, bool isRing)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            Material mat = new Material(shader);
            mat.name = isRing ? "Runtime_WaterBubbleMat" : "Runtime_WaterSplashMat";

            Texture2D tex = isRing ? GenerateBubbleRingTexture(64) : GetOrCreateSoftCircleTexture(64);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);

            // Configure URP Transparent Alpha Blend cleanly
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;

            return mat;
        }

        private Texture2D GetOrCreateSoftCircleTexture(int size)
        {
            if (proceduralSoftCircleTex != null) return proceduralSoftCircleTex;

            proceduralSoftCircleTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Runtime_SoftCircleTex",
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float invRadius = 1f / center;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) * invRadius;
                    float dy = (y - center) * invRadius;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha; // Soft radial falloff
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            proceduralSoftCircleTex.SetPixels(pixels);
            proceduralSoftCircleTex.Apply();
            return proceduralSoftCircleTex;
        }

        private Texture2D GenerateBubbleRingTexture(int size)
        {
            if (proceduralBubbleRingTex != null) return proceduralBubbleRingTex;

            proceduralBubbleRingTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Runtime_BubbleRingTex",
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float invRadius = 1f / center;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) * invRadius;
                    float dy = (y - center) * invRadius;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist >= 1f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Translucent hollow center with bright rim and top-left specular highlight
                    float rim = Mathf.SmoothStep(0.55f, 0.92f, dist) * Mathf.SmoothStep(1f, 0.92f, dist);
                    float fill = 0.16f * (1f - dist);
                    float specDx = dx + 0.32f;
                    float specDy = dy - 0.32f;
                    float spec = Mathf.Clamp01(1f - Mathf.Sqrt(specDx * specDx + specDy * specDy) * 3.8f);

                    float alpha = Mathf.Clamp01(rim + fill + spec * 0.85f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            proceduralBubbleRingTex.SetPixels(pixels);
            proceduralBubbleRingTex.Apply();
            return proceduralBubbleRingTex;
        }

        #endregion
    }
}
