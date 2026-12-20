using System;
using UnityEngine;
using UnityEngine.Serialization;
using EscapeTheFlood.Water;
using EscapeTheFlood.Enemy;

/// <summary>
/// Shark AI orchestrator featuring 3-layer anti-clipping &amp; obstacle avoidance,
/// fish-like XZ steering, depth lerping, player detection, chase &amp; bite lunge passes,
/// and Animator-driven swim and bite animations.
/// Delegates rig setup, water navigation, obstacle avoidance, locomotion, player sensing,
/// and diagnostics to focused modules under <see cref="EscapeTheFlood.Enemy"/>.
/// </summary>
public class SharkAI : MonoBehaviour
{
    public enum SharkState
    {
        Patrol,
        Chase,
        Attack
    }

    [Header("Current State (View Only)")]
    [SerializeField] private SharkState currentState = SharkState.Patrol;

    [Header("Patrol & Random Wander Movement")]
    [Tooltip("If true, shark roams randomly within the water volume without requiring waypoints.")]
    [SerializeField] private bool useRandomWander = true;

    [Tooltip("Waypoints used only as optional fallback if useRandomWander is false.")]
    [SerializeField] private Transform[] waypoints;

    [Header("Fish-Like Turning & Movement (A-D)")]
    [FormerlySerializedAs("speed")]
    [FormerlySerializedAs("swimSpeed")]
    [Tooltip("Normal forward cruising speed in units/sec during straight swimming.")]
    [SerializeField] private float cruiseSpeed = 3.0f;

    [Tooltip("Minimum swimming speed in units/sec when executing a sharp turn.")]
    [SerializeField] private float minSpeed = 1.0f;

    [Tooltip("Multiplier on shark body length to define minimum turning radius (typically 1.0 to 1.5). Lower = tighter turns.")]
    [SerializeField] private float minTurnRadiusMultiplier = 1.2f;

    [Tooltip("Smooth time in seconds for steering direction changes (0.2 to 0.4s). Higher = smoother / less twitchy.")]
    [Range(0.05f, 1.0f)]
    [SerializeField] private float directionSmoothTime = 0.25f;

    [Tooltip("Acceleration and deceleration rate in units/s^2 when adapting speed into turns.")]
    [SerializeField] private float speedAcceleration = 3.5f;

    [Tooltip("Draws debug rays in Scene view showing true forward heading (cyan) vs actual movement velocity (yellow).")]
    [SerializeField] private bool drawDebugRays = true;

    [FormerlySerializedAs("turnSpeed")]
    [Tooltip("Minimum patrol turn rate in degrees per second (patrol uses half of this; lets the shark pivot when slow).")]
    [SerializeField] private float turnSpeed = 60.0f;

    [FormerlySerializedAs("waypointTolerance")]
    [Tooltip("Distance threshold to advance to the next target in the XZ plane.")]
    [SerializeField] private float arrivalDistance = 1.5f;

    [Tooltip("Timeout in seconds before picking a new patrol target if arrival was not reached (prevents infinite orbits).")]
    [SerializeField] private float retargetInterval = 6.0f;

    [Tooltip("Speed at which the shark's Y position smoothly Lerps to stay inside the water volume.")]
    [SerializeField] private float depthLerpSpeed = 2.0f;

    [Header("Layer 1: Safe Volume Margins")]
    [FormerlySerializedAs("boundaryMargin")]
    [Tooltip("Horizontal safety margin inside the water bounds (X/Z), approximately the shark's body length (~3 units).")]
    [SerializeField] private float marginXZ = 3.0f;

    [FormerlySerializedAs("bottomMargin")]
    [Tooltip("Vertical safety margin above the floor top slab to prevent floor clipping.")]
    [SerializeField] private float floorMargin = 1.8f;

    [FormerlySerializedAs("surfaceOffset")]
    [Tooltip("Vertical safety margin below the rising water surface / ceiling platform.")]
    [SerializeField] private float surfaceMargin = 1.8f;

    [Header("Layer 3: Look-Ahead Obstacle Avoidance")]
    [Tooltip("LayerMask containing obstacles (walls, floor, platform). Ignores water and the shark itself.")]
    [SerializeField] private LayerMask obstacleLayerMask;

    [Tooltip("Forward look-ahead cast distance (~5 units).")]
    [SerializeField] private float forwardAvoidanceDistance = 5.0f;

    [Tooltip("Radius of the forward sphere cast (~ shark half-width). Set to 0 for a thin ray.")]
    [SerializeField] private float forwardCastRadius = 0.8f;

    [Tooltip("Vertical up raycast distance (~2 units) to detect ceiling/platform.")]
    [SerializeField] private float upRayDistance = 2.0f;

