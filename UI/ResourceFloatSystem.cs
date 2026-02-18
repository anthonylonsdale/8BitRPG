using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CastleBuilder.UI;

public class ResourceFloatSystem
{
    private const float Lifetime = 1.5f;
    private readonly List<ResourceFloat> _effects = new();

    public void Spawn(string text, Vector2 position, Color color)
    {
        _effects.Add(new ResourceFloat(text, position, color, 0f));
    }

    public void Update(float dt)
    {
        for (int i = _effects.Count - 1; i >= 0; i--)
        {
            var fx = _effects[i];
            fx.Age += dt;
            fx.Position += new Vector2(0f, -18f * dt);
            if (fx.Age >= Lifetime)
                _effects.RemoveAt(i);
            else
                _effects[i] = fx;
        }
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        foreach (var fx in _effects)
        {
            float t = Math.Clamp(fx.Age / Lifetime, 0f, 1f);
            float alpha = 1f - t;
            spriteBatch.DrawString(font, fx.Text, fx.Position + new Vector2(1f, 1f), new Color(10, 10, 10, 180) * alpha);
            spriteBatch.DrawString(font, fx.Text, fx.Position, fx.Color * alpha);
        }
    }

    private struct ResourceFloat
    {
        public ResourceFloat(string text, Vector2 position, Color color, float age)
        {
            Text = text;
            Position = position;
            Color = color;
            Age = age;
        }

        public string Text;
        public Vector2 Position;
        public Color Color;
        public float Age;
    }
}
