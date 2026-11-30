using UnityEngine;

namespace EscapeTheFlood.Enemy
{
    /// <summary>
    /// Parameters controlling fish-like turning, banking, pitch tilt, and forward propulsion.
    /// </summary>
    public readonly struct SharkMovementSettings
    {
        public readonly float BodyLength;
        public readonly float MinTurnRadiusMultiplier;
        public readonly float SpeedAcceleration;
        public readonly float BankAmount;
        public readonly float BankSmoothTime;
        public readonly float TurnSmoothTime;
        public readonly bool AllowPitchTilt;
        public readonly float MaxPitchAngle;
        public readonly float PitchStrength;
        public readonly float PitchSmoothTime;
        public readonly bool DrawDebugRays;

        public SharkMovementSettings(
            float bodyLength,
            float minTurnRadiusMultiplier,
            float speedAcceleration,
            float bankAmount,
            float bankSmoothTime,
            float turnSmoothTime,
            bool allowPitchTilt,
            float maxPitchAngle,
            float pitchStrength,
            float pitchSmoothTime,
            bool drawDebugRays)
        {
            BodyLength = bodyLength;
            MinTurnRadiusMultiplier = minTurnRadiusMultiplier;
            SpeedAcceleration = speedAcceleration;
            BankAmount = bankAmount;
            BankSmoothTime = bankSmoothTime;
            TurnSmoothTime = turnSmoothTime;
            AllowPitchTilt = allowPitchTilt;
            MaxPitchAngle = maxPitchAngle;
            PitchStrength = pitchStrength;
            PitchSmoothTime = pitchSmoothTime;
            DrawDebugRays = drawDebugRays;
        }
    }

    /// <summary>
    /// Executes fish-like XZ steering (zero sideways slip, turn-radius clamping, speed adaptation),
    /// banking roll, vertical depth lerping, pitch tilt, and attack lunge motion.
    /// </summary>
    public class SharkLocomotion
    {
        public float CurrentTurn { get; private set; }
        public float MinTurnRadius { get; private set; } = 2.16f;
        public Vector3 SmoothedDirection { get; private set; } = Vector3.forward;
        public Vector3 MeasuredVelocity { get; private set; }

        private Quaternion headingRotation = Quaternion.identity;
        private float previousHeadingYaw;
        private float turnVelocity;
        private float currentBank;
        private float bankVelocity;
        private float currentPitch;
        private float pitchVelocity;
        private float verticalVelocity;
        private float currentMoveSpeed = 3.0f;
        private Vector3 previousPosition;

        /// <summary>
        /// Initializes orientation, speed, turn radius, and velocity tracking from the starting transform.
        /// </summary>
        public void Initialize(Transform moveTransform, float initialSpeed, float bodyLength, float minTurnRadiusMultiplier)
        {
            headingRotation = moveTransform.rotation;
            previousHeadingYaw = moveTransform.eulerAngles.y;
            currentMoveSpeed = initialSpeed;
            previousPosition = moveTransform.position;

            Vector3 initForward = moveTransform.forward;
            initForward.y = 0.0f;
            SmoothedDirection = (initForward.sqrMagnitude > 0.001f) ? initForward.normalized : Vector3.forward;

            UpdateMinTurnRadius(bodyLength, minTurnRadiusMultiplier);
        }

        /// <summary>
        /// Resets velocity position tracking after an external position snap (e.g. activation).
        /// </summary>
        public void ResetPositionTracking(Vector3 worldPos)
        {
            previousPosition = worldPos;
        }

        /// <summary>
        /// Recomputes minimum turning radius from body length and multiplier.
        /// </summary>
        public void UpdateMinTurnRadius(float bodyLength, float minTurnRadiusMultiplier)
        {
            MinTurnRadius = bodyLength * Mathf.Max(minTurnRadiusMultiplier, 0.2f);
        }

        /// <summary>
        /// Exponentially Slerps the smoothed XZ steering direction toward rawDesiredDirection.
        /// </summary>
        public void UpdateSmoothedDirection(Vector3 rawDesiredDirection, float directionSmoothTime, float dt)
        {
            rawDesiredDirection.y = 0.0f;
            if (rawDesiredDirection.sqrMagnitude < 0.0001f) return;
            rawDesiredDirection.Normalize();

            if (SmoothedDirection.sqrMagnitude < 0.001f)
            {
                SmoothedDirection = rawDesiredDirection;
            }
            else
            {
                float slerpFactor = 1.0f - Mathf.Exp(-dt / Mathf.Max(directionSmoothTime, 0.05f));
                SmoothedDirection = Vector3.Slerp(SmoothedDirection, rawDesiredDirection, slerpFactor).normalized;
            }
        }

        /// <summary>
        /// Moves the shark along its forward vector with turn-limited yaw, speed adaptation,
        /// banking roll, and pitch tilt.
        /// </summary>
        public void ExecuteFishMovement(
            Transform moveTransform,
            Transform sharkModel,
            Quaternion initialModelLocalRotation,
            Rigidbody rootRb,
            in SharkMovementSettings settings,
            float targetCruiseSpeed,
            float targetMinSpeed,
            float minTurnRateDeg,
            float rawDeltaTime)
        {
            float dt = Mathf.Max(rawDeltaTime, 0.0001f);
            UpdateMinTurnRadius(settings.BodyLength, settings.MinTurnRadiusMultiplier);

            Vector3 forwardXZ = moveTransform.forward;
            forwardXZ.y = 0.0f;
            forwardXZ = (forwardXZ.sqrMagnitude > 0.0001f) ? forwardXZ.normalized : Vector3.forward;

            float turnAngle = Vector3.Angle(forwardXZ, SmoothedDirection);
            float straightFactor = Mathf.Clamp01(1.0f - (turnAngle / 90.0f));
            float desiredSpeed = Mathf.Lerp(targetMinSpeed, targetCruiseSpeed, straightFactor);

            currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, desiredSpeed, settings.SpeedAcceleration * dt);

