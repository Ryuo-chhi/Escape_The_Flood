using UnityEngine;
using EscapeTheFlood.Water;

namespace EscapeTheFlood.Enemy
{
    /// <summary>
    /// Configuration for water boundaries, safe volume margins, and patrol depth limits.
    /// </summary>
    public readonly struct SharkWaterSettings
    {
        public readonly float MarginXZ;
        public readonly float FloorMargin;
        public readonly float SurfaceMargin;
        public readonly float MinPatrolDepth;
        public readonly float MaxPatrolDepth;
        public readonly float WaterSurfaceY;
        public readonly float PlayerWaterTolerance;

        public SharkWaterSettings(
            float marginXZ,
            float floorMargin,
            float surfaceMargin,
            float minPatrolDepth,
            float maxPatrolDepth,
            float waterSurfaceY,
            float playerWaterTolerance)
        {
            MarginXZ = marginXZ;
            FloorMargin = floorMargin;
            SurfaceMargin = surfaceMargin;
            MinPatrolDepth = minPatrolDepth;
            MaxPatrolDepth = maxPatrolDepth;
            WaterSurfaceY = waterSurfaceY;
            PlayerWaterTolerance = playerWaterTolerance;
        }
    }

    /// <summary>
    /// Manages water queries, Layer 1 safe target generation (random wander & waypoints),
    /// vertical safe-band raycasting, and Layer 2 per-frame hard position clamping.
    /// </summary>
    public class SharkWaterNavigator
    {
        public Vector3 CurrentPatrolTarget { get; private set; }
        public float TargetDepthNormalized = 0.5f;
        public int CurrentWaypointIndex { get; private set; }

        /// <summary>
        /// Resolves WaterBody via WaterBody.Instance or scene lookup.
        /// </summary>
        public static WaterBody ResolveWaterBody(WaterBody assigned)
        {
            if (assigned != null) return assigned;
            return WaterBody.Instance != null ? WaterBody.Instance : Object.FindFirstObjectByType<WaterBody>();
        }

        /// <summary>
        /// Gets the world Y coordinate of the water surface.
        /// </summary>
        public static float GetWaterLevel(WaterBody waterBody, Transform waterLevelTransform, float fallbackSurfaceY)
        {
            if (waterBody != null) return waterBody.CurrentWaterY;
            if (WaterBody.Instance != null) return WaterBody.Instance.CurrentWaterY;
            return (waterLevelTransform != null) ? waterLevelTransform.position.y : fallbackSurfaceY;
        }

        /// <summary>
        /// Current water depth (surface height above the water floor).
        /// </summary>
        public static float GetWaterDepth(ref WaterBody waterBody)
        {
            if (waterBody == null) waterBody = WaterBody.Instance;
            return waterBody != null ? waterBody.CurrentHeight : 0f;
        }

        /// <summary>
        /// Maximum allowed Y coordinate for the shark's center to remain submerged.
        /// </summary>
        public static float GetMaxAllowedY(WaterBody waterBody, Transform waterLevelTransform, float fallbackSurfaceY, float surfaceMargin)
        {
            return GetWaterLevel(waterBody, waterLevelTransform, fallbackSurfaceY) - surfaceMargin;
        }

        /// <summary>
        /// Checks whether the player is currently submerged or standing in flood water.
        /// </summary>
        public static bool IsPlayerInWater(
            Transform playerTransform,
            WaterBody waterBody,
            Transform waterLevelTransform,
            float fallbackSurfaceY,
            float playerWaterTolerance)
        {
            if (playerTransform == null) return false;

            Vector3 probePos = playerTransform.position + Vector3.up * 0.05f;
            if (waterBody != null)
            {
                return waterBody.IsPositionUnderwater(probePos);
            }
            if (WaterBody.Instance != null)
            {
                return WaterBody.Instance.IsPositionUnderwater(probePos);
            }

            float waterCeiling = GetWaterLevel(null, waterLevelTransform, fallbackSurfaceY) + playerWaterTolerance;
            return playerTransform.position.y <= waterCeiling;
        }

        /// <summary>
        /// Computes the vertical world-Y band [minY, maxY] the shark's center may occupy at its current XZ,
        /// staying above the local floor/water bottom and below both the local ceiling and water surface.
        /// </summary>
        public static void GetSafeVerticalBand(
            Vector3 position,
            WaterBody waterBody,
            Transform waterLevelTransform,
            in SharkWaterSettings settings,
            float bodyHalfHeight,
            LayerMask obstacleLayerMask,
            out float minY,
            out float maxY)
        {
            float surface = GetWaterLevel(waterBody, waterLevelTransform, settings.WaterSurfaceY);
            minY = (waterBody != null ? waterBody.FloorY : surface - 50f) + settings.FloorMargin;
            maxY = surface - settings.SurfaceMargin;

            const float probeDistance = 60f;

            if (Physics.Raycast(position, Vector3.down, out RaycastHit floorHit, probeDistance, obstacleLayerMask, QueryTriggerInteraction.Ignore))
            {
                minY = Mathf.Max(minY, floorHit.point.y + Mathf.Max(settings.FloorMargin, bodyHalfHeight));
            }

            if (Physics.Raycast(position, Vector3.up, out RaycastHit ceilingHit, probeDistance, obstacleLayerMask, QueryTriggerInteraction.Ignore))
            {
                maxY = Mathf.Min(maxY, ceilingHit.point.y - (bodyHalfHeight + 0.2f));
            }
        }

