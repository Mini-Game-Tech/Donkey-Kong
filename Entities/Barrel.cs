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
        if (!IsActive)
            return;

        if (IsClimbingDown && _currentLadder is not null)
        {
            Position.Y += climbSpeed * dt;
            _spinAngle += RollDirection * 180f * dt;

            if (Position.Y >= _currentLadder.BottomY)
            {
                Position.Y = _currentLadder.BottomY;
                IsClimbingDown = false;
                _currentLadder = null;

                Girder? belowGirder = girders.FirstOrDefault(g => g.ContainsX(Position.X) && MathF.Abs(g.GetSurfaceYAt(Position.X) - Position.Y) <= 8f);
                if (belowGirder is not null)
                {
                    Position.Y = belowGirder.GetSurfaceYAt(Position.X);
                    RollDirection = belowGirder.GetRollDirection();
                }
            }

            if (Position.Y > levelHeight + 20f)
                IsActive = false;

            return;
        }

        Position.X += RollDirection * rollSpeed * dt;
        _spinAngle += RollDirection * 320f * dt;

        Girder? girder = FindGirder(girders, Position.X, Position.Y);
        if (girder is not null)
        {
            Position.Y = girder.GetSurfaceYAt(Position.X);

            if (Position.X <= 4f)
            {
                Position.X = 4f;
                RollDirection = 1;
            }
            else if (Position.X >= levelWidth - 4f)
            {
                Position.X = levelWidth - 4f;
                RollDirection = -1;
            }

            Ladder? candidateLadder = ladders.FirstOrDefault(l =>
                l.CanBarrelsClimb &&
                MathF.Abs(Position.X - l.X) <= 3.5f &&
                MathF.Abs(Position.Y - l.TopY) <= 6f
            );

            if (candidateLadder is not null && Random.Shared.NextSingle() < climbChance * dt * 12f)
            {
                IsClimbingDown = true;
                _currentLadder = candidateLadder;
                Position.X = candidateLadder.X;
            }
        }
        else
        {
            Position.Y += fallSpeed * dt;
        }

        if (Position.Y > levelHeight + 24f || Position.X < -24f || Position.X > levelWidth + 24f)
        {
            IsActive = false;
        }
    }

    public float GetRotation() => _spinAngle;

    private static Girder? FindGirder(IReadOnlyList<Girder> girders, float x, float y)
    {
        Girder? best = null;
        float bestDiff = float.MaxValue;

        foreach (var girder in girders)
        {
            if (!girder.ContainsX(x))
                continue;

            float surfaceY = girder.GetSurfaceYAt(x);
            float diff = MathF.Abs(surfaceY - y);
            if (diff <= 14f && diff < bestDiff)
            {
                bestDiff = diff;
                best = girder;
            }
        }

        return best;
    }
}