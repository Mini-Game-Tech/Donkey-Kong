using System.Numerics;
using Donkey_Kong.World;
using Raylib_cs;

namespace Donkey_Kong.Entities;

public sealed class Barrel
{
    public Vector2 Position;
    public int RollDirection { get; private set; } = 1;
    public bool IsClimbingDown { get; private set; }
    public bool IsActive { get; set; } = true;
    public bool HasScoredJump { get; set; }

    public float Radius { get; set; } = 6f;

    private Ladder? _currentLadder;
    private float _spinAngle;

    public Rectangle Hitbox => new(
        Position.X - Radius * 0.85f,
        Position.Y - Radius * 1.70f,
        Radius * 1.70f,
        Radius * 1.70f
    );

    public void Spawn(Vector2 spawnPos, int initialDirection = 1)
    {
        Position = spawnPos;
        RollDirection = initialDirection;
        IsClimbingDown = false;
        _currentLadder = null;
        IsActive = true;
        HasScoredJump = false;
        _spinAngle = 0f;
    }

    public void Update(
        float dt,
        IReadOnlyList<Girder> girders,
        IReadOnlyList<Ladder> ladders,
        float levelWidth,
        float levelHeight,
        float rollSpeed,
        float fallSpeed,
        float climbSpeed,
        float climbChance)
    {
        if (!IsActive) return;

        if (IsClimbingDown && _currentLadder is not null)
        {
            Position.Y += climbSpeed * dt;
            _spinAngle += RollDirection * 180f * dt;

            if (Position.Y >= _currentLadder.BottomY)
            {
                Position.Y = _currentLadder.BottomY;
                IsClimbingDown = false;
                _currentLadder = null;
                Girder? below = FindGirder(girders, Position.X, Position.Y);
                if (below is not null)
                {
                    Position.Y = below.GetSurfaceYAt(Position.X);
                    // roll "downhill" visually by alternating by floor
                    RollDirection = Position.X < levelWidth * 0.5f ? 1 : -1;
                }
            }

            if (Position.Y > levelHeight + 30f) IsActive = false;
            return;
        }

        Position.X += RollDirection * rollSpeed * dt;
        _spinAngle += RollDirection * 320f * dt;

        Girder? girder = FindGirder(girders, Position.X, Position.Y);
        if (girder is not null)
        {
            Position.Y = girder.GetSurfaceYAt(Position.X);

            // bounce off walls
            if (Position.X <= 6f) { Position.X = 6f; RollDirection = 1; }
            else if (Position.X >= levelWidth - 6f) { Position.X = levelWidth - 6f; RollDirection = -1; }

            // maybe take a ladder down
            Ladder? candidate = ladders.FirstOrDefault(l =>
                l.CanBarrelsClimb &&
                MathF.Abs(Position.X - l.X) <= 4f &&
                MathF.Abs(Position.Y - l.TopY) <= 6f);

            if (candidate is not null && Random.Shared.NextSingle() < climbChance * dt * 10f)
            {
                IsClimbingDown = true;
                _currentLadder = candidate;
                Position.X = candidate.X;
            }
        }
        else
        {
            Position.Y += fallSpeed * dt;
        }

        if (Position.Y > levelHeight + 30f || Position.X < -40f || Position.X > levelWidth + 40f)
            IsActive = false;
    }

    public float GetRotation() => _spinAngle;

    private static Girder? FindGirder(IReadOnlyList<Girder> girders, float x, float y)
    {
        Girder? best = null;
        float bestDiff = float.MaxValue;
        foreach (var girder in girders)
        {
            if (!girder.ContainsX(x)) continue;
            float surfaceY = girder.GetSurfaceYAt(x);
            float diff = MathF.Abs(surfaceY - y);
            if (diff <= 10f && diff < bestDiff) { bestDiff = diff; best = girder; }
        }
        return best;
    }
}