        /// <summary>
        /// Layer 1: Computes a new patrol target strictly inside the safe water bounds or along waypoints.
        /// </summary>
        public void PickNewPatrolTarget(
            Transform moveTransform,
            WaterBody waterBody,
            Transform waterLevelTransform,
            in SharkWaterSettings settings,
            float bodyHalfHeight,
            LayerMask obstacleLayerMask,
            bool useRandomWander,
            Transform[] waypoints)
        {
            // 1. Random wander within WaterBody volume
            if (useRandomWander && waterBody != null)
            {
                Bounds b = waterBody.GetWaterBounds();
                ComputeSafeHorizontalRange(b.min.x, b.max.x, settings.MarginXZ, out float minX, out float maxX);
                ComputeSafeHorizontalRange(b.min.z, b.max.z, settings.MarginXZ, out float minZ, out float maxZ);

                float randX = Random.Range(minX, maxX);
                float randZ = Random.Range(minZ, maxZ);

                TargetDepthNormalized = Random.Range(settings.MinPatrolDepth, settings.MaxPatrolDepth);
                float targetY = GetCurrentPatrolTargetY(moveTransform, waterBody, waterLevelTransform, settings, bodyHalfHeight, obstacleLayerMask);

                CurrentPatrolTarget = new Vector3(randX, targetY, randZ);
                return;
            }

            // 2. Fallback to waypoints if random wander is disabled
            if (!useRandomWander && waypoints != null && waypoints.Length > 0)
            {
                CurrentWaypointIndex = (CurrentWaypointIndex + 1) % waypoints.Length;
                if (waypoints[CurrentWaypointIndex] != null)
                {
                    CurrentPatrolTarget = waypoints[CurrentWaypointIndex].position;
                    if (waterBody != null)
                    {
                        float bot = waterBody.FloorY + settings.FloorMargin;
                        float top = GetMaxAllowedY(waterBody, waterLevelTransform, settings.WaterSurfaceY, settings.SurfaceMargin);
                        TargetDepthNormalized = (top > bot) ? Mathf.Clamp01((CurrentPatrolTarget.y - bot) / (top - bot)) : 0.5f;
                    }
                    return;
                }
            }

            // 3. Fallback forward target if no WaterBody or waypoints
            TargetDepthNormalized = Random.Range(settings.MinPatrolDepth, settings.MaxPatrolDepth);
            CurrentPatrolTarget = moveTransform.position + moveTransform.forward * 10f;
        }

        /// <summary>
        /// Evaluates the current world Y patrol target depth within the local safe vertical band.
        /// </summary>
        public float GetCurrentPatrolTargetY(
            Transform moveTransform,
            WaterBody waterBody,
            Transform waterLevelTransform,
            in SharkWaterSettings settings,
            float bodyHalfHeight,
            LayerMask obstacleLayerMask)
        {
            if (waterBody != null)
            {
                GetSafeVerticalBand(moveTransform.position, waterBody, waterLevelTransform, settings, bodyHalfHeight, obstacleLayerMask, out float minY, out float maxY);

                if (minY < maxY)
                {
                    return Mathf.Lerp(minY, maxY, TargetDepthNormalized);
                }
                return (minY + maxY) * 0.5f;
            }

            return GetMaxAllowedY(waterBody, waterLevelTransform, settings.WaterSurfaceY, settings.SurfaceMargin);
        }

        /// <summary>
        /// Layer 2: Hard-clamps the shark's position every frame to safe X, Y, Z water bounds.
        /// </summary>
        public static void HardClampPositionToSafeBounds(
            Transform moveTransform,
            WaterBody waterBody,
            Transform waterLevelTransform,
            in SharkWaterSettings settings,
            float bodyHalfHeight,
            LayerMask obstacleLayerMask,
            float dt)
        {
            if (moveTransform == null) return;

            Vector3 pos = moveTransform.position;

            if (waterBody != null)
            {
                Bounds b = waterBody.GetWaterBounds();
                ComputeSafeHorizontalRange(b.min.x, b.max.x, settings.MarginXZ, out float minX, out float maxX);
                ComputeSafeHorizontalRange(b.min.z, b.max.z, settings.MarginXZ, out float minZ, out float maxZ);

                GetSafeVerticalBand(pos, waterBody, waterLevelTransform, settings, bodyHalfHeight, obstacleLayerMask, out float minY, out float maxY);

                pos.x = Mathf.Clamp(pos.x, minX, maxX);
                pos.z = Mathf.Clamp(pos.z, minZ, maxZ);

                if (pos.y < minY)
                {
                    pos.y = Mathf.MoveTowards(pos.y, minY, 3.0f * dt);
                }
                if (pos.y > maxY)
                {
                    pos.y = maxY;
                }
            }
            else
            {
                float waterY = (waterLevelTransform != null) ? waterLevelTransform.position.y : settings.WaterSurfaceY;
                float maxY = waterY - settings.SurfaceMargin;
                if (pos.y > maxY) pos.y = maxY;
            }

            moveTransform.position = pos;
        }

        private static void ComputeSafeHorizontalRange(float boundMin, float boundMax, float margin, out float min, out float max)
        {
            min = boundMin + margin;
            max = boundMax - margin;
            if (min > max)
            {
                float mid = (boundMin + boundMax) * 0.5f;
                min = mid;
                max = mid;
            }
        }
    }
}
