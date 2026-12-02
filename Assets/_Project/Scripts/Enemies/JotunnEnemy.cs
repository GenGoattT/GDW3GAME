using Project.Audio;
using UnityEngine;
using UnityEngine.Serialization;
using Project.Combat;
using Project.Player;

namespace Project.Enemies
{
    // jotunn (ice giant)
    // slams the ground when you are close and throws ice blocks when you are far
    public class JotunnEnemy : BaseEnemy
    {
        // all the states the giant can be in
        private enum State { Chase, SlamWindup, SlamStrike, Exhausted, ThrowWindup, ThrowRecover }

        [Header("Chase")]
        public float repathInterval = 0.15f;

        [Header("Ground Slam")]
        public float attackRange = 6.5f;
        public float slamWindupTime = 0.6f;
        public float strikeTime = 0.22f;
        public float exhaustedTime = 1.3f;
        [FormerlySerializedAs("clubTurnSpeed")] public float attackTurnSpeed = 240f;
        public float slamDamage = 35f;
        public float hitRadius = 1.9f;
        public LayerMask hitMask = ~0;
        public float slamShake = 0.7f;

        [Header("Animation")]
        public Animator animator;
        public Transform leftHand;
        public Transform rightHand;
        [Tooltip("The block resting in the basket. Hidden while the giant holds one.")]
        public Renderer basketBlock;
        public string speedParameter = "Speed";
        public string moveScaleParameter = "MoveScale";
        public string throwSpeedParameter = "ThrowSpeed";
        public string locomotionState = "Locomotion";
        public string attackState = "Attack";
        public string throwState = "Throwing";
        [Tooltip("Movement speed the Walking clip was authored for at this model size.")]
        public float walkAnimationSpeed = 2.4f;
        [Tooltip("Seconds into the throw clip where the block leaves the hands.")]
        public float throwReleaseTime = 0.55f;
        public float heldBlockLift = 1.7f;
        public float crossFadeTime = 0.12f;
        public float throwBlendOutTime = 0.5f;

        [Header("Ice Throw")]
        public IceBlockProjectile iceBlockPrefab;
        public Transform throwPoint;
        public float minThrowDistance = 8f;
        public float maxThrowDistance = 45f;
        public float throwWindupTime = 0.9f;
        public float throwRecoverTime = 0.9f;
        public int blocksPerVolley = 1;
        public float volleyInterval = 0.5f;
        public float projectileSpeed = 22f;
        public float projectileGravityScale = 0.4f;
        public float leadFactor = 0.6f;
        public float aimHeight = 1f;
        public float throwTurnSpeed = 120f;
        public LayerMask lineOfSightMask = ~0;

        [Header("Attack Cycle")]
        public float meleePhaseMin = 4f;
        public float meleePhaseMax = 7f;
        public float throwRetryDelay = 1f;

        [Header("Telegraph")]
        [FormerlySerializedAs("clubTint")] public Color slamTint = new Color(1f, 0.35f, 0.25f);
        public Color throwTint = new Color(0.45f, 0.85f, 1f);

        private State state = State.Chase;
        private float stateTimer;
        private float repathTimer;
        private float meleeTimer;
        private int volleyRemaining;
        private IceBlockProjectile heldBlock;
        private PlayerMovement playerMovement;
        private PlayerCamera playerCamera;

        private bool slamHit;
        private Vector3 throwPointRest;
        private int speedHash;
        private int moveScaleHash;
        private int throwSpeedHash;
        private int locomotionHash;
        private int attackHash;
        private int throwHash;

        protected override Color RestingTint
        {
            get
            {
                if (state == State.SlamWindup) return slamTint;
                if (state == State.ThrowWindup) return throwTint;
                return BaseColor;
            }
        }

        private Vector3 ThrowOrigin => throwPoint != null
            ? throwPoint.position
            : transform.position + Vector3.up * 3f + transform.forward * 0.8f;

        private Vector3 HandCenter => leftHand != null && rightHand != null
            ? (leftHand.position + rightHand.position) * 0.5f
            : transform.position + transform.forward * attackRange * 0.75f;

        // default values when added in the editor
        void Reset()
        {
            moveSpeed = 2.4f;
            acceleration = 6f;
            turnSpeed = 100f;
        }

        // grab the animator and hand bones
        protected override void Awake()
        {
            base.Awake();

            if (throwPoint != null) throwPointRest = throwPoint.localPosition;
            if (animator != null) animator.applyRootMotion = false;

            speedHash = Animator.StringToHash(speedParameter);
            moveScaleHash = Animator.StringToHash(moveScaleParameter);
            throwSpeedHash = Animator.StringToHash(throwSpeedParameter);
            locomotionHash = Animator.StringToHash(locomotionState);
            attackHash = Animator.StringToHash(attackState);
            throwHash = Animator.StringToHash(throwState);
        }

