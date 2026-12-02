using UnityEngine;

namespace Project.Effects
{
    // flickers a light so torches and braziers look alive
    [RequireComponent(typeof(Light))]
    public class FlameFlicker : MonoBehaviour
    {
        [SerializeField] private float amount = 0.6f;
        [SerializeField] private float speed = 7f;
        [SerializeField] private float wobble = 0.08f;

        private Light lamp;
        private float baseIntensity;
        private Vector3 basePosition;
        private float seed;

        void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            basePosition = transform.localPosition;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.time * speed;
            float n = Mathf.PerlinNoise(seed, t) - 0.5f;
            lamp.intensity = Mathf.Max(0f, baseIntensity + n * 2f * amount);

            Vector3 jitter = new Vector3(Mathf.PerlinNoise(seed + 3f, t) - 0.5f, 0f, Mathf.PerlinNoise(seed + 7f, t) - 0.5f);
            transform.localPosition = basePosition + jitter * wobble;
        }
    }
}