    [Tooltip("Vertical down raycast distance (~2 units) to detect floor.")]
    [SerializeField] private float downRayDistance = 2.0f;

    [Tooltip("Speed multiplier when steering away from an obstacle ahead.")]
    [Range(0.1f, 1.0f)]
    [SerializeField] private float obstacleSlowdown = 0.5f;

    [Tooltip("Extra turning rate multiplier when steering away from an obstacle.")]
    [SerializeField] private float obstacleTurnMultiplier = 1.8f;

    [Header("Vertical Depth & Pitch Swimming")]
    [Tooltip("Minimum normalized depth (0 = floor, 1 = surface) for random patrol targets.")]
    [Range(0.05f, 0.95f)]
    [SerializeField] private float minPatrolDepth = 0.15f;

    [Tooltip("Maximum normalized depth (0 = floor, 1 = surface) for random patrol targets.")]
    [Range(0.05f, 0.95f)]
    [SerializeField] private float maxPatrolDepth = 0.85f;

    [Tooltip("If true, shark smoothly pitches its nose up when ascending and down when diving.")]
    [SerializeField] private bool allowPitchTilt = true;

    [Tooltip("Maximum pitch angle in degrees when swimming up or down.")]
    [Range(5f, 35f)]
    [SerializeField] private float maxPitchAngle = 18.0f;

    [Tooltip("Strength of pitch tilt relative to vertical swimming velocity.")]
    [SerializeField] private float pitchStrength = 12.0f;

    [Tooltip("Smooth damp time for pitch transitions.")]
    [SerializeField] private float pitchSmoothTime = 0.2f;

    [Header("Player Detection & Chase")]
    [Tooltip("Tag used to find the player GameObject.")]
    [SerializeField] private string playerTag = "Player";

    [Tooltip("Direct reference to the player. Auto-located via playerTag if unassigned.")]
    [SerializeField] private Transform playerTransform;

    [Tooltip("Radius within which the shark detects a submerged player.")]
    [SerializeField] private float detectionRadius = 5.0f;

    [Tooltip("Distance at which the shark loses the player and returns to patrol.")]
    [SerializeField] private float loseSightRadius = 8.0f;

    [Tooltip("Swimming speed when chasing the player.")]
    [SerializeField] private float chaseSpeed = 6.5f;

    [Tooltip("Turning rate in degrees per second when chasing the player.")]
    [SerializeField] private float chaseTurnSpeed = 90.0f;

    [Header("Water & Boundary Constraints")]
    [Tooltip("Optional reference to WaterBody simulation. If unassigned, automatically finds WaterBody.Instance in scene.")]
    [SerializeField] private WaterBody waterBody;

    [Tooltip("Optional fallback transform marking the water surface. If unassigned, waterSurfaceY is used.")]
    [SerializeField] private Transform waterLevelTransform;

    [Tooltip("World Y height of the water surface fallback.")]
    [SerializeField] private float waterSurfaceY = 0.0f;

    [Tooltip("Tolerance above water surface where player is still considered 'in water'.")]
    [SerializeField] private float playerWaterTolerance = 0.5f;

    [Header("Bite Attack & Lunge")]
    [Tooltip("Distance threshold to trigger bite attack.")]
    [SerializeField] private float attackRange = 2.5f;

    [Tooltip("Damage dealt to the player on bite (sent via TakeDamage message).")]
    [SerializeField] private int attackDamage = 25;

    [Tooltip("Cooldown in seconds between bite lunges.")]
    [SerializeField] private float attackCooldown = 2.0f;

    [Tooltip("During the lunge, the bite lands if the mouth gets this close to the player's body center.")]
    [SerializeField] private float biteRadius = 1.4f;

    [Tooltip("Shark must be facing the player within this angle (degrees) to start a lunge.")]
    [Range(10f, 90f)]
    [SerializeField] private float attackFacingAngle = 40.0f;

    [Tooltip("Height of the player's body center above their feet (used for distance and line-of-sight checks).")]
    [SerializeField] private float playerCenterHeight = 0.9f;

    [Tooltip("Seconds the shark keeps chasing after losing line of sight before giving up.")]
    [SerializeField] private float lostSightGiveUpTime = 2.0f;

    [Header("Activation (Rising Water)")]
    [Tooltip("Shark stays hidden and inactive until the water is at least this deep.")]
    [SerializeField] private float minActiveWaterDepth = 2.0f;

    [Tooltip("Hide the shark renderers while it is waiting for deep enough water.")]
    [SerializeField] private bool hideWhileDormant = true;