        protected override void Start()
        {
            base.Start();
            if (Target != null)
            {
                playerMovement = Target.GetComponent<PlayerMovement>();
                playerCamera = Target.GetComponentInChildren<PlayerCamera>();
            }
        }

        public override bool IsColossal { get { return true; } }

        protected override void OnAlerted()
        {
            //Debug.Log(name + " alerted");
            state = State.Chase;
            repathTimer = 0f;
            meleeTimer = Random.Range(0.5f, 1.5f);
        }

        // drop the ice block if holding one
        protected override void OnDeath()
        {
            if (heldBlock != null) Destroy(heldBlock.gameObject);
        }

        // run whatever state we are in
        protected override void Tick(Vector3 toTarget, float dist)
        {
            switch (state)
            {
                case State.Chase: TickChase(dist); break;
                case State.SlamWindup: TickSlamWindup(toTarget); break;
                case State.SlamStrike: TickSlamStrike(); break;
                case State.Exhausted: TickExhausted(); break;
                case State.ThrowWindup: TickThrowWindup(toTarget); break;
                case State.ThrowRecover: TickThrowRecover(); break;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (animator == null || IsDead) return;

            float speed = Agent.enabled && !IsExternallyMoved ? Agent.velocity.magnitude : 0f;
            animator.SetFloat(speedHash, speed, 0.1f, Time.deltaTime);
            animator.SetFloat(moveScaleHash, Mathf.Max(1f, speed / walkAnimationSpeed));
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();

            if (throwPoint == null) return;
            if (heldBlock != null) throwPoint.position = HandCenter + Vector3.up * heldBlockLift;
            else throwPoint.localPosition = throwPointRest;
        }

        // crossfade to an animator state
        private void PlayState(int stateHash, float fadeTime)
        {
            if (animator == null || !animator.HasState(0, stateHash)) return;
            animator.CrossFadeInFixedTime(stateHash, fadeTime, 0, 0f);
        }

        // walk at the player, slam if close, throw if far and we can see them
        private void TickChase(float dist)
        {
            if (dist <= attackRange)
            {
                BeginSlam();
                return;
            }

            meleeTimer -= Time.deltaTime;
            if (meleeTimer <= 0f)
            {
                if (CanThrow(dist))
                {
                    BeginThrow();
                    return;
                }
                meleeTimer = throwRetryDelay;
            }

            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                Agent.SetDestination(Target.position);
                repathTimer = repathInterval;
            }
        }

        // stop and start walking
        private void StopAgent()
        {
            Agent.isStopped = true;
            Agent.velocity = Vector3.zero;
            Agent.updateRotation = false;
        }

        private void ResumeAgent()
        {
            Agent.isStopped = false;
            Agent.updateRotation = true;
            repathTimer = 0f;
        }

        // start the ground slam
        private void BeginSlam()
        {
            StopAgent();
            state = State.SlamWindup;
            stateTimer = slamWindupTime;
            slamHit = false;
            SetTint(slamTint);
            PlayState(attackHash, crossFadeTime);
        }

        // turn to face the player while raising the club
        private void TickSlamWindup(Vector3 toTarget)
        {
            RotateTowards(toTarget, attackTurnSpeed);

            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f) return;

            state = State.SlamStrike;
            stateTimer = strikeTime;
            SetTint(BaseColor);
            GameAudio.Play(SfxId.ClubSwing, HandCenter);
        }

        // the club coming down, check for hits
        private void TickSlamStrike()
        {
            stateTimer -= Time.deltaTime;
            if (!slamHit) slamHit = CheckSlamHit();
            if (stateTimer > 0f) return;

            OnSlamLanded();
            state = State.Exhausted;
            stateTimer = exhaustedTime;
        }

