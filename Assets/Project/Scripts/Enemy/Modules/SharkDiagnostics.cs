using UnityEngine;
using EscapeTheFlood.Water;

namespace EscapeTheFlood.Enemy
{
    /// <summary>
    /// Scene gizmos and Console diagnostic checklist helpers for SharkAI.
    /// </summary>
    public static class SharkDiagnostics
    {
        /// <summary>
        /// Logs a full swim & setup diagnostic summary to the Unity Console.
        /// </summary>
        public static void LogChecklist(
            Object context,
            string stateName,
            float waterLevel,
            float maxAllowedY,
            bool useRandomWander,
            float targetDepthNormalized,
            Vector3 currentPatrolTarget,
            in SharkWaterSettings waterSettings,
            LayerMask obstacleLayerMask,
            Transform playerTransform,
            string playerTag,
            bool isPlayerInWater,
            WaterBody waterBody,
            Animator sharkAnimator)
        {
            Debug.Log("<color=cyan><b>[SharkAI] === SHARK SWIM DIAGNOSTIC CHECKLIST ===</b></color>", context);
            Debug.Log($"[SharkAI] Current State: {stateName} | Water Surface Y: {waterLevel:F2} | Max Allowed Y: {maxAllowedY:F2}", context);
            Debug.Log($"[SharkAI] Random Wander: {useRandomWander} | Depth Target: {targetDepthNormalized:P0} | Current Target: {currentPatrolTarget}", context);
            Debug.Log($"[SharkAI] Margins -> XZ: {waterSettings.MarginXZ:F1}, Floor: {waterSettings.FloorMargin:F1}, Surface: {waterSettings.SurfaceMargin:F1}", context);
            Debug.Log($"[SharkAI] Obstacle LayerMask Value: {obstacleLayerMask.value}", context);

            if (playerTransform != null)
            {
                Debug.Log($"[SharkAI] Player found: '{playerTransform.name}' (In Water: {isPlayerInWater})", playerTransform);
            }
            else
            {
                Debug.LogWarning($"[SharkAI] No GameObject with tag '{playerTag}' currently found in scene.", context);
            }

            if (waterBody != null)
            {
                Debug.Log($"[SharkAI] WaterBody active: '{waterBody.name}' (Rising: {waterBody.IsRising}, RiseSpeed: {waterBody.RiseSpeed:F2}, FloorY: {waterBody.FloorY:F2}, MaxHeight: {waterBody.MaxHeight:F2})", waterBody);
            }

            if (sharkAnimator != null)
            {
                string controllerName = sharkAnimator.runtimeAnimatorController != null
                    ? sharkAnimator.runtimeAnimatorController.name
                    : "NONE";
                Debug.Log($"[SharkAI] Animator ACTIVE on '{sharkAnimator.gameObject.name}' (Controller: {controllerName}).", sharkAnimator);
            }

            Debug.Log("<color=cyan><b>[SharkAI] === DIAGNOSTIC CHECKLIST COMPLETE ===</b></color>", context);
        }

        /// <summary>
        /// Draws Scene-view selection gizmos for steering, targets, detection/attack ranges, and safe volume.
        /// </summary>
        public static void DrawSelectedGizmos(
            Transform moveTransform,
            bool drawDebugRays,
            Vector3 smoothedDirection,
            float minTurnRadius,
            float arrivalDistance,
            Vector3 currentPatrolTarget,
            float detectionRadius,
            float loseSightRadius,
            float bodyLength,
            float attackRange,
            WaterBody waterBody,
            in SharkWaterSettings waterSettings)
        {
            if (moveTransform == null) return;

            Gizmos.color = Color.blue;
            Gizmos.DrawRay(moveTransform.position, moveTransform.forward * 3.5f);

            if (drawDebugRays)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawRay(moveTransform.position, smoothedDirection * 3.5f);

                Gizmos.color = new Color(0f, 1f, 1f, 0.35f);
                Gizmos.DrawWireSphere(moveTransform.position, minTurnRadius);
            }

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(moveTransform.position, arrivalDistance);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(currentPatrolTarget, 0.6f);
            Gizmos.DrawLine(moveTransform.position, currentPatrolTarget);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(moveTransform.position, detectionRadius);

            Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
            Gizmos.DrawWireSphere(moveTransform.position, loseSightRadius);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(moveTransform.position + moveTransform.forward * (bodyLength * 0.45f), attackRange);

            if (waterBody != null)
            {
                Bounds wb = waterBody.GetWaterBounds();
                Gizmos.color = new Color(0f, 0.7f, 1f, 0.25f);
                Gizmos.DrawWireCube(wb.center, wb.size);

                float minX = wb.min.x + waterSettings.MarginXZ;
                float maxX = wb.max.x - waterSettings.MarginXZ;
                float minZ = wb.min.z + waterSettings.MarginXZ;
                float maxZ = wb.max.z - waterSettings.MarginXZ;
                float minY = wb.min.y + waterSettings.FloorMargin;
                float maxY = waterBody.CurrentWaterY - waterSettings.SurfaceMargin;

                Vector3 safeCenter = new Vector3(
                    (minX + maxX) * 0.5f,
                    (minY + maxY) * 0.5f,
                    (minZ + maxZ) * 0.5f
                );
                Vector3 safeSize = new Vector3(
                    Mathf.Max(0.5f, maxX - minX),
                    Mathf.Max(0.5f, maxY - minY),
                    Mathf.Max(0.5f, maxZ - minZ)
                );

                Gizmos.color = new Color(0.1f, 1f, 0.3f, 0.6f);
                Gizmos.DrawWireCube(safeCenter, safeSize);
            }
        }
    }
}