    [Tooltip("Duration in seconds of the forward lunge burst.")]
    [SerializeField] private float lungeDuration = 0.35f;

    [Tooltip("Speed during the forward lunge burst.")]
    [SerializeField] private float lungeSpeed = 9.0f;

    [Header("Model & Forward Orientation")]
    [Tooltip("Child transform containing the shark mesh (e.g. SharkV1). Auto-assigned if empty.")]
    [SerializeField] private Transform sharkModel;

    [Tooltip("Primary Renderer on the shark mesh (used for dimensions and visibility). Auto-located in children if unassigned.")]
    [SerializeField] private Renderer sharkRenderer;

    [Tooltip("Initial local rotation of sharkModel to preserve (e.g. Y = 90 for meshes modeled facing +X).")]
    [SerializeField] private Vector3 modelRotationOffset = Vector3.zero;

    [Header("Animation")]
    [Tooltip("Animator component on the rigged shark model. Auto-located in children if unassigned.")]
    [SerializeField] private Animator sharkAnimator;

    [Tooltip("Animator SwimSpeed multiplier during Patrol.")]
    [SerializeField] private float patrolAnimSpeed = 1.0f;

    [Tooltip("Animator SwimSpeed multiplier during Chase and Attack.")]
    [SerializeField] private float chaseAnimSpeed = 1.6f;

    [Header("Banking")]
    [FormerlySerializedAs("maxBankAngle")]
    [Tooltip("Maximum roll angle in degrees on local Z proportional to turning rate (typically 10-15 degrees).")]
    [SerializeField] private float bankAmount = 12.0f;

    [Tooltip("Smooth damp time for banking roll.")]
    [SerializeField] private float bankSmoothTime = 0.25f;

    [Tooltip("Smooth damp time for normalized turning rate used by banking.")]
    [SerializeField] private float turnSmoothTime = 0.15f;

    [Header("Audio Hooks (Optional)")]
    [Tooltip("Distance within which the Shark Chase audio plays while chasing/attacking (covers the 12m loseSightRadius).")]
    [SerializeField] private float threatDroneRadius = 14.0f;

    [Range(0f, 1f)]
    [Tooltip("Maximum volume for the Shark Chase audio when close during Chase/Attack.")]
    [SerializeField] private float threatDroneVolume = 0.85f;

    [Range(0f, 1f)]
    [Tooltip("Optional relative volume multiplier during Patrol (0 = silent while patrolling, chase/attack only).")]
    [SerializeField] private float patrolDroneFactor = 0f;

    [Tooltip("Seconds to fade the chase audio in when the shark starts chasing.")]
    [SerializeField] private float threatDroneFadeInDuration = 0.5f;

    [Tooltip("Seconds to hold the chase audio after the shark stops chasing before fading out (avoids abrupt cuts on brief escapes).")]
    [SerializeField] private float threatDroneLingerDuration = 1.2f;

    [Tooltip("Seconds to smoothly fade the chase audio out after the linger period ends.")]
    [SerializeField] private float threatDroneFadeOutDuration = 2.5f;

    [Tooltip("Optional looping AudioSource for the Underwater Threat Drone. Auto-created if threatDroneClip is assigned without a source.")]
    [SerializeField] private AudioSource threatDroneSource;

    [Tooltip("Optional AudioClip for the Underwater Threat Drone.")]
    [SerializeField] private AudioClip threatDroneClip;

    [Tooltip("Optional AudioSource for one-shot shark SFX (e.g., bite crunch).")]
    [SerializeField] private AudioSource sfxAudioSource;

    [Tooltip("Optional AudioClip played when a bite attack lands on the player.")]
    [SerializeField] private AudioClip biteCrunchClip;

    private static readonly int SwimSpeedHash = Animator.StringToHash("SwimSpeed");
    private static readonly int BiteHash = Animator.StringToHash("Bite");

    // Modular subsystems
    private readonly SharkRigSetup rigSetup = new SharkRigSetup();
    private readonly SharkWaterNavigator waterNavigator = new SharkWaterNavigator();
    private readonly SharkLocomotion locomotion = new SharkLocomotion();

    // Timers & state flags
    private float retargetTimer;
    private float avoidanceRetargetCooldown;
    private float attackCooldownTimer;
    private float lungeTimer;
    private bool hasBittenThisLunge;
    private float lostSightTimer;
    private float repositionTimer;
    private bool isActive;
    private bool isThreatDroneActive;
    private float threatDroneBlend;
    private float threatDroneLingerTimer;
    private float currentThreatTargetVolume;

    /// <summary>Fired whenever the shark transitions between Patrol, Chase, and Attack (previousState, newState).</summary>
    public event Action<SharkState, SharkState> OnStateChanged;