        // stands still after a slam, this is the window to punish it
        private void TickExhausted()
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f) return;

            ResumeAgent();
            state = State.Chase;
            PlayState(locomotionHash, crossFadeTime);
        }

        // damage the player if they are where the club lands
        private bool CheckSlamHit()
        {
            Vector3 hands = HandCenter;
            Vector3 body = new Vector3(transform.position.x, hands.y, transform.position.z);

            return DamageAt(hands) || DamageAt(Vector3.Lerp(body, hands, 0.55f));
        }

        // damage the player near a point
        private bool DamageAt(Vector3 point)
        {
            foreach (Collider col in Physics.OverlapSphere(point, hitRadius, hitMask, QueryTriggerInteraction.Ignore))
            {
                if (col.GetComponentInParent<BaseEnemy>() != null) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead) continue;

                target.TakeDamage(slamDamage, point, (point - transform.position).normalized);
                return true;
            }

            return false;
        }

        // sound and shake when the club hits the ground
        private void OnSlamLanded()
        {
            GameAudio.Play(SfxId.ClubSlam, HandCenter);
            if (playerCamera == null || Target == null) return;

            float dist = Vector3.Distance(Target.position, transform.position);
            float falloff = Mathf.Clamp01(1f - dist / (attackRange * 3f));
            if (falloff > 0f) playerCamera.Shake(slamShake * falloff, 0.3f);
        }

        // only throw from the right distance and with line of sight
        private bool CanThrow(float dist)
        {
            if (iceBlockPrefab == null) return false;
            if (dist < minThrowDistance || dist > maxThrowDistance) return false;
            return HasLineOfSight();
        }

        // raycast to the player
        private bool HasLineOfSight()
        {
            Vector3 from = ThrowOrigin;
            Vector3 to = Target.position + Vector3.up * aimHeight;
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f) return true;

            RaycastHit[] hits = Physics.RaycastAll(from, delta / length, length, lineOfSightMask, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform.IsChildOf(transform)) continue;
                if (hit.transform.IsChildOf(Target)) continue;
                if (hit.collider.GetComponentInParent<BaseEnemy>() != null) continue;
                return false;
            }
            return true;
        }

        // start the throw and spawn the block in the hand
        private void BeginThrow()
        {
            state = State.ThrowWindup;
            stateTimer = throwWindupTime;
            volleyRemaining = Mathf.Max(1, blocksPerVolley);
            StopAgent();
            SpawnHeldBlock();
            SetTint(throwTint);
            PlayThrow(throwWindupTime);
        }

        private void PlayThrow(float timeUntilRelease)
        {
            if (animator == null) return;
            animator.SetFloat(throwSpeedHash, throwReleaseTime / Mathf.Max(0.05f, timeUntilRelease));
            PlayState(throwHash, crossFadeTime);
        }

        // aim at the player until the block is let go
        private void TickThrowWindup(Vector3 toTarget)
        {
            RotateTowards(toTarget, throwTurnSpeed);

            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f) return;

            ReleaseBlock();
            volleyRemaining--;

            if (volleyRemaining > 0)
            {
                stateTimer = volleyInterval;
                SpawnHeldBlock();
                PlayThrow(volleyInterval);
            }
            else
            {
                state = State.ThrowRecover;
                stateTimer = throwRecoverTime;
                SetTint(BaseColor);
                PlayState(locomotionHash, throwBlendOutTime);
            }
        }

        // wait a bit then go back to chasing
        private void TickThrowRecover()
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                if (basketBlock != null) basketBlock.enabled = true;
                ResumeAgent();
                meleeTimer = Random.Range(meleePhaseMin, meleePhaseMax);
                state = State.Chase;
            }
        }

        // create the block in the giants hand
        private void SpawnHeldBlock()
        {
            if (heldBlock != null) return;
            if (basketBlock != null) basketBlock.enabled = false;
            if (throwPoint != null) throwPoint.position = HandCenter + Vector3.up * heldBlockLift;
            heldBlock = Instantiate(iceBlockPrefab, ThrowOrigin, transform.rotation);
            heldBlock.Hold(throwPoint != null ? throwPoint : transform);
        }

        // throw the block in an arc so it lands on the player
        private void ReleaseBlock()
        {
            if (heldBlock == null) return;

            Vector3 origin = heldBlock.transform.position;
            Vector3 aim = Target.position + Vector3.up * aimHeight;
            float flightTime = Mathf.Max(0.25f, Vector3.Distance(origin, aim) / projectileSpeed);

            if (playerMovement != null)
                aim += playerMovement.HorizontalVelocity * (flightTime * leadFactor);

            Vector3 gravity = Physics.gravity * projectileGravityScale;
            Vector3 velocity = (aim - origin - 0.5f * gravity * flightTime * flightTime) / flightTime;

            heldBlock.Launch(velocity, gravity, transform);
            GameAudio.Play(SfxId.IceThrow, origin);
            heldBlock = null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, attackRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(HandCenter, hitRadius);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, minThrowDistance);
            Gizmos.DrawWireSphere(transform.position, maxThrowDistance);
        }
    }
}
