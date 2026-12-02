using UnityEngine;
using UnityEngine.Rendering;

// shared helper functions for effects (particles, flashes, shake) used by both weapons
public static class ShardFX
{
    private static Texture2D softDot;
    private static Texture2D ring;
    private static Material spriteMaterial;
    private static Material particleMaterial;
    private static Texture2D beam;

    public static Texture2D SoftDot
    {
        get
        {
            if (softDot == null) softDot = Resources.Load<Texture2D>("VFX/SoftDot");
            return softDot;
        }
    }

    public static Texture2D RingTexture
    {
        get
        {
            if (ring == null) ring = Resources.Load<Texture2D>("VFX/ShockRing");
            return ring;
        }
    }

    // png used for every line and trail (wires, tracers, tethers)
    public static Texture2D BeamTexture
    {
        get
        {
            if (beam == null) beam = Resources.Load<Texture2D>("VFX/Beam");
            return beam;
        }
    }

    public static Material SpriteMaterial
    {
        get
        {
            if (spriteMaterial == null) spriteMaterial = new Material(Shader.Find("Sprites/Default")) { name = "ShardSprite", mainTexture = BeamTexture };
            return spriteMaterial;
        }
    }

    public static Material ParticleMaterial
    {
        get
        {
            if (particleMaterial != null) return particleMaterial;
            particleMaterial = new Material(Shader.Find("Sprites/Default")) { name = "ShardParticles" };
            particleMaterial.mainTexture = SoftDot;
            return particleMaterial;
        }
    }

    // additive glow material, can draw on top of everything
    public static Material CreateGlowMaterial(Texture tex, Color color, bool alwaysOnTop)
    {
        Material m;
        if (alwaysOnTop)
        {
            Shader ui = Shader.Find("UI/Default");
            m = new Material(ui != null ? ui : Shader.Find("Sprites/Default"));
            m.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            m.renderQueue = 4000;
        }
        else
        {
            m = new Material(Shader.Find("Sprites/Default"));
        }
        m.name = "ShardGlow";
        m.mainTexture = tex;
        m.color = color;
        return m;
    }

    // sets colour on whatever property the shader uses
    public static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    // a quad that always faces the camera
    public static GameObject CreateBillboard(string name, Transform parent, Texture tex, Color color, float size, bool alwaysOnTop)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Object.Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(parent, false);
        q.transform.localScale = Vector3.one * size;
        Renderer r = q.GetComponent<Renderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = CreateGlowMaterial(tex, color, alwaysOnTop);
        return q;
    }

    // spawns a one off burst of particles
    public static void Burst(Vector3 pos, Vector3 dir, Color color, int count, float speed, float size, float life, float cone, float gravity, bool streaks)
    {
        if (count <= 0) return;

        GameObject go = new GameObject("ShardBurst");
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 0.0001f ? dir : Vector3.up));
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.2f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.45f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.7f));
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = cone;
        shape.radius = 0.05f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = ParticleMaterial;
        psr.shadowCastingMode = ShadowCastingMode.Off;
        psr.receiveShadows = false;
        if (streaks)
        {
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.035f;
            psr.lengthScale = 1.5f;
        }

        ps.Play();
    }

    // expanding ring effect
    public static void Ring(Vector3 pos, Color color, float startSize, float endSize, float duration, bool alwaysOnTop)
    {
        GameObject go = new GameObject("ShardRing");
        go.transform.position = pos;
        ShardFXFader f = go.AddComponent<ShardFXFader>();
        GameObject q = CreateBillboard("Quad", go.transform, RingTexture, color, startSize, alwaysOnTop);
        f.Init(q.transform, q.GetComponent<Renderer>().sharedMaterial, null, color, startSize, endSize, duration, 0f);
    }

    // quick point light flash
    public static void Flash(Vector3 pos, Color color, float intensity, float range, float duration)
    {
        GameObject go = new GameObject("ShardFlash");
        go.transform.position = pos;
        Light pointLight = go.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = color;
        pointLight.range = range;
        pointLight.intensity = intensity;
        pointLight.shadows = LightShadows.None;
        ShardFXFader f = go.AddComponent<ShardFXFader>();
        f.Init(null, null, pointLight, color, 1f, 1f, duration, intensity);
    }

    // play a sound at a spot
    public static void Play(AudioClip clip, Vector3 pos, float volume)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, pos, volume);
    }

    private static Project.Player.PlayerCamera cachedCamera;

    private static Project.Player.PlayerCamera PlayerCam
    {
        get
        {
            if (cachedCamera == null) cachedCamera = Object.FindFirstObjectByType<Project.Player.PlayerCamera>();
            return cachedCamera;
        }
    }

    // shake the player camera
    public static void CameraShake(float strength, float duration)
    {
        if (PlayerCam != null) PlayerCam.Shake(strength, duration);
    }

    // shake that gets weaker the further away the player is
    public static void CameraShakeAt(Vector3 pos, float strength, float duration, float falloff)
    {
        if (PlayerCam == null) return;
        float d = Vector3.Distance(PlayerCam.transform.position, pos);
        float k = Mathf.Clamp01(1f - d / Mathf.Max(0.01f, falloff));
        if (k > 0.05f) PlayerCam.Shake(strength * (0.35f + 0.65f * k), duration);
    }

    // quick fov kick
    public static void CameraPunch(float fov, float hold)
    {
        if (PlayerCam != null) PlayerCam.PunchFov(fov, hold);
    }

}

// grows and fades a ring/flash then removes it
public class ShardFXFader : MonoBehaviour
{
    private Transform quad;
    private Material material;
    private Light pointLight;
    private Color color;
    private float startSize;
    private float endSize;
    private float duration;
    private float startIntensity;
    private float timer;

    // set up the fade
    public void Init(Transform quad, Material material, Light pointLight, Color color, float startSize, float endSize, float duration, float startIntensity)
    {
        this.quad = quad;
        this.material = material;
        this.pointLight = pointLight;
        this.color = color;
        this.startSize = startSize;
        this.endSize = endSize;
        this.duration = Mathf.Max(0.01f, duration);
        this.startIntensity = startIntensity;
    }

    // face the camera, scale and fade
    void LateUpdate()
    {
        timer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(timer / duration);
        float ease = 1f - (1f - t) * (1f - t);

        if (quad != null)
        {
            quad.localScale = Vector3.one * Mathf.Lerp(startSize, endSize, ease);
            Camera cam = Camera.main;
            if (cam != null) quad.rotation = cam.transform.rotation;
        }

        if (material != null)
        {
            Color c = color;
            c.a *= 1f - t;
            material.color = c;
        }

        if (pointLight != null) pointLight.intensity = startIntensity * (1f - ease);

        if (t >= 1f)
        {
            if (material != null) Destroy(material);
            Destroy(gameObject);
        }
    }
}
