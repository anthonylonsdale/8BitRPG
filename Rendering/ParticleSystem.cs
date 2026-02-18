using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CastleBuilder.Rendering;

public class ParticleSystem
{
    private const int MaxParticles = 100;
    private readonly List<Particle> _particles = new(MaxParticles);
    private readonly Random _random = new(42);

    public void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Age += dt;
            if (p.Age >= p.Lifetime)
            {
                _particles.RemoveAt(i);
                continue;
            }

            p.Velocity += p.Acceleration * dt;
            p.Position += p.Velocity * dt;
            _particles[i] = p;
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        foreach (var particle in _particles)
        {
            float lifeT = 1f - particle.Age / particle.Lifetime;
            var color = particle.Color * lifeT;
            int size = Math.Max(1, (int)(particle.Size * (0.7f + lifeT * 0.3f)));
            var rect = new Rectangle((int)particle.Position.X, (int)particle.Position.Y, size, size);
            spriteBatch.Draw(pixel, rect, color);
        }
    }

    public void SpawnDust(Vector2 origin, int count = 14)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = MathHelper.Lerp(-MathF.PI, 0f, (float)_random.NextDouble());
            float speed = 20f + (float)_random.NextDouble() * 30f;
            AddParticle(new Particle
            {
                Position = origin + new Vector2((float)_random.NextDouble() * 16f - 8f, 0f),
                Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed + new Vector2(0f, 20f),
                Acceleration = new Vector2(0f, 18f),
                Lifetime = 0.5f + (float)_random.NextDouble() * 0.25f,
                Age = 0f,
                Size = 2f + (float)_random.NextDouble() * 2f,
                Color = new Color(140, 100, 70)
            });
        }
    }

    public void SpawnSmoke(Vector2 origin)
    {
        AddParticle(new Particle
        {
            Position = origin + new Vector2((float)_random.NextDouble() * 6f - 3f, (float)_random.NextDouble() * 3f),
            Velocity = new Vector2((float)_random.NextDouble() * 10f - 5f, -18f - (float)_random.NextDouble() * 12f),
            Acceleration = new Vector2(0f, -2f),
            Lifetime = 1.4f + (float)_random.NextDouble() * 0.6f,
            Age = 0f,
            Size = 3f + (float)_random.NextDouble() * 2f,
            Color = new Color(175, 175, 175, 200)
        });
    }

    private void AddParticle(Particle particle)
    {
        if (_particles.Count >= MaxParticles)
            _particles.RemoveAt(0);
        _particles.Add(particle);
    }

    private struct Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 Acceleration;
        public float Lifetime;
        public float Age;
        public float Size;
        public Color Color;
    }
}
