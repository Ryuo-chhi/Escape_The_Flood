using UnityEngine;
using EscapeTheFlood.Player;

namespace EscapeTheFlood.Enemy
{
    /// <summary>
    /// Handles player discovery, mouth/body-center geometry, facing checks, and line-of-sight queries.
    /// </summary>
    public static class SharkPlayerSensor
    {
        /// <summary>
        /// Locates the player Transform via PlayerMovement first, falling back to tag lookup.
        /// </summary>
        public static Transform FindPlayer(string playerTag)
        {
            PlayerMovement playerMovement = PlayerMovement.Instance;
            if (playerMovement == null)
            {
                playerMovement = Object.FindFirstObjectByType<PlayerMovement>();
            }
            if (playerMovement != null)
            {
                return playerMovement.transform;
            }

            if (!string.IsNullOrEmpty(playerTag))
            {
                GameObject playerObj = GameObject.FindWithTag(playerTag);
                if (playerObj != null)
                {
                    return playerObj.transform;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns the player's body center in world space, scaled by lossyScale.y.
        /// </summary>
        public static Vector3 GetPlayerCenter(Transform playerTransform, float playerCenterHeight)
        {
            return playerTransform.position + Vector3.up * (playerCenterHeight * Mathf.Max(0.1f, playerTransform.lossyScale.y));
        }

        /// <summary>
        /// Returns the approximate world position of the shark's mouth.
        /// </summary>
        public static Vector3 GetMouthPosition(Transform moveTransform, float bodyLength)
        {
            return moveTransform.position + moveTransform.forward * (bodyLength * 0.45f);
        }

        /// <summary>
        /// Distance from the shark's mouth to the player's body center.
        /// </summary>
        public static float GetMouthDistanceToPlayer(
            Transform moveTransform,
            float bodyLength,
            Transform playerTransform,
            float playerCenterHeight)
        {
            return Vector3.Distance(
                GetMouthPosition(moveTransform, bodyLength),
                GetPlayerCenter(playerTransform, playerCenterHeight)
            );
        }

        /// <summary>
        /// True when the shark's XZ forward vector faces the player within maxAngle degrees.
        /// </summary>
        public static bool IsFacingPlayer(Transform moveTransform, Vector3 playerCenter, float maxAngle)
        {
            Vector3 toPlayer = playerCenter - moveTransform.position;
            toPlayer.y = 0f;
            Vector3 forward = moveTransform.forward;
            forward.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f) return true;
            return Vector3.Angle(forward, toPlayer) <= maxAngle;
        }

        /// <summary>
        /// True when no obstacle blocks the line between the shark and the player's body center.
        /// </summary>
        public static bool HasLineOfSightToPlayer(
            Transform moveTransform,
            Transform playerTransform,
            float playerCenterHeight,
            LayerMask obstacleLayerMask)
        {
            if (playerTransform == null) return false;
            return !Physics.Linecast(
                moveTransform.position,
                GetPlayerCenter(playerTransform, playerCenterHeight),
                obstacleLayerMask,
                QueryTriggerInteraction.Ignore
            );
        }
    }
}