    /// <summary>Fired when the Underwater Threat Drone should start (true) or stop (false) (Chase/Attack within threatDroneRadius).</summary>
    public event Action<bool> OnThreatDroneActiveChanged;

    /// <summary>Fired when a bite lunge connects with the player, passing the world impact position.</summary>
    public event Action<Vector3> OnBiteHit;

    public bool IsThreatDroneActive => isThreatDroneActive;
    public SharkState CurrentState => currentState;
    public Vector3 CurrentPatrolTarget => waterNavigator.CurrentPatrolTarget;
    public bool UseRandomWander
    {
        get => useRandomWander;
        set => useRandomWander = value;
    }

    private Transform ActiveMoveTransform => rigSetup.MoveTransform != null ? rigSetup.MoveTransform : transform;

    private void Awake()
    {
        rigSetup.InitializeHierarchy(this, sharkModel, sharkRenderer, sharkAnimator);
        sharkModel = rigSetup.SharkModel;
        sharkRenderer = rigSetup.SharkRenderer;
        sharkAnimator = rigSetup.SharkAnimator;

        waterBody = SharkWaterNavigator.ResolveWaterBody(waterBody);
        obstacleLayerMask = SharkObstacleAvoidance.ResolveObstacleLayerMask(obstacleLayerMask, ActiveMoveTransform);
    }

    private void Start()
    {
        rigSetup.EnsureDetachedFromWater(this, waterBody);
        rigSetup.CacheRenderersAndCalculateDimensions(this, minTurnRadiusMultiplier);

        locomotion.Initialize(ActiveMoveTransform, cruiseSpeed, rigSetup.BodyLength, minTurnRadiusMultiplier);

        PickNewPatrolTarget();

        if (playerTransform == null)
        {
            playerTransform = SharkPlayerSensor.FindPlayer(playerTag);
        }

        isActive = false;
        rigSetup.SetVisible(!hideWhileDormant);

        RunDebugChecklist();
        Debug.Log($"[SharkAI] Initial patrol target: {CurrentPatrolTarget} (Depth: {waterNavigator.TargetDepthNormalized:P0})", this);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (attackCooldownTimer > 0f) attackCooldownTimer -= dt;
        if (avoidanceRetargetCooldown > 0f) avoidanceRetargetCooldown -= dt;

        if (playerTransform == null)
        {
            playerTransform = SharkPlayerSensor.FindPlayer(playerTag);
        }

        if (!isActive)
        {
            if (SharkWaterNavigator.GetWaterDepth(ref waterBody) < minActiveWaterDepth) return;
            ActivateShark();
        }

        switch (currentState)
        {
            case SharkState.Patrol:
                HandlePatrolState(dt);
                break;

            case SharkState.Chase:
                HandleChaseState(dt);
                break;

            case SharkState.Attack:
                HandleAttackState(dt);
                break;
        }

        SharkWaterSettings waterSettings = BuildWaterSettings();
        SharkWaterNavigator.HardClampPositionToSafeBounds(
            ActiveMoveTransform,
            waterBody,
            waterLevelTransform,
            waterSettings,
            rigSetup.BodyHalfHeight,
            obstacleLayerMask,
            dt
        );

        UpdateAnimator();
        UpdateThreatDroneState();
    }

    private void OnDisable()
    {
        StopThreatDroneImmediate();
    }

    #region State Machine