            float effectiveRadius = Mathf.Max(MinTurnRadius, 0.3f);
            float maxTurnRateDeg = Mathf.Max((currentMoveSpeed / effectiveRadius) * Mathf.Rad2Deg, minTurnRateDeg);

            Quaternion targetRotation = Quaternion.LookRotation(SmoothedDirection, Vector3.up);
            headingRotation = Quaternion.RotateTowards(headingRotation, targetRotation, maxTurnRateDeg * dt);

            float currentYaw = headingRotation.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(previousHeadingYaw, currentYaw);
            previousHeadingYaw = currentYaw;

            float angularVelocity = yawDelta / dt;
            float normalizedTurn = Mathf.Clamp(angularVelocity / Mathf.Max(maxTurnRateDeg, 1.0f), -1.0f, 1.0f);
            CurrentTurn = Mathf.SmoothDamp(CurrentTurn, normalizedTurn, ref turnVelocity, Mathf.Max(settings.TurnSmoothTime, 0.01f));

            float targetBankAngle = Mathf.Clamp(-CurrentTurn * settings.BankAmount, -35.0f, 35.0f);
            currentBank = Mathf.SmoothDamp(currentBank, targetBankAngle, ref bankVelocity, settings.BankSmoothTime);

            float targetPitchAngle = settings.AllowPitchTilt
                ? Mathf.Clamp(-verticalVelocity * settings.PitchStrength, -settings.MaxPitchAngle, settings.MaxPitchAngle)
                : 0.0f;
            currentPitch = Mathf.SmoothDamp(currentPitch, targetPitchAngle, ref pitchVelocity, settings.PitchSmoothTime);

            moveTransform.rotation = headingRotation;
            Quaternion visualTilt = Quaternion.Euler(currentPitch, 0.0f, currentBank);
            if (sharkModel != null && sharkModel != moveTransform)
            {
                sharkModel.localRotation = visualTilt * initialModelLocalRotation;
            }
            else
            {
                moveTransform.rotation = headingRotation * visualTilt;
            }

            moveTransform.position += moveTransform.forward * (currentMoveSpeed * dt);
            SyncVelocityAndDebug(moveTransform, rootRb, currentMoveSpeed, dt, settings.DrawDebugRays);
        }

        /// <summary>
        /// Executes the forward attack lunge burst with slight XZ homing toward targetPos.
        /// </summary>
        public void ExecuteLungeMovement(
            Transform moveTransform,
            Rigidbody rootRb,
            Vector3? targetPos,
            float lungeSpeed,
            bool drawDebugRays,
            float rawDeltaTime)
        {
            float dt = Mathf.Max(rawDeltaTime, 0.0001f);

            if (targetPos.HasValue)
            {
                Vector3 toTargetXZ = targetPos.Value - moveTransform.position;
                toTargetXZ.y = 0f;
                if (toTargetXZ.sqrMagnitude > 0.01f)
                {
                    headingRotation = Quaternion.RotateTowards(
                        headingRotation,
                        Quaternion.LookRotation(toTargetXZ.normalized, Vector3.up),
                        120f * dt
                    );
                    moveTransform.rotation = headingRotation;
                }
            }

            moveTransform.position += moveTransform.forward * (lungeSpeed * dt);
            SyncVelocityAndDebug(moveTransform, rootRb, lungeSpeed, dt, drawDebugRays);
        }

        /// <summary>
        /// Smoothly lerps the shark's Y coordinate toward targetY and updates verticalVelocity for pitch tilt.
        /// </summary>
        public void UpdateDepth(Transform moveTransform, float targetY, float depthLerpSpeed, float rawDeltaTime)
        {
            Vector3 pos = moveTransform.position;
            float prevY = pos.y;
            float newY = Mathf.Lerp(pos.y, targetY, depthLerpSpeed * rawDeltaTime);
            pos.y = newY;
            moveTransform.position = pos;

            float dt = Mathf.Max(rawDeltaTime, 0.0001f);
            verticalVelocity = (newY - prevY) / dt;
        }

        private void SyncVelocityAndDebug(Transform moveTransform, Rigidbody rootRb, float speed, float dt, bool drawDebugRays)
        {
            if (rootRb != null && !rootRb.isKinematic)
            {
#if UNITY_6000_0_OR_NEWER
                rootRb.linearVelocity = moveTransform.forward * speed;
#else
                rootRb.velocity = moveTransform.forward * speed;
#endif
            }

            Vector3 currentPos = moveTransform.position;
            MeasuredVelocity = (currentPos - previousPosition) / dt;
            previousPosition = currentPos;

            if (drawDebugRays)
            {
                Debug.DrawRay(moveTransform.position, moveTransform.forward * 3.0f, Color.cyan);
                Debug.DrawRay(moveTransform.position + Vector3.up * 0.05f, MeasuredVelocity, Color.yellow);
            }
        }
    }
}
