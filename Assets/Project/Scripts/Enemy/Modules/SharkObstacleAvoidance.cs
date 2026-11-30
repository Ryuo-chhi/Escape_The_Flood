using UnityEngine;

namespace EscapeTheFlood.Enemy
{
    /// <summary>
    /// Layer 3 obstacle avoidance: initializes obstacle masks, performs forward sphere/ray casts
    /// for XZ deflection, and casts vertical rays to steer clear of floors and ceilings.
    /// </summary>
    public static class SharkObstacleAvoidance
    {
        /// <summary>
        /// Resolves the obstacle LayerMask, defaulting to "SharkObstacle" or excluding water/self layers.
        /// </summary>
        public static LayerMask ResolveObstacleLayerMask(LayerMask configuredMask, Transform moveTransform)
        {
            if (configuredMask.value != 0)
            {
                return configuredMask;
            }

            int sharkObstacleLayer = LayerMask.NameToLayer("SharkObstacle");
            if (sharkObstacleLayer != -1)
            {
                return 1 << sharkObstacleLayer;
            }

            int waterLayer = LayerMask.NameToLayer("Water");
            int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
            int sharkLayer = (moveTransform != null) ? moveTransform.gameObject.layer : 0;

            int excludeMask = 0;
            if (waterLayer != -1) excludeMask |= (1 << waterLayer);
            if (ignoreRaycast != -1) excludeMask |= (1 << ignoreRaycast);
            excludeMask |= (1 << sharkLayer);

            return ~excludeMask;
        }

        /// <summary>
        /// Checks for obstacles directly ahead on the XZ plane and computes a reflected escape direction.
        /// </summary>
        public static bool CheckForwardObstacle(
            Transform moveTransform,
            LayerMask obstacleLayerMask,
            float forwardCastRadius,
            float forwardAvoidanceDistance,
            out Vector3 avoidDirection,
            out float hitDistance)
        {
            avoidDirection = Vector3.zero;
            hitDistance = forwardAvoidanceDistance;
            if (moveTransform == null) return false;

            Vector3 origin = moveTransform.position;
            Vector3 forwardDir = moveTransform.forward;
            forwardDir.y = 0.0f;
            if (forwardDir.sqrMagnitude > 0.0001f) forwardDir.Normalize();
            else forwardDir = Vector3.forward;

            RaycastHit hitInfo;
            bool hit = (forwardCastRadius > 0.01f)
                ? Physics.SphereCast(origin, forwardCastRadius, forwardDir, out hitInfo, forwardAvoidanceDistance, obstacleLayerMask, QueryTriggerInteraction.Ignore)
                : Physics.Raycast(origin, forwardDir, out hitInfo, forwardAvoidanceDistance, obstacleLayerMask, QueryTriggerInteraction.Ignore);

            float rayDist = hit ? hitInfo.distance : forwardAvoidanceDistance;
            hitDistance = rayDist;
            Debug.DrawRay(origin, forwardDir * rayDist, hit ? Color.red : Color.green);

            if (!hit)
            {
                return false;
            }

            Vector3 normal = hitInfo.normal;
            normal.y = 0.0f;
            normal = (normal.sqrMagnitude > 0.0001f) ? normal.normalized : -forwardDir;

            Vector3 reflected = Vector3.Reflect(forwardDir, normal);
            reflected.y = 0.0f;

            if (reflected.sqrMagnitude < 0.001f)
            {
                reflected = Vector3.ProjectOnPlane(normal, Vector3.up);
            }

            // Prevent dead-lock if hitting an obstacle perfectly head-on
            if (Vector3.Dot(reflected.normalized, forwardDir) < -0.99f)
            {
                Vector3 side = Vector3.Cross(Vector3.up, normal);
                reflected = (side.sqrMagnitude > 0.001f) ? side : Vector3.right;
            }

            avoidDirection = (reflected.sqrMagnitude > 0.001f) ? reflected.normalized : -forwardDir;
            return true;
        }

        /// <summary>
        /// Blends the desired XZ goal direction with quadratic distance-weighted forward avoidance.
        /// </summary>
        public static Vector3 ComputeDesiredDirection(
            Transform moveTransform,
            Vector3 targetDirectionXZ,
            LayerMask obstacleLayerMask,
            float forwardCastRadius,
            float forwardAvoidanceDistance,
            out float obstacleCloseness)
        {
            targetDirectionXZ.y = 0.0f;
            Vector3 baseDir = (targetDirectionXZ.sqrMagnitude > 0.0001f) ? targetDirectionXZ.normalized : moveTransform.forward;
            baseDir.y = 0.0f;
            baseDir.Normalize();

            obstacleCloseness = 0.0f;

            if (CheckForwardObstacle(moveTransform, obstacleLayerMask, forwardCastRadius, forwardAvoidanceDistance, out Vector3 avoidDir, out float hitDistance))
            {
                float normalizedClose = 1.0f - Mathf.Clamp01(hitDistance / Mathf.Max(forwardAvoidanceDistance, 0.1f));
                obstacleCloseness = normalizedClose;

                float avoidWeight = normalizedClose * normalizedClose;
                Vector3 blended = Vector3.Lerp(baseDir, avoidDir, avoidWeight);
                return (blended.sqrMagnitude > 0.001f) ? blended.normalized : avoidDir;
            }

            return baseDir;
        }

        /// <summary>
        /// Casts vertical rays up/down to bias target Y and normalized patrol depth away from ceilings and floors.
        /// </summary>
        public static float ApplyVerticalAvoidance(
            Transform moveTransform,
            LayerMask obstacleLayerMask,
            float upRayDistance,
            float downRayDistance,
            float surfaceMargin,
            float floorMargin,
            float currentTargetY,
            ref float targetDepthNormalized,
            float minPatrolDepth,
            float maxPatrolDepth,
            float dt)
        {
            if (moveTransform == null) return currentTargetY;

            Vector3 origin = moveTransform.position;
            float targetY = currentTargetY;

            bool upHit = Physics.Raycast(origin, Vector3.up, out RaycastHit upHitInfo, upRayDistance, obstacleLayerMask, QueryTriggerInteraction.Ignore);
            Debug.DrawRay(origin, Vector3.up * (upHit ? upHitInfo.distance : upRayDistance), upHit ? Color.red : Color.cyan);

            if (upHit)
            {
                targetY = Mathf.Min(targetY, upHitInfo.point.y - surfaceMargin);
                targetDepthNormalized = Mathf.Max(minPatrolDepth, targetDepthNormalized - 0.4f * dt);
            }

            bool downHit = Physics.Raycast(origin, Vector3.down, out RaycastHit downHitInfo, downRayDistance, obstacleLayerMask, QueryTriggerInteraction.Ignore);
            Debug.DrawRay(origin, Vector3.down * (downHit ? downHitInfo.distance : downRayDistance), downHit ? Color.red : Color.yellow);

            if (downHit)
            {
                targetY = Mathf.Max(targetY, downHitInfo.point.y + floorMargin);
                targetDepthNormalized = Mathf.Min(maxPatrolDepth, targetDepthNormalized + 0.4f * dt);
            }

            return targetY;
        }
    }
}
