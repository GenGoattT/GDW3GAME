using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // simple particles drawn as part of the UI
    [RequireComponent(typeof(CanvasRenderer))]
    public class UiParticles : MaskableGraphic
    {
        private const int MaxParticles = 160;

        private struct Particle
        {
            public Vector2 position;
            public Vector2 velocity;
            public float angle;
            public float spin;
            public float size;
            public float age;
            public float life;
            public Color color;
        }

        [SerializeField] private Sprite sprite;

        private readonly List<Particle> particles = new List<Particle>();
        private float gravity;
        private float aspect = 1f;

        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        public void Configure(float gravityY, float stretch)
        {
            gravity = gravityY;
            aspect = Mathf.Max(0.2f, stretch);
        }

        // spawn a bunch of particles
        public void Burst(Vector2 origin, float radius, int count, float speed, float size, float life, Color tint)
        {
            for (int i = 0; i < count && particles.Count < MaxParticles; i++)
            {
                float heading = Random.value * Mathf.PI * 2f;
                Vector2 outward = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));

                particles.Add(new Particle
                {
                    position = origin + outward * radius,
                    velocity = outward * speed * Random.Range(0.35f, 1f),
                    angle = heading,
                    spin = Random.Range(-7f, 7f),
                    size = size * Random.Range(0.5f, 1.2f),
                    life = life * Random.Range(0.6f, 1f),
                    color = Color.Lerp(tint, Color.white, Random.value * 0.5f)
                });
            }

            SetVerticesDirty();
        }

        // move particles and remove dead ones
        void Update()
        {
            if (particles.Count == 0) return;

            float dt = Time.unscaledDeltaTime;
            float drag = Mathf.Exp(-1.8f * dt);

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                p.age += dt;

                if (p.age >= p.life)
                {
                    particles[i] = particles[particles.Count - 1];
                    particles.RemoveAt(particles.Count - 1);
                    continue;
                }

                p.velocity = p.velocity * drag + Vector2.up * gravity * dt;
                p.position += p.velocity * dt;
                p.angle += p.spin * dt;
                particles[i] = p;
            }

            SetVerticesDirty();
        }

        // draw each particle as a quad
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            foreach (Particle p in particles)
            {
                float fade = 1f - p.age / p.life;
                Vector2 along = new Vector2(Mathf.Cos(p.angle), Mathf.Sin(p.angle));
                Vector2 across = new Vector2(-along.y, along.x);
                Vector2 tip = along * p.size * aspect * 0.5f;
                Vector2 side = across * p.size * 0.5f;
                Color tint = p.color * color;
                tint.a *= Mathf.Clamp01(fade * 2f);
                UiMesh.AddQuad(vh, p.position - tip - side, p.position - tip + side, p.position + tip + side, p.position + tip - side, tint);
            }
        }
    }
}