    private void HandlePatrolState(float dt)
    {
        Transform moveTransform = ActiveMoveTransform;

        if (playerTransform != null && IsPlayerInWater())
        {
            Vector3 playerCenter = SharkPlayerSensor.GetPlayerCenter(playerTransform, playerCenterHeight);
            if (Vector3.Distance(moveTransform.position, playerCenter) <= detectionRadius
                && SharkPlayerSensor.HasLineOfSightToPlayer(moveTransform, playerTransform, playerCenterHeight, obstacleLayerMask))
            {
                SwitchState(SharkState.Chase);
                return;
            }
        }

        retargetTimer -= dt;

        Vector3 toTargetXZ = waterNavigator.CurrentPatrolTarget - moveTransform.position;
        toTargetXZ.y = 0.0f;

        if (toTargetXZ.magnitude <= arrivalDistance || retargetTimer <= 0f)
        {
            PickNewPatrolTarget();
            toTargetXZ = waterNavigator.CurrentPatrolTarget - moveTransform.position;
            toTargetXZ.y = 0.0f;
        }

        Vector3 rawDesired = SharkObstacleAvoidance.ComputeDesiredDirection(
            moveTransform,
            toTargetXZ,
            obstacleLayerMask,
            forwardCastRadius,
            forwardAvoidanceDistance,
            out float obstacleCloseness
        );

        if (obstacleCloseness > 0.75f && avoidanceRetargetCooldown <= 0f)
        {
            PickNewPatrolTarget();
            avoidanceRetargetCooldown = 1.0f;
        }

        locomotion.UpdateSmoothedDirection(rawDesired, directionSmoothTime, dt);
        SharkMovementSettings movementSettings = BuildMovementSettings();
        float speedMult = Mathf.Lerp(1.0f, obstacleSlowdown, obstacleCloseness);
        float turnMult = Mathf.Lerp(1.0f, obstacleTurnMultiplier, obstacleCloseness);
        locomotion.ExecuteFishMovement(
            moveTransform,
            rigSetup.SharkModel,
            rigSetup.InitialModelLocalRotation,
            rigSetup.RootRigidbody,
            movementSettings,
            cruiseSpeed * speedMult,
            minSpeed * speedMult,
            (turnSpeed * 0.5f) * turnMult,
            dt
        );

        SharkWaterSettings waterSettings = BuildWaterSettings();
        float targetY = waterNavigator.GetCurrentPatrolTargetY(
            moveTransform,
            waterBody,
            waterLevelTransform,
            waterSettings,
            rigSetup.BodyHalfHeight,
            obstacleLayerMask
        );

        targetY = SharkObstacleAvoidance.ApplyVerticalAvoidance(
            moveTransform,
            obstacleLayerMask,
            upRayDistance,
            downRayDistance,
            surfaceMargin,
            floorMargin,
            targetY,
            ref waterNavigator.TargetDepthNormalized,
            minPatrolDepth,
            maxPatrolDepth,
            dt
        );

        locomotion.UpdateDepth(moveTransform, targetY, depthLerpSpeed, dt);
    }

    private void HandleChaseState(float dt)
    {
        Transform moveTransform = ActiveMoveTransform;

        if (playerTransform == null || !IsPlayerInWater())
        {
            Debug.Log("[SharkAI] Player left the water or was lost. Returning to patrol.", this);
            SwitchState(SharkState.Patrol);
            return;
        }

        Vector3 playerCenter = SharkPlayerSensor.GetPlayerCenter(playerTransform, playerCenterHeight);
        Vector3 toPlayerXZ = playerCenter - moveTransform.position;
        toPlayerXZ.y = 0.0f;
        float distToPlayer = Vector3.Distance(moveTransform.position, playerCenter);

        if (distToPlayer > loseSightRadius)
        {
            Debug.Log("[SharkAI] Lost sight of player. Returning to patrol.", this);
            SwitchState(SharkState.Patrol);
            return;
        }

        bool canSee = SharkPlayerSensor.HasLineOfSightToPlayer(moveTransform, playerTransform, playerCenterHeight, obstacleLayerMask);
        lostSightTimer = canSee ? 0f : lostSightTimer + dt;
        if (lostSightTimer > lostSightGiveUpTime)
        {
            Debug.Log("[SharkAI] Player hidden behind obstacles. Returning to patrol.", this);
            SwitchState(SharkState.Patrol);
            return;
        }

        bool isFacing = SharkPlayerSensor.IsFacingPlayer(moveTransform, playerCenter, attackFacingAngle);
        float mouthDist = SharkPlayerSensor.GetMouthDistanceToPlayer(moveTransform, rigSetup.BodyLength, playerTransform, playerCenterHeight);

        if (canSee && attackCooldownTimer <= 0f && mouthDist <= attackRange && isFacing)
        {
            SwitchState(SharkState.Attack);
            return;
        }

        // Swim past when close and side-on so the shark makes passes instead of orbiting
        if (repositionTimer <= 0f && !isFacing && toPlayerXZ.magnitude < rigSetup.BodyLength * 0.75f)
        {
            repositionTimer = 1.0f;
        }

        SharkMovementSettings movementSettings = BuildMovementSettings();
        if (repositionTimer > 0f)
        {
            repositionTimer -= dt;
            Vector3 forwardXZ = moveTransform.forward;
            forwardXZ.y = 0f;
            Vector3 rawDesired = SharkObstacleAvoidance.ComputeDesiredDirection(
                moveTransform, forwardXZ, obstacleLayerMask, forwardCastRadius, forwardAvoidanceDistance, out float obstacleCloseness);
            float speedMult = Mathf.Lerp(1.0f, obstacleSlowdown, obstacleCloseness);
            float turnMult = Mathf.Lerp(1.0f, obstacleTurnMultiplier, obstacleCloseness);
            locomotion.UpdateSmoothedDirection(rawDesired, directionSmoothTime, dt);
            locomotion.ExecuteFishMovement(
                moveTransform, rigSetup.SharkModel, rigSetup.InitialModelLocalRotation, rigSetup.RootRigidbody,
                movementSettings, chaseSpeed * speedMult, (chaseSpeed * 0.6f) * speedMult, chaseTurnSpeed * turnMult, dt);
        }
        else
        {
            Vector3 rawDesired = SharkObstacleAvoidance.ComputeDesiredDirection(
                moveTransform, toPlayerXZ, obstacleLayerMask, forwardCastRadius, forwardAvoidanceDistance, out float obstacleCloseness);
            float speedMult = Mathf.Lerp(1.0f, obstacleSlowdown, obstacleCloseness);
            float turnMult = Mathf.Lerp(1.0f, obstacleTurnMultiplier, obstacleCloseness);
            locomotion.UpdateSmoothedDirection(rawDesired, directionSmoothTime, dt);
            locomotion.ExecuteFishMovement(
                moveTransform, rigSetup.SharkModel, rigSetup.InitialModelLocalRotation, rigSetup.RootRigidbody,
                movementSettings, chaseSpeed * speedMult, minSpeed * speedMult, chaseTurnSpeed * turnMult, dt);
        }

        SharkWaterSettings waterSettings = BuildWaterSettings();
        SharkWaterNavigator.GetSafeVerticalBand(
            moveTransform.position, waterBody, waterLevelTransform, waterSettings,
            rigSetup.BodyHalfHeight, obstacleLayerMask, out float bandMinY, out float bandMaxY);
        float targetY = Mathf.Clamp(playerCenter.y, bandMinY, Mathf.Max(bandMinY, bandMaxY));
        locomotion.UpdateDepth(moveTransform, targetY, depthLerpSpeed, dt);
    }

