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

    private Ladder? _climbingLadder;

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
        _climbingLadder = null;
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

        // Avvio arrampicata su qualsiasi scala raggiungibile
        if (!IsClimbing && (up || down))
        {
            Ladder? candidate = ladders.FirstOrDefault(l => l.CanPlayerAttach(Position.X, Position.Y, verticalMargin: 16f));
            if (candidate is not null)
            {
                bool canGoUp = up && Position.Y > candidate.TopY - 8f;
                bool canGoDown = down && Position.Y < candidate.BottomY + 8f;

                if (canGoUp || canGoDown)
                {
                    IsClimbing = true;
                    IsGrounded = false;
                    _climbingLadder = candidate;
                    Position.X = candidate.X;
                    Velocity = Vector2.Zero;
                }
            }
        }

        // Gestione movimento lungo la scala attiva
        if (IsClimbing && _climbingLadder is not null)
        {
            float climbDir = 0f;
            if (up) climbDir -= 1f;
            if (down) climbDir += 1f;

            // Consenti anche di staccarsi lateralmente con Sinistra/Destra se si vuole
            if (MathF.Abs(climbDir) < 0.01f && (left || right))
            {
                IsClimbing = false;
                _climbingLadder = null;
            }
            else
            {
                Velocity = new Vector2(0f, climbDir * climbSpeed);
                Position.Y += Velocity.Y * dt;

                if (Position.Y <= _climbingLadder.TopY)
                {
                    Position.Y = _climbingLadder.TopY;
                    if (!down)
                    {
                        ExitLadder(girders);
                    }
                }
                else if (Position.Y >= _climbingLadder.BottomY)
                {
                    Position.Y = _climbingLadder.BottomY;
                    if (!up)
                    {
                        ExitLadder(girders);
                    }
                }

                return;
            }
        }

        // Movimento orizzontale e salto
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
            Girder? currentGirder = FindGirderBelow(girders, Position.X, previousY, tolerance: 10f);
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

    private void ExitLadder(IReadOnlyList<Girder> girders)
    {
        IsClimbing = false;
        _climbingLadder = null;
        Velocity = Vector2.Zero;

        Girder? girder = FindGirderBelow(girders, Position.X, Position.Y, tolerance: 12f);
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
            if (prevY <= surfaceY + 5f && currY >= surfaceY - 1f && currY <= surfaceY + 14f)
                return girder;
        }

        return null;
    }
}