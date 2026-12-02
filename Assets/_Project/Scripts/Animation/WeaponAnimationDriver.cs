using UnityEngine;
using Project.Player;

// sends the player speed to the arm/gun animator
public class WeaponAnimationDriver : MonoBehaviour
{
    public Animator animator;
    public string speedParameter = "Speed";
    public float speedDampTime = 0.08f;
    public bool idleWhileAirborne = true;
    public bool idleWhileSliding = true;
    public bool lockAnimatedRoot = true;

    private PlayerMovement player;
    private int speedHash;

    private Transform animRoot;
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector3 baseScale;

    // grab references
    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();

        player = GetComponentInParent<PlayerMovement>();
        if (player == null) player = FindFirstObjectByType<PlayerMovement>();

        speedHash = Animator.StringToHash(speedParameter);

        if (animator != null)
        {
            animRoot = animator.transform;
            basePosition = animRoot.localPosition;
            baseRotation = animRoot.localRotation;
            baseScale = animRoot.localScale;
        }
    }

    // idle while in the air or sliding, otherwise use how fast we move
    void Update()
    {
        if (animator == null || player == null) return;

        float speed = player.HorizontalVelocity.magnitude;

        if (idleWhileAirborne && !player.IsGrounded) speed = 0f;
        if (idleWhileSliding && player.IsSliding) speed = 0f;

        animator.SetFloat(speedHash, speed, speedDampTime, Time.deltaTime);
    }

    // stop the animation from moving the root object around
    void LateUpdate()
    {
        if (!lockAnimatedRoot || animRoot == null) return;

        animRoot.localPosition = basePosition;
        animRoot.localRotation = baseRotation;
        animRoot.localScale = baseScale;
    }
}