    private void HandleAttackState(float dt)
    {
        Transform moveTransform = ActiveMoveTransform;
        lungeTimer -= dt;

        Vector3? playerCenterOpt = null;
        if (playerTransform != null)
        {
            Vector3 playerCenter = SharkPlayerSensor.GetPlayerCenter(playerTransform, playerCenterHeight);
            playerCenterOpt = playerCenter;

            SharkWaterSettings waterSettings = BuildWaterSettings();
            SharkWaterNavigator.GetSafeVerticalBand(
                moveTransform.position, waterBody, waterLevelTransform, waterSettings,
                rigSetup.BodyHalfHeight, obstacleLayerMask, out float bandMinY, out float bandMaxY);
            locomotion.UpdateDepth(moveTransform, Mathf.Clamp(playerCenter.y, bandMinY, Mathf.Max(bandMinY, bandMaxY)), depthLerpSpeed, dt);
        }

        locomotion.ExecuteLungeMovement(moveTransform, rigSetup.RootRigidbody, playerCenterOpt, lungeSpeed, drawDebugRays, dt);

        if (!hasBittenThisLunge && playerTransform != null && IsPlayerInWater()
            && SharkPlayerSensor.GetMouthDistanceToPlayer(moveTransform, rigSetup.BodyLength, playerTransform, playerCenterHeight) <= biteRadius
            && SharkPlayerSensor.HasLineOfSightToPlayer(moveTransform, playerTransform, playerCenterHeight, obstacleLayerMask))
        {
            hasBittenThisLunge = true;
            Debug.Log($"<color=red><b>[SharkAI] Bite hit! -{attackDamage} HP</b></color>", this);
            playerTransform.SendMessage("TakeDamage", (float)attackDamage, SendMessageOptions.DontRequireReceiver);

            Vector3 bitePos = SharkPlayerSensor.GetPlayerCenter(playerTransform, playerCenterHeight);
            PlayBiteCrunchAudio(bitePos);
            OnBiteHit?.Invoke(bitePos);
        }

        if (lungeTimer <= 0f)
        {
            SwitchState(SharkState.Chase);
            repositionTimer = 0.8f;
        }
    }

    private void SwitchState(SharkState newState)
    {
        if (currentState == newState) return;
        SharkState previousState = currentState;
        currentState = newState;

        switch (currentState)
        {
            case SharkState.Patrol:
                PickNewPatrolTarget();
                break;

            case SharkState.Chase:
                lostSightTimer = 0f;
                Debug.Log("<color=yellow><b>[SharkAI] Player spotted in water! Chasing player.</b></color>", this);
                break;

            case SharkState.Attack:
                Debug.Log("<color=red><b>[SharkAI] Bite Attack Lunge!</b></color>", this);
                lungeTimer = lungeDuration;
                attackCooldownTimer = attackCooldown;
                hasBittenThisLunge = false;
                if (sharkAnimator != null)
                {
                    sharkAnimator.SetTrigger(BiteHash);
                }
                break;
        }

        OnStateChanged?.Invoke(previousState, currentState);
    }

