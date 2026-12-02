using Project.Audio;
using Project.Combat;
using Project.UI;
using UnityEngine;

// all the effects for grams edge shooting: recoil, muzzle flash, tracer, hit sparks
[RequireComponent(typeof(Weapon))]
public class PistolFX : MonoBehaviour
{
    [Header("Colors")]
    [SerializeField] private Color fireColor = new Color(1f, 0.72f, 0.28f, 1f);
    [SerializeField] private Color bloodColor = new Color(0.75f, 0.1f, 0.08f, 1f);
    [SerializeField] private Color killColor = new Color(1f, 0.35f, 0.25f, 1f);
    [SerializeField] private Color smokeColor = new Color(0.6f, 0.6f, 0.66f, 0.35f);
    [SerializeField] private Color dustColor = new Color(0.75f, 0.8f, 0.9f, 0.6f);

    [Header("Impact")]
    [SerializeField] private float hitPullback = 0.4f;

    [Header("Muzzle")]
    [SerializeField] private SpriteRenderer flash;
    [SerializeField] private float flashSize = 0.5f;
    [SerializeField] private float flashTime = 0.06f;

    [Header("Recoil")]
    [SerializeField] private float recoilKick = 0.05f;
    [SerializeField] private float recoilPitch = 5f;
    [SerializeField] private float recoilRoll = 3f;
    [SerializeField] private float recoilReturn = 18f;

    [Header("Camera")]
    [SerializeField] private float fireShake = 0.55f;
    [SerializeField] private float hitShake = 0.9f;
    [SerializeField] private float killShake = 2.2f;
    [SerializeField] private float fireFov = 92f;
    [SerializeField] private float killFov = 96f;

    [Header("Hit Stop")]
    [SerializeField] private float hitStop = 0.02f;
    [SerializeField] private float killStop = 0.07f;

    [Header("Tracer")]
    [SerializeField] private float coreWidth = 0.025f;
    [SerializeField] private float glowWidth = 0.16f;
    [SerializeField] private float coreTime = 0.07f;
    [SerializeField] private float glowTime = 0.16f;

    private Weapon weapon;
    private float flashTimer;
    private float flashRoll;
    private float flashScale;

    private bool canRecoil;
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector3 recoilPosition;
    private Vector3 recoilVelocity;
    private Vector3 recoilAngles;
    private Vector3 recoilSpin;

    // save where the gun model starts so recoil can return to it
    void Awake()
    {
        weapon = GetComponent<Weapon>();
        canRecoil = GetComponent<Animator>() == null;
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;

        if (flash != null) flash.enabled = false;
    }

    // reset the gun model
    void OnDisable()
    {
        flashTimer = 0f;
        if (flash != null) flash.enabled = false;
    }

    // muzzle flash, tracer, recoil and shake for one shot
    public void PlayShot(Vector3 muzzle, Vector3 end)
    {
        Vector3 path = end - muzzle;
        Vector3 direction = path.sqrMagnitude > 0.0001f ? path.normalized : transform.forward;

        flashTimer = flashTime;
        flashRoll = Random.Range(0f, 360f);
        flashScale = flashSize * Random.Range(0.8f, 1.2f);

        ShardFX.Burst(muzzle, direction, fireColor, 14, 13f, 0.07f, 0.14f, 22f, 0f, true);
        ShardFX.Burst(muzzle, direction, Color.white, 3, 2f, 0.22f, 0.06f, 12f, 0f, false);
        ShardFX.Burst(muzzle, direction + Vector3.up * 0.5f, smokeColor, 5, 1.1f, 0.22f, 0.55f, 25f, -0.1f, false);
        ShardFX.Flash(muzzle, fireColor, 5f, 7f, 0.08f);

        BulletTracer.Spawn(muzzle, end, ShardFX.SpriteMaterial, new Color(fireColor.r, fireColor.g, fireColor.b, 0.4f), glowWidth, glowTime);
        BulletTracer.Spawn(muzzle, end, ShardFX.SpriteMaterial, Color.white, coreWidth, coreTime);

        recoilPosition += new Vector3(0f, recoilKick * 0.2f, -recoilKick);
        recoilAngles += new Vector3(-recoilPitch, Random.Range(-1f, 1f), Random.Range(-recoilRoll, recoilRoll));

        ShardFX.CameraShake(fireShake, 0.1f);
        ShardFX.CameraPunch(fireFov, 0.02f);
    }

    // gets how big the enemy is so the effects fit it
    public static Bounds MeasureBody(IDamageable victim, Vector3 fallback)
    {
        Bounds body = new Bounds(fallback, Vector3.one);
        if (!(victim is Component owner)) return body;

        bool found = false;
        foreach (Collider part in owner.GetComponentsInChildren<Collider>())
        {
            if (!part.enabled || part.isTrigger) continue;

            if (found) body.Encapsulate(part.bounds);
            else body = part.bounds;
            found = true;
        }

        return body;
    }

