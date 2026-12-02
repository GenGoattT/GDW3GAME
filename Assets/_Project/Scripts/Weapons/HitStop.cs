using UnityEngine;

// freezes the game for a split second on big hits so they feel heavier
public class HitStop : MonoBehaviour
{
    private static HitStop instance;

    private bool active;
    private float until;
    private float scale;
    private float restore = 1f;

    // call this to trigger a hitstop
    public static void Do(float duration, float timeScale = 0.03f)
    {
        if (duration <= 0f) return;
        if (Time.timeScale <= 0f) return;

        if (instance == null)
        {
            GameObject go = new GameObject("HitStop");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HitStop>();
        }

        instance.Begin(duration, timeScale);
    }

    // slow time down, keeps the longer one if two happen at once
    private void Begin(float duration, float timeScale)
    {
        if (!active)
        {
            restore = Time.timeScale;
            active = true;
        }
        else if (!Mathf.Approximately(Time.timeScale, scale))
        {
            return;
        }

        scale = timeScale;
        until = Mathf.Max(until, Time.unscaledTime + duration);
        Time.timeScale = scale;
    }

    // uses unscaled time since the game is slowed
    void Update()
    {
        if (active && Time.unscaledTime >= until) End();
    }

    // put time back, but only if nothing else changed it (like the pause menu)
    private void End()
    {
        active = false;
        if (Mathf.Approximately(Time.timeScale, scale)) Time.timeScale = restore;
    }

    // make sure time doesnt get stuck slowed
    void OnDisable()
    {
        if (active) End();
    }
}