    private void ActivateShark()
    {
        Transform moveTransform = ActiveMoveTransform;
        isActive = true;
        rigSetup.SetVisible(true);

        SharkWaterSettings waterSettings = BuildWaterSettings();
        SharkWaterNavigator.GetSafeVerticalBand(
            moveTransform.position, waterBody, waterLevelTransform, waterSettings,
            rigSetup.BodyHalfHeight, obstacleLayerMask, out float minY, out float maxY);

        Vector3 pos = moveTransform.position;
        pos.y = (minY <= maxY) ? Mathf.Lerp(minY, maxY, 0.4f) : (minY + maxY) * 0.5f;
        moveTransform.position = pos;
        locomotion.ResetPositionTracking(pos);

        SwitchState(SharkState.Patrol);
        PickNewPatrolTarget();
        Debug.Log($"[SharkAI] Water is {SharkWaterNavigator.GetWaterDepth(ref waterBody):F1}m deep. Shark is now active.", this);
    }

    #endregion

    #region Public API

    /// <summary>
    /// Computes a new patrol target strictly inside the water's safe volume or along waypoints.
    /// </summary>
    public void PickNewPatrolTarget()
    {
        retargetTimer = retargetInterval;
        SharkWaterSettings waterSettings = BuildWaterSettings();
        waterNavigator.PickNewPatrolTarget(
            ActiveMoveTransform,
            waterBody,
            waterLevelTransform,
            waterSettings,
            rigSetup.BodyHalfHeight,
            obstacleLayerMask,
            useRandomWander,
            waypoints
        );
    }

    /// <summary>
    /// Gets the world Y coordinate of the water surface.
    /// </summary>
    public float GetWaterLevel()
    {
        return SharkWaterNavigator.GetWaterLevel(waterBody, waterLevelTransform, waterSurfaceY);
    }

    /// <summary>
    /// Gets the maximum allowed Y coordinate for the shark's center to ensure it stays submerged.
    /// </summary>
    public float GetMaxAllowedY()
    {
        return SharkWaterNavigator.GetMaxAllowedY(waterBody, waterLevelTransform, waterSurfaceY, surfaceMargin);
    }

    /// <summary>
    /// Checks whether the player is currently submerged or swimming in the water.
    /// </summary>
    public bool IsPlayerInWater()
    {
        return SharkWaterNavigator.IsPlayerInWater(playerTransform, waterBody, waterLevelTransform, waterSurfaceY, playerWaterTolerance);
    }

    #endregion

    #region Settings Builders

    private SharkWaterSettings BuildWaterSettings()
    {
        return new SharkWaterSettings(
            marginXZ,
            floorMargin,
            surfaceMargin,
            minPatrolDepth,
            maxPatrolDepth,
            waterSurfaceY,
            playerWaterTolerance
        );
    }

    private SharkMovementSettings BuildMovementSettings()
    {
        return new SharkMovementSettings(
            rigSetup.BodyLength,
            minTurnRadiusMultiplier,
            speedAcceleration,
            bankAmount,
            bankSmoothTime,
            turnSmoothTime,
            allowPitchTilt,
            maxPitchAngle,
            pitchStrength,
            pitchSmoothTime,
            drawDebugRays
        );
    }

    private void UpdateAnimator()
    {
        if (sharkAnimator == null) return;
        float animSpeed = (currentState == SharkState.Patrol) ? patrolAnimSpeed : chaseAnimSpeed;
        sharkAnimator.SetFloat(SwimSpeedHash, animSpeed, 0.25f, Time.deltaTime);
    }

