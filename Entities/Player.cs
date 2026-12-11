using System.Numerics;
using Donkey_Kong.World;
using Raylib_cs;

namespace Donkey_Kong.Entities;

public sealed class Player
{
    public Vector2 Position;
    public Vector2 Velocity;
    public bool IsGrounded;
    public bool IsClimbing;
    public bool FacingLeft;

    public float Width { get; set; } = 14f;
    public float Height { get; set; } = 16f;

    public Rectangle Hitbox => new(
        Position.X - Width * 0.35f,
        Position.Y - Height * 0.85f,
        Width * 0.70f,
        Height * 0.80f
    );

    public void Reset(Vector2 spawnPosition)
    {
        Position = spawnPosition;
        Velocity = Vector2.Zero;
        IsGrounded = true;
        IsClimbing = false;
        FacingLeft = false;
    }

    public void Update(
        float dt,
        IReadOnlyList<Girder> girders,
        IReadOnlyList<Ladder> ladders,
        float levelWidth,
        float moveSpeed,
        float climbSpeed,
        float jumpVelocity,
        float gravity)
    {
        bool left = Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A);
        bool right = Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D);
        bool up = Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W);
        bool down = Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S);
        bool jumpPressed = Raylib.IsKeyPressed(KeyboardKey.Space);

        Ladder? activeLadder = ladders.FirstOrDefault(l => l.CanPlayerAttach(Position.X, Position.Y));

        if (!IsClimbing && activeLadder is not null && (up || down))
        {
            IsClimbing = true;
            IsGrounded = false;
            Position.X = activeLadder.X;
            Velocity = Vector2.Zero;
        }

        if (IsClimbing)
        {
            float climbDir = 0f;
            if (up) climbDir -= 1f;
            if (down) climbDir += 1f;

            Velocity = new Vector2(0f, climbDir * climbSpeed);
            Position.Y += Velocity.Y * dt;

            if (activeLadder is null || Position.Y <= activeLadder.TopY)
            {
                if (activeLadder is not null)
                    Position.Y = activeLadder.TopY;

                IsClimbing = false;
                Velocity = Vector2.Zero;
                SnapToGirderIfClose(girders);
            }
            else if (Position.Y >= activeLadder.BottomY && down)
            {
                Position.Y = activeLadder.BottomY;
                IsClimbing = false;
                Velocity = Vector2.Zero;
                SnapToGirderIfClose(girders);
            }

            return;
        }

        float inputX = 0f;
        if (left)
        {
            inputX -= 1f;
            FacingLeft = true;
        }
        if (right)
        {
            inputX += 1f;
            FacingLeft = false;
        }

        Velocity.X = inputX * moveSpeed;

        if (IsGrounded && jumpPressed)
        {
            Velocity.Y = jumpVelocity;
            IsGrounded = false;
        }

        float previousY = Position.Y;

        Position.X += Velocity.X * dt;
        Position.X = Math.Clamp(Position.X, Width * 0.5f, levelWidth - Width * 0.5f);

        if (IsGrounded)
        {
            Girder? currentGirder = FindGirderBelow(girders, Position.X, previousY, tolerance: 8f);
            if (currentGirder is not null)
            {
                Position.Y = currentGirder.GetSurfaceYAt(Position.X);
                Velocity.Y = 0f;
            }
            else
            {
                IsGrounded = false;
            }
        }

        if (!IsGrounded)
        {
            Velocity.Y += gravity * dt;
            Position.Y += Velocity.Y * dt;

            if (Velocity.Y >= 0f)
            {
                Girder? landingGirder = FindLandingGirder(girders, Position.X, previousY, Position.Y);
                if (landingGirder is not null)
                {
                    Position.Y = landingGirder.GetSurfaceYAt(Position.X);
                    Velocity.Y = 0f;
                    IsGrounded = true;
                }
            }
        }
    }

    private void SnapToGirderIfClose(IReadOnlyList<Girder> girders)
    {
        Girder? girder = FindGirderBelow(girders, Position.X, Position.Y, tolerance: 6f);
        if (girder is not null)
        {
            Position.Y = girder.GetSurfaceYAt(Position.X);
            IsGrounded = true;
        }
    }

    private static Girder? FindGirderBelow(IReadOnlyList<Girder> girders, float x, float y, float tolerance)
    {
        Girder? best = null;
        float bestDiff = float.MaxValue;

        foreach (var girder in girders)
        {
            if (!girder.ContainsX(x))
                continue;

            float surfaceY = girder.GetSurfaceYAt(x);
            float diff = MathF.Abs(surfaceY - y);
            if (diff <= tolerance && diff < bestDiff)
            {
                bestDiff = diff;
                best = girder;
            }
        }

        return best;
    }

    private static Girder? FindLandingGirder(IReadOnlyList<Girder> girders, float x, float prevY, float currY)
    {
        foreach (var girder in girders)
        {
            if (!girder.ContainsX(x))
                continue;

            float surfaceY = girder.GetSurfaceYAt(x);
            if (prevY <= surfaceY + 4f && currY >= surfaceY - 1f && currY <= surfaceY + 12f)
                return girder;
        }

        return null;
    }
}