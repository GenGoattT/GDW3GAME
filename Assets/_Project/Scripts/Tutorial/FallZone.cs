using Project.Player;
using UnityEngine;

namespace Project.Tutorial
{
    // if the player falls in here they get put back at the respawn point or last checkpoint
    public class FallZone : PlayerZone
    {
        public Transform respawnPoint;
        public bool useLastCheckpoint = true;
        public float shake = 0.3f;

        private PlayerMovement player;

        protected override Color GizmoColor { get { return new Color(1f, 0.25f, 0.25f); } }

        protected override void OnPlayerEntered()
        {
            //Debug.Log("player entered " + name);
            if (player == null) player = FindFirstObjectByType<PlayerMovement>();
            if (player == null) return;

            Vector3 target;
            float yaw;
            if (!FindRespawn(out target, out yaw)) return;

            CharacterController controller = player.Controller;
            if (controller != null) controller.enabled = false;

            player.transform.position = target;
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (controller != null) controller.enabled = true;

            player.LockMovement();
            player.UnlockMovement(Vector3.zero, true);

            PlayerCamera cam = player.GetComponentInChildren<PlayerCamera>();
            if (cam != null) cam.Shake(shake, 0.2f);
        }

        // respawn point, or the last checkpoint if thats turned on
        private bool FindRespawn(out Vector3 target, out float yaw)
        {
            yaw = respawnPoint != null ? respawnPoint.eulerAngles.y : player.transform.eulerAngles.y;
            target = respawnPoint != null ? respawnPoint.position : Vector3.zero;

            if (useLastCheckpoint)
            {
                CheckpointData data = player.GetComponent<CheckpointData>();
                if (data != null && data.oldPlayerLocation != Vector3.zero)
                {
                    target = data.oldPlayerLocation + Vector3.up * 0.2f;
                    return true;
                }
            }

            return respawnPoint != null;
        }
    }
}