    private void UpdateThreatDroneState()
    {
        if (!isActive || Time.timeScale <= 0f)
        {
            StopThreatDroneImmediate();
            return;
        }

        float dist = float.PositiveInfinity;
        bool inRange = false;
        if (playerTransform != null && threatDroneRadius > 0f)
        {
            dist = Vector3.Distance(
                ActiveMoveTransform.position,
                SharkPlayerSensor.GetPlayerCenter(playerTransform, playerCenterHeight));
            inRange = dist <= threatDroneRadius;
        }

        bool isAggressive = currentState == SharkState.Chase || currentState == SharkState.Attack;
        bool shouldPlay = inRange && (isAggressive || patrolDroneFactor > 0f);
        float dt = Time.unscaledDeltaTime;

        if (shouldPlay)
        {
            threatDroneLingerTimer = threatDroneLingerDuration;

            float proximity = 1f - Mathf.Clamp01(dist / threatDroneRadius);
            float targetVolume = isAggressive
                ? threatDroneVolume * Mathf.Lerp(0.65f, 1.0f, proximity)
                : threatDroneVolume * patrolDroneFactor * Mathf.Lerp(0.25f, 1.0f, proximity);

            if (threatDroneBlend <= 0.001f)
            {
                currentThreatTargetVolume = targetVolume;
            }
            else
            {
                currentThreatTargetVolume = Mathf.MoveTowards(currentThreatTargetVolume, targetVolume, threatDroneVolume * 2f * dt);
            }

            float fadeInStep = threatDroneFadeInDuration > 0.01f ? dt / threatDroneFadeInDuration : 1f;
            threatDroneBlend = Mathf.MoveTowards(threatDroneBlend, 1f, fadeInStep);

            if (threatDroneSource == null && threatDroneClip != null)
            {
                threatDroneSource = gameObject.AddComponent<AudioSource>();
                threatDroneSource.playOnAwake = false;
                threatDroneSource.loop = true;
                threatDroneSource.spatialBlend = 0f;
                threatDroneSource.pitch = 1f;
                threatDroneSource.volume = 0f;
            }

            if (threatDroneSource != null)
            {
                if (threatDroneClip != null && threatDroneSource.clip == null)
                {
                    threatDroneSource.clip = threatDroneClip;
                }
                threatDroneSource.loop = true;
                threatDroneSource.pitch = 1f;
                if (threatDroneSource.clip != null && !threatDroneSource.isPlaying)
                {
                    threatDroneSource.Play();
                }

                threatDroneSource.volume = currentThreatTargetVolume * (threatDroneBlend * threatDroneBlend);
            }
        }
        else if (threatDroneSource != null)
        {
            if (threatDroneLingerTimer > 0f)
            {
                threatDroneLingerTimer -= dt;
            }
            else
            {
                float fadeOutStep = threatDroneFadeOutDuration > 0.01f ? dt / threatDroneFadeOutDuration : 1f;
                threatDroneBlend = Mathf.MoveTowards(threatDroneBlend, 0f, fadeOutStep);
                threatDroneSource.volume = currentThreatTargetVolume * (threatDroneBlend * threatDroneBlend);

                if (threatDroneBlend <= 0.001f && threatDroneSource.isPlaying)
                {
                    threatDroneSource.volume = 0f;
                    threatDroneSource.Stop();
                }
            }
        }

        SetThreatDroneActive(shouldPlay);
    }

    private void StopThreatDroneImmediate()
    {
        threatDroneBlend = 0f;
        threatDroneLingerTimer = 0f;
        currentThreatTargetVolume = 0f;

        if (threatDroneSource != null)
        {
            threatDroneSource.volume = 0f;
            if (threatDroneSource.isPlaying)
            {
                threatDroneSource.Stop();
            }
        }

        SetThreatDroneActive(false);
    }

    private void SetThreatDroneActive(bool active)
    {
        if (isThreatDroneActive == active) return;
        isThreatDroneActive = active;
        OnThreatDroneActiveChanged?.Invoke(isThreatDroneActive);
    }

    private void PlayBiteCrunchAudio(Vector3 position)
    {
        if (biteCrunchClip == null) return;

        if (sfxAudioSource != null)
        {
            sfxAudioSource.PlayOneShot(biteCrunchClip);
        }
        else
        {
            AudioSource.PlayClipAtPoint(biteCrunchClip, position);
        }
    }

    #endregion

    #region Diagnostics & Gizmos

    [ContextMenu("Run Swim Debug Checklist")]
    public void RunDebugChecklist()
    {
        SharkWaterSettings waterSettings = BuildWaterSettings();
        SharkDiagnostics.LogChecklist(
            this,
            currentState.ToString(),
            GetWaterLevel(),
            GetMaxAllowedY(),
            useRandomWander,
            waterNavigator.TargetDepthNormalized,
            CurrentPatrolTarget,
            waterSettings,
            obstacleLayerMask,
            playerTransform,
            playerTag,
            IsPlayerInWater(),
            waterBody,
            sharkAnimator
        );
    }

    private void OnDrawGizmosSelected()
    {
        SharkWaterSettings waterSettings = BuildWaterSettings();
        SharkDiagnostics.DrawSelectedGizmos(
            ActiveMoveTransform,
            drawDebugRays,
            locomotion.SmoothedDirection,
            locomotion.MinTurnRadius,
            arrivalDistance,
            CurrentPatrolTarget,
            detectionRadius,
            loseSightRadius,
            rigSetup.BodyLength,
            attackRange,
            waterBody,
            waterSettings
        );
    }

    #endregion
}
