using System;
using System.Collections.Generic;
using InfiniteBackroomsManager.Rendering;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>
/// Visual feedback that is not part of the rules: particles, stamps and screen shake.
/// When the player turns motion effects off, particles and shake are skipped, but the mark of
/// the stamp stays, because it shows the reach of the stamp.
/// </summary>
public sealed class ShiftEffects
{
    private const int MaxParticles = 300;
    private const float StampSeconds = 0.45f;

    private readonly List<Particle> _particles = new();
    private readonly Random _random = new();
    private float _shake;
    private Vector2 _stampCenter;
    private float _stampRadius;
    private float _stampLeft;

    /// <summary>True to show particles and shake.</summary>
    public bool MotionEnabled { get; set; } = true;

    /// <summary>Current shake offset to add to everything drawn in the room.</summary>
    public Vector2 ShakeOffset { get; private set; }

    /// <summary>Starts a shake (the strongest request wins).</summary>
    /// <param name="strength">Pixels of shake.</param>
    public void Shake(float strength) => _shake = MathF.Max(_shake, strength);

    /// <summary>Throws a few particles in every direction.</summary>
    /// <param name="position">Screen position.</param>
    /// <param name="color">Particle color.</param>
    /// <param name="count">How many.</param>
    /// <param name="speed">Typical speed in pixels per second.</param>
    public void Burst(Vector2 position, Color color, int count, float speed = 130f)
    {
        if (!MotionEnabled)
        {
            return;
        }

        for (var i = 0; i < count && _particles.Count < MaxParticles; i++)
        {
            var angle = (float)(_random.NextDouble() * Math.Tau);
            var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed * (0.4f + (float)_random.NextDouble());
            _particles.Add(new Particle(position, velocity, color, 0.5f + (float)_random.NextDouble() * 0.4f, 3f + (float)_random.NextDouble() * 3f));
        }
    }

    /// <summary>Shows the reach of the stamp for a moment.</summary>
    /// <param name="center">Screen position.</param>
    /// <param name="radius">Reach.</param>
    public void Stamp(Vector2 center, float radius)
    {
        _stampCenter = center;
        _stampRadius = radius;
        _stampLeft = StampSeconds;
    }

    /// <summary>Forgets everything on screen: the manager walked into another room.</summary>
    public void Clear()
    {
        _particles.Clear();
        _stampLeft = 0f;
    }

    /// <summary>Moves and ages everything.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        _stampLeft = MathF.Max(0f, _stampLeft - deltaSeconds);
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            particle.Life -= deltaSeconds;
            particle.Position += particle.Velocity * deltaSeconds;
            particle.Velocity *= MathF.Exp(-3f * deltaSeconds);
            if (particle.Life <= 0f)
            {
                _particles.RemoveAt(i);
            }
        }

        // Exponential decay: the shake fades the same way at any frame rate.
        _shake *= MathF.Exp(-9f * deltaSeconds);
        ShakeOffset = !MotionEnabled || _shake < 0.3f
            ? Vector2.Zero
            : new Vector2((float)_random.NextDouble() * 2f - 1f, (float)_random.NextDouble() * 2f - 1f) * _shake;
    }

    /// <summary>Draws the particles and the stamp.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        if (_stampLeft > 0f)
        {
            var alpha = _stampLeft / StampSeconds;
            var red = new Color(206, 34, 40);
            renderer.FillCircle(_stampCenter, _stampRadius, red * (0.16f * alpha));
            renderer.DrawRing(_stampCenter, _stampRadius, 5f, red * alpha);
            renderer.DrawRing(_stampCenter, _stampRadius - 10f, 2f, red * alpha);
        }

        foreach (var particle in _particles)
        {
            renderer.FillCircle(particle.Position, particle.Size, particle.Color * MathF.Min(1f, particle.Life * 2f));
        }
    }

    private sealed class Particle
    {
        public Particle(Vector2 position, Vector2 velocity, Color color, float life, float size)
        {
            Position = position;
            Velocity = velocity;
            Color = color;
            Life = life;
            Size = size;
        }

        public Vector2 Position { get; set; }

        public Vector2 Velocity { get; set; }

        public Color Color { get; }

        public float Life { get; set; }

        public float Size { get; }
    }
}
