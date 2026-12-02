using UnityEngine;

namespace Project.Player
{
    // first person mouse look plus all the camera juice (tilt, fov kicks, shake)
    public class PlayerCamera : MonoBehaviour
    {
        [Header("References")]
        public Transform playerBody;
        public Camera cam;

        [Header("Look")]
        public float mouseSensitivity = 2.5f;
        public float minPitch = -85f;
        public float maxPitch = 85f;

        [Header("Tilt Feel")]
        public float strafeTiltAmount = 3f;
        public float slideTiltAmount = 8f;
        public float tiltSpeed = 8f;
        public float slideTiltSpeed = 22f;

        [Header("FOV Response")]
        public float baseFov = 90f;
        public float fovAttackSpeed = 38f;
        public float fovReleaseSpeed = 7f;

        [Header("Dash FOV Punch")]
        public float dashPunchFov = 114f;
        [Range(0f, 1f)] public float dashPunchSnap = 0.75f;
        public float dashPunchHold = 0.2f;
        public float dashRecoilDip = 6f;
        public float dashRecoilTime = 0.1f;

        [Header("Slide FOV Punch")]
        public float slidePunchFov = 106f;
        [Range(0f, 1f)] public float slidePunchSnap = 0.7f;
        public float slidePunchHold = 0.14f;
        public float slideSustainFov = 98f;

        [Header("Wall Jump Punch")]
        public float wallJumpPunchFov = 110f;
        [Range(0f, 1f)] public float wallJumpPunchSnap = 0.7f;
        public float wallJumpPunchHold = 0.12f;
        public float wallJumpTiltKick = 9f;

        private float pitch;
        private float currentTilt;
        private bool isSliding;

        private float holdTimer;
        private float holdFov;
        private float pendingDip;
        private float pendingDipTime;
        private float dipAmount;
        private float dipTimer;

        // the pause menu settings change these
        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = value;
        }

        public float BaseFov
        {
            get => baseFov;
            set => baseFov = value;
        }

        private float shakeStrength;
        private float shakeDuration;
        private float shakeTimer;

        // lock the cursor and set the starting fov
        void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            cam.fieldOfView = baseFov;
        }

        // Update is called once per frame
        void Update()
        {
            HandleLook();
            HandleTilt();
            HandleFov();
        }

        // mouse look, pitch goes on the camera and yaw turns the whole player
        private void HandleLook()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            pitch -= mouseY;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            Vector3 shake = GetShakeOffset();
            transform.localRotation = Quaternion.Euler(pitch + shake.x, shake.y, currentTilt + shake.z);
            playerBody.Rotate(Vector3.up * mouseX);
        }

        // lean the camera a bit when strafing or sliding
        private void HandleTilt()
        {
            float strafe = Input.GetAxisRaw("Horizontal");
            float amount = isSliding ? slideTiltAmount : strafeTiltAmount;
            float speed = isSliding ? slideTiltSpeed : tiltSpeed;
            float target = -strafe * amount;
            currentTilt = Mathf.Lerp(currentTilt, target, 1f - Mathf.Exp(-speed * Time.deltaTime));
        }

        // fov goes back to normal after a punch, with a small dip at the end
        private void HandleFov()
        {
            float dt = Time.deltaTime;

            if (holdTimer > 0f)
            {
                holdTimer -= dt;
                if (holdTimer <= 0f && pendingDip > 0f)
                {
                    dipAmount = pendingDip;
                    dipTimer = pendingDipTime;
                    pendingDip = 0f;
                    pendingDipTime = 0f;
                }
            }

            if (dipTimer > 0f) dipTimer -= dt;

            float rest = isSliding ? slideSustainFov : baseFov;
            if (dipTimer > 0f) rest -= dipAmount;

            float target = holdTimer > 0f ? Mathf.Max(holdFov, rest) : rest;
            float speed = target > cam.fieldOfView ? fovAttackSpeed : fovReleaseSpeed;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target, 1f - Mathf.Exp(-speed * dt));
        }

        // kicks the fov out for a moment, used by dash/slide/walljump
        private void Punch(float peakFov, float snap, float hold, float dip, float dipTime)
        {
            holdFov = holdTimer > 0f ? Mathf.Max(holdFov, peakFov) : peakFov;
            holdTimer = Mathf.Max(holdTimer, hold);

            float snapped = Mathf.Lerp(cam.fieldOfView, peakFov, snap);
            if (snapped > cam.fieldOfView) cam.fieldOfView = snapped;

            dipTimer = 0f;
            if (dip > 0f)
            {
                pendingDip = Mathf.Max(pendingDip, dip);
                pendingDipTime = Mathf.Max(pendingDipTime, dipTime);
            }
        }

        // starts a camera shake, a stronger shake overrides a weaker one
        public void Shake(float strength, float duration)
        {
            if (strength >= shakeStrength * (shakeDuration > 0f ? shakeTimer / shakeDuration : 0f))
            {
                shakeStrength = strength;
                shakeDuration = Mathf.Max(0.01f, duration);
                shakeTimer = shakeDuration;
            }
        }

        // fov punch that other scripts can call
        public void PunchFov(float peakFov, float hold)
        {
            Punch(peakFov, 0.8f, hold, 0f, 0f);
        }

        // random rotation offset that fades out over the shake
        private Vector3 GetShakeOffset()
        {
            if (shakeTimer <= 0f) return Vector3.zero;
            shakeTimer -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(shakeTimer / shakeDuration);
            float amp = shakeStrength * k * k;
            float t = Time.unscaledTime * 38f;
            return new Vector3(
                (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * amp,
                (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * amp,
                (Mathf.PerlinNoise(t, 3.3f) - 0.5f) * 2f * amp * 0.6f);
        }

        // called by PlayerMovement when these happen
        public void OnDash()
        {
            Punch(dashPunchFov, dashPunchSnap, dashPunchHold, dashRecoilDip, dashRecoilTime);
        }

        public void OnSlideStart()
        {
            isSliding = true;
            Punch(slidePunchFov, slidePunchSnap, slidePunchHold, 0f, 0f);
        }

        public void OnWallJump(Vector3 wallNormal)
        {
            Punch(wallJumpPunchFov, wallJumpPunchSnap, wallJumpPunchHold, 0f, 0f);
            currentTilt = -Vector3.Dot(wallNormal, transform.right) * wallJumpTiltKick;
        }

        public void OnSlideEnd()
        {
            isSliding = false;
        }
    }
}
