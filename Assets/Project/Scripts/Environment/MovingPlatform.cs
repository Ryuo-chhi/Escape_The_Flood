using UnityEngine;

namespace EscapeTheFlood.Environment
{
    /// <summary>
    /// MovingPlatform: Moves back and forth and carries the player standing on it.
    /// </summary>
    [DefaultExecutionOrder(-50)] // Runs before PlayerMovement
    public class MovingPlatform : MonoBehaviour
    {
        [Tooltip("How far the platform moves from its start position.")]
        [SerializeField] private Vector3 travel = new Vector3(4f, 0f, 0f);

        [Tooltip("Seconds to move from one end to the other.")]
        [SerializeField] private float travelTime = 3f;

        private Vector3 startPosition;
        private float timer;
        private CharacterController player;

        private void Start()
        {
            startPosition = transform.position;
            player = GameObject.FindGameObjectWithTag("Player").GetComponent<CharacterController>();
        }

        private void Update()
        {
            bool playerOnTop = IsPlayerOnTop();

            timer += Time.deltaTime;
            float t = Mathf.PingPong(timer / travelTime, 1f);
            Vector3 newPosition = startPosition + travel * Mathf.SmoothStep(0f, 1f, t);
            Vector3 movement = newPosition - transform.position;
            transform.position = newPosition;

            if (playerOnTop)
            {
                // Small push down keeps the player grounded
                Physics.SyncTransforms();
                player.Move(movement + Vector3.down * 0.05f);
            }
        }

        private bool IsPlayerOnTop()
        {
            if (player == null || !player.enabled || !player.isGrounded) return false;

            Vector3 feet = player.bounds.center + Vector3.down * player.bounds.extents.y;
            Vector3 size = transform.localScale;
            float top = transform.position.y + size.y / 2f;
            float edge = player.bounds.extents.x;

            return Mathf.Abs(feet.y - top) < 0.3f
                && Mathf.Abs(feet.x - transform.position.x) < size.x / 2f + edge
                && Mathf.Abs(feet.z - transform.position.z) < size.z / 2f + edge;
        }
    }
}