    // blood/sparks when we hit an enemy
    public void PlayEnemyHit(Vector3 point, Vector3 direction, Bounds body, bool killed)
    {
        Vector3 front = point - direction * hitPullback;
        Vector3 exit = body.center + direction * (Mathf.Max(body.extents.x, body.extents.z) + hitPullback);
        exit.y = point.y;

        ShardFX.Burst(front, -direction, bloodColor, 26, 11f, 0.3f, 0.5f, 70f, 1.8f, true);
        ShardFX.Burst(front, Vector3.up, bloodColor, 8, 5f, 0.24f, 0.6f, 60f, 2.4f, false);
        ShardFX.Burst(exit, direction, bloodColor, 18, 14f, 0.26f, 0.5f, 30f, 1.4f, true);
        ShardFX.Burst(front, -direction, fireColor, 16, 16f, 0.14f, 0.25f, 75f, 0.4f, true);
        ShardFX.Ring(front, fireColor, 0.3f, 2.4f, 0.2f, true);
        ShardFX.Flash(front, fireColor, 6f, 6f, 0.12f);

        HitMarker.Show(killed);
        GameAudio.Play(SfxId.PistolHit);

        if (killed)
        {
            PlayKill(front, direction, body);
            return;
        }

        ShardFX.CameraShake(hitShake, 0.12f);
        HitStop.Do(hitStop);
    }

    // bigger effect when the shot kills
    private void PlayKill(Vector3 point, Vector3 direction, Bounds body)
    {
        Color mist = bloodColor;
        mist.a = 0.55f;

        for (int i = 0; i < 3; i++)
        {
            Vector3 center = body.center;
            center.y = Mathf.Lerp(body.min.y, body.max.y, 0.25f + i * 0.25f);
            Vector3 burstDirection = direction * 0.6f + Vector3.up;

            ShardFX.Burst(center, burstDirection, bloodColor, 24, 13f, 0.5f, 0.85f, 85f, 2.2f, true);
            ShardFX.Burst(center, burstDirection, mist, 5, 2.5f, 1.5f, 0.45f, 85f, 0f, false);
        }

        ShardFX.Burst(body.center, direction, killColor, 30, 20f, 0.28f, 0.5f, 45f, 1f, true);
        ShardFX.Burst(body.center, Vector3.up, killColor, 16, 4f, 0.18f, 1.2f, 70f, -0.2f, false);
        ShardFX.Ring(body.center, killColor, 0.6f, 7f, 0.38f, true);
        ShardFX.Ring(point, Color.white, 0.3f, 3.5f, 0.22f, true);
        ShardFX.Flash(body.center, killColor, 12f, 11f, 0.25f);

        GameAudio.Play(SfxId.PistolKill);
        ShardFX.CameraShake(killShake, 0.25f);
        ShardFX.CameraPunch(killFov, 0.05f);
        HitStop.Do(killStop);
    }

    // sparks when we hit a wall or the floor
    public void PlaySurfaceHit(Vector3 point, Vector3 normal, Vector3 direction)
    {
        Vector3 bounce = Vector3.Reflect(direction, normal);

        ShardFX.Burst(point, bounce, fireColor, 14, 13f, 0.08f, 0.3f, 28f, 1.2f, true);
        ShardFX.Burst(point, normal, dustColor, 7, 2.2f, 0.45f, 0.6f, 35f, 0.05f, false);
        ShardFX.Burst(point, normal, dustColor, 8, 6f, 0.1f, 0.5f, 45f, 2.2f, false);
        ShardFX.Flash(point + normal * 0.1f, fireColor, 3f, 4f, 0.1f);
        GameAudio.Play(SfxId.PistolImpact, point);
    }

    // animate recoil and flash every frame
    void LateUpdate()
    {
        UpdateRecoil(Mathf.Min(Time.deltaTime, 1f / 30f));
        UpdateFlash();
    }

    // spring the gun back to its normal spot
    private void UpdateRecoil(float dt)
    {
        if (!canRecoil) return;

        float stiffness = recoilReturn * recoilReturn;
        float damping = 1.2f * recoilReturn;
        recoilVelocity += (-stiffness * recoilPosition - damping * recoilVelocity) * dt;
        recoilPosition += recoilVelocity * dt;
        recoilSpin += (-stiffness * recoilAngles - damping * recoilSpin) * dt;
        recoilAngles += recoilSpin * dt;

        transform.localPosition = basePosition + recoilPosition;
        transform.localRotation = baseRotation * Quaternion.Euler(recoilAngles);
    }

    // fade the muzzle flash out
    private void UpdateFlash()
    {
        if (flash == null) return;

        Camera cam = weapon.Manager != null ? weapon.Manager.AimCamera : Camera.main;
        flash.enabled = flashTimer > 0f && cam != null;
        if (!flash.enabled) return;

        float strength = Mathf.Clamp01(flashTimer / Mathf.Max(0.01f, flashTime));
        flashTimer -= Time.unscaledDeltaTime;

        Transform star = flash.transform;
        star.position = weapon.GetMuzzlePosition(cam);
        star.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, flashRoll);
        star.localScale = Vector3.one * flashScale * (0.6f + 0.4f * strength) / Mathf.Max(0.01f, transform.lossyScale.x);

        Color tint = Color.Lerp(fireColor, Color.white, strength * 0.7f);
        tint.a = strength;
        flash.color = tint;
    }
}
