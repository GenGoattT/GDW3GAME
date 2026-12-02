using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Project.Combat;

namespace Project.Player
{
    // shakes the camera when the player gets hit and restarts the level when they die
    [RequireComponent(typeof(Health))]
    public class PlayerDeath : MonoBehaviour
    {
        public float restartDelay = 1.5f;
        public float hitShakeStrength = 0.25f;
        public float hitShakeTime = 0.15f;
        public float deathShakeStrength = 0.6f;

        private Health health;
        private PlayerMovement movement;
        private WeaponManager weapons;
        private PlayerCamera playerCamera;

        private void Awake()
        {
            health = GetComponent<Health>();
            movement = GetComponent<PlayerMovement>();
            weapons = GetComponentInChildren<WeaponManager>();
            playerCamera = GetComponentInChildren<PlayerCamera>();

            // the player heals by fighting up close
            if (GetComponent<BloodHeal>() == null) gameObject.AddComponent<BloodHeal>();
        }

        private void OnEnable()
        {
            health.Damaged += HandleDamaged;
            health.Died += HandleDied;
        }

        private void OnDisable()
        {
            health.Damaged -= HandleDamaged;
            health.Died -= HandleDied;
        }

        // small shake on hit
        private void HandleDamaged(float amount, Vector3 hitPoint, Vector3 hitDirection)
        {
            if (playerCamera != null) playerCamera.Shake(hitShakeStrength, hitShakeTime);
        }

        // turn off controls and wait before restarting
        private void HandleDied()
        {
            //Debug.Log("player died");
            if (movement != null) movement.enabled = false;
            if (weapons != null) weapons.enabled = false;
            if (playerCamera != null) playerCamera.Shake(deathShakeStrength, restartDelay * 0.5f);

            StartCoroutine(RestartRoutine());
        }

        // reload the current scene
        private IEnumerator RestartRoutine()
        {
            yield return new WaitForSecondsRealtime(restartDelay);

            Time.timeScale = 1f;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
