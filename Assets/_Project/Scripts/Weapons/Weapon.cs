using Project.Audio;
using UnityEngine;
using Project.Combat;

// base weapon script that goes on every gun
// by default it fires a hitscan bullet (grams edge), other guns can replace
// the primary and alt fire with their own components
public class Weapon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator Animator;
    [Tooltip("Optional. Where the tracer visually starts (the barrel tip). If empty, a spot in front of the camera is used.")]
    [SerializeField] private Transform muzzlePoint;
    private WeaponManager WeaponManager;

    public WeaponInstanceData WeaponInstance;

    [SerializeField] private WeaponIds Id;
    [SerializeField] private string Name;
    [SerializeField] public int CurrentAmmo;
    [SerializeField] public int MaxAmmo;
    [SerializeField] public Sprite HudPreview;

    [Header("Firing (Ultrakill style hitscan)")]
    [SerializeField] private float damage = 10f;
    [Tooltip("Seconds between shots.")]
    [SerializeField] private float fireCooldown = 0.25f;
    [Tooltip("If you click slightly before the cooldown ends, the shot still fires the moment it's ready.")]
    [SerializeField] private float inputBufferTime = 0.15f;
    [SerializeField] private float range = 500f;
    [Tooltip("Small forgiveness radius so shots near an enemy still hit it. 0 = perfectly precise ray.")]
    [SerializeField] private float aimAssistRadius = 0.2f;
    [SerializeField] private LayerMask hitMask = ~0;
    [Tooltip("What bullets visually stop on and spark against. Does not affect damage.")]
    [SerializeField] private LayerMask impactMask = ~0;
    [SerializeField] private string fireAnimationState = "Fire";

    [Header("Effects")]
    [SerializeField] private Material tracerMaterial;
    [SerializeField] private Color tracerColor = new Color(1f, 0.85f, 0.4f, 1f);
    [SerializeField] private float tracerWidth = 0.05f;
    [SerializeField] private float tracerDuration = 0.12f;
    [Tooltip("Optional. Spawned where the bullet lands.")]
    [SerializeField] private GameObject impactEffect;

    [SerializeField] private bool hasShardAltFire = true;
    [SerializeField] private AudioClip fireClip;

    private float cooldownTimer;
    private float bufferTimer;
    private int fireStateHash;
    private IWeaponPrimaryFire primaryFire;
    private IWeaponAltFire altFire;
    private PistolFX pistolFX;

    public WeaponManager Manager => WeaponManager;

    // look for custom fire components, otherwise use the default shard alt fire
    void Awake()
    {
        if (Animator == null) Animator = GetComponentInChildren<Animator>();
        fireStateHash = Animator.StringToHash(fireAnimationState);

        primaryFire = GetComponent<IWeaponPrimaryFire>();
        pistolFX = GetComponent<PistolFX>();

        altFire = GetComponent<IWeaponAltFire>();
        if (altFire == null && hasShardAltFire) altFire = gameObject.AddComponent<ShardAltFire>();
    }

    // right click
    // how ready the right click is, for the hud
    public float AltReady01 => altFire != null ? altFire.AltReady01 : 1f;

    public void PlayerTriesToAltFire()
    {
        if (altFire is Behaviour b && b != null && b.enabled) altFire.TryAltFire();
    }

    // lets the gun model tell us where the barrel is
    public void SetMuzzle(Transform muzzle)
    {
        muzzlePoint = muzzle;
    }

    // plays an animation if the animator has it
    public bool PlayAnimationState(string stateName)
    {
        if (Animator == null || string.IsNullOrEmpty(stateName)) return false;
        int hash = Animator.StringToHash(stateName);
        if (!Animator.HasState(0, hash)) return false;
        Animator.Play(hash, 0, 0f);
        return true;
    }

    // where shots start from, guesses a spot if there is no muzzle
    public Vector3 GetMuzzlePosition(Camera cam)
    {
        if (muzzlePoint != null) return muzzlePoint.position;
        return cam.transform.position + cam.transform.right * 0.25f - cam.transform.up * 0.2f + cam.transform.forward * 0.6f;
    }

    void Start()
    {
        if (WeaponInstance == null)
        {

        }
        else
        {

        }
    }

    // count down timers
    void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (bufferTimer > 0f) bufferTimer -= Time.deltaTime;

        // player clicked a little early so fire now that its ready
        if (bufferTimer > 0f && cooldownTimer <= 0f)
        {
            PlayerFires();
        }
    }

    // actually fires the gun
    public void PlayerFires()
    {
        bufferTimer = 0f;

        if (primaryFire != null)
        {
            cooldownTimer = primaryFire.PrimaryCooldown;
            primaryFire.FirePrimary();
            return;
        }

        cooldownTimer = fireCooldown;
        PlayFireAnimation();
        GameAudio.Play(fireClip, SfxId.PistolFire, transform.position);
        FireHitscan();
    }

    // fire if we can, otherwise remember the click for a moment (input buffer)
    public void PlayerTriesToFire()
    {
        if (cooldownTimer <= 0f)
        {
            PlayerFires();
        }
        else
        {
            bufferTimer = inputBufferTime;
        }
    }

    // plays the fire animation
    public void PlayFireAnimation()
    {
        if (Animator == null) return;
        if (!Animator.HasState(0, fireStateHash)) return;
        Animator.Play(fireStateHash, 0, 0f);
    }

    // instant bullet from the middle of the screen
    private void FireHitscan()
    {
        Camera cam = WeaponManager != null ? WeaponManager.AimCamera : Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("Weapon: no camera found to aim with.");
            return;
        }

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 endPoint = ray.origin + ray.direction * range;
        Vector3 hitNormal = -ray.direction;
        float wallDistance = range;
        IDamageable victim = null;

        // find the first thing the bullet hits
        RaycastHit[] hits = Physics.RaycastAll(ray, range, hitMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit h in hits)
        {
            if (IsIgnored(h.collider)) continue;

            endPoint = h.point;
            hitNormal = h.normal;
            wallDistance = h.distance;

            IDamageable d = h.collider.GetComponentInParent<IDamageable>();
            if (d != null && !d.IsDead) victim = d;
            break;
        }

        // missed? check a small radius around the ray for enemies (aim assist)
        if (victim == null && aimAssistRadius > 0f)
        {
            RaycastHit[] near = Physics.SphereCastAll(ray.origin, aimAssistRadius, ray.direction, wallDistance, hitMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;

            foreach (RaycastHit h in near)
            {
                if (IsIgnored(h.collider)) continue;

                IDamageable d = h.collider.GetComponentInParent<IDamageable>();
                if (d == null || d.IsDead) continue;
                if (h.distance >= best) continue;

                best = h.distance;
                victim = d;

                Bounds b = h.collider.bounds;
                float along = Mathf.Clamp(Vector3.Dot(b.center - ray.origin, ray.direction), 0f, wallDistance);
                endPoint = b.ClosestPoint(ray.origin + ray.direction * along);
                hitNormal = -ray.direction;
            }
        }

        // effects for the shot
        bool hitSurface = victim == null && TryFindSurface(ray, out endPoint, out hitNormal);
        Vector3 muzzle = GetMuzzlePosition(cam);

        if (pistolFX != null) pistolFX.PlayShot(muzzle, endPoint);
        else BulletTracer.Spawn(muzzle, endPoint, tracerMaterial, tracerColor, tracerWidth, tracerDuration);

        // damage the enemy
        if (victim != null)
        {
            Bounds body = PistolFX.MeasureBody(victim, endPoint);
            victim.TakeDamage(damage, endPoint, ray.direction, HitSource.Pistol);
            if (pistolFX != null) pistolFX.PlayEnemyHit(endPoint, ray.direction, body, victim.IsDead);
        }
        else if (hitSurface && pistolFX != null)
        {
            pistolFX.PlaySurfaceHit(endPoint, hitNormal, ray.direction);
        }

        if (impactEffect != null)
        {
            GameObject fx = Instantiate(impactEffect, endPoint, Quaternion.LookRotation(hitNormal));
            Destroy(fx, 3f);
        }
    }

    // finds the wall/floor the bullet lands on for the spark effect
    private bool TryFindSurface(Ray ray, out Vector3 point, out Vector3 normal)
    {
        point = ray.origin + ray.direction * range;
        normal = -ray.direction;
        float nearest = float.MaxValue;

        foreach (RaycastHit h in Physics.RaycastAll(ray, range, impactMask, QueryTriggerInteraction.Ignore))
        {
            if (h.distance >= nearest || IsIgnored(h.collider)) continue;

            nearest = h.distance;
            point = h.point;
            normal = h.normal;
        }

        return nearest < float.MaxValue;
    }

    // ignore the player and the gun
    private bool IsIgnored(Collider col)
    {
        Transform playerRoot = WeaponManager != null ? WeaponManager.PlayerRoot : null;
        if (playerRoot != null && col.transform.IsChildOf(playerRoot)) return true;
        if (col.transform.IsChildOf(transform)) return true;
        return false;
    }

    public void SetWeaponManagerReference(WeaponManager weaponManager)
    {
        WeaponManager = weaponManager;
    }
    public WeaponInstanceData ConvertToWeaponInstanceData()
    {
        WeaponInstanceData w = new WeaponInstanceData(Id, CurrentAmmo, Name);

        return w;
    }
    public bool DoesGunAllowInputs()
    {
        return cooldownTimer <= 0f;
    }

    public void StartAllowingPlayerInput()
    {
        cooldownTimer = 0f;
    }
}
