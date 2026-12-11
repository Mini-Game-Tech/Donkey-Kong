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

    public float Width { get; set; } = 12f;
    public float Height { get; set; } = 16f;

    private Ladder? _climbingLadder;

    public Rectangle Hitbox => new(
        Position.X - Width * 0.35f,
        Position.Y - Height * 0.90f,
        Width * 0.70f,
        Height * 0.85f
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

        // Start climbing
        if (!IsClimbing && (up || down))
        {
            Ladder? candidate = FindAttachableLadder(ladders, Position.X, Position.Y, up, down);
            if (candidate is not null)
            {
                IsClimbing = true;
                IsGrounded = false;
                _climbingLadder = candidate;
                Position.X = candidate.X;
                Velocity = Vector2.Zero;
            }
        }

        if (IsClimbing && _climbingLadder is not null)
        {
            Ladder ladder = _climbingLadder;
            Position.X = ladder.X;
            Velocity.X = 0f;

            float climbDir = 0f;
            if (up) climbDir -= 1f;
            if (down) climbDir += 1f;

            // Allow leaving ladder sideways only at its ends
            if (MathF.Abs(climbDir) < 0.01f && (left || right))
            {
                bool atTop = MathF.Abs(Position.Y - ladder.TopY) <= 2f;
                bool atBottom = MathF.Abs(Position.Y - ladder.BottomY) <= 2f;
                if (atTop || atBottom)
                {
                    IsClimbing = false;
                    _climbingLadder = null;
                    SnapToGirder(ladders: ladders, girders: girders, x: ladder.X, y: atTop ? ladder.TopY : ladder.BottomY);
                    // fall through to normal movement
                }
                else
                {
                    Velocity.Y = 0f;
                    return;
                }
            }
            else
            {
                Velocity.Y = climbDir * climbSpeed;
                Position.Y += Velocity.Y * dt;

                // top
                if (Position.Y <= ladder.TopY)
                {
                    Position.Y = ladder.TopY;
                    if (up && !down)
                    {
                        IsClimbing = false;
                        _climbingLadder = null;
                        SnapToGirder(ladders, girders, ladder.X, ladder.TopY);
                        Velocity = Vector2.Zero;
                        return;
                    }
                    Velocity.Y = 0f;
                    return;
                }

                // bottom
                if (Position.Y >= ladder.BottomY)
                {
                    Position.Y = ladder.BottomY;
                    if (down && !up)
                    {
                        IsClimbing = false;
                        _climbingLadder = null;
                        SnapToGirder(ladders, girders, ladder.X, ladder.BottomY);
                        Velocity = Vector2.Zero;
                        return;
                    }
                    Velocity.Y = 0f;
                    return;
                }

                return;
            }
        }

        // Horizontal movement
        float inputX = 0f;
        if (left && !right) { inputX = -1f; FacingLeft = true; }
        else if (right && !left) { inputX = 1f; FacingLeft = false; }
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
            Girder? support = FindGirderBelow(girders, Position.X, previousY, 10f)
                              ?? FindGirderBelow(girders, Position.X, Position.Y, 10f);
            if (support is not null)
            {
                Position.Y = support.GetSurfaceYAt(Position.X);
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
                Girder? landing = FindLandingGirder(girders, Position.X, previousY, Position.Y);
                if (landing is not null)
                {
                    Position.Y = landing.GetSurfaceYAt(Position.X);
                    Velocity.Y = 0f;
                    IsGrounded = true;
                }
            }
        }
    }

    private Ladder? FindAttachableLadder(IReadOnlyList<Ladder> ladders, float x, float y, bool wantsUp, bool wantsDown)
    {
        Ladder? best = null;
        float bestScore = float.MaxValue;
        foreach (var ladder in ladders)
        {
            if (!ladder.CanPlayerAttach(x, y, verticalMargin: 10f, horizontalReach: Width * 0.45f))
                continue;

            bool nearTop = MathF.Abs(y - ladder.TopY) <= 10f;
            bool nearBottom = MathF.Abs(y - ladder.BottomY) <= 10f;
            bool inside = y > ladder.TopY + 1f && y < ladder.BottomY - 1f;
            bool canUse = (wantsUp && (nearBottom || inside)) || (wantsDown && (nearTop || inside));
            if (!canUse) continue;

            float score = MathF.Abs(x - ladder.X);
            if (score < bestScore) { bestScore = score; best = ladder; }
        }
        return best;
    }

    private void SnapToGirder(IReadOnlyList<Ladder> ladders, IReadOnlyList<Girder> girders, float x, float y)
    {
        Girder? g = FindGirderNear(girders, x, y, 10f);
        if (g is not null)
        {
            Position.X = x;
            Position.Y = g.GetSurfaceYAt(x);
            IsGrounded = true;
            Velocity = Vector2.Zero;
            return;
        }
        Position.X = x;
        Position.Y = y;
        IsGrounded = true;
        Velocity = Vector2.Zero;
    }

    private static Girder? FindGirderNear(IReadOnlyList<Girder> girders, float x, float y, float tolerance)
    {
        Girder? best = null;
        float bestDiff = float.MaxValue;
        foreach (var girder in girders)
        {
            if (!girder.ContainsX(x)) continue;
            float surfaceY = girder.GetSurfaceYAt(x);
            float diff = MathF.Abs(surfaceY - y);
            if (diff <= tolerance && diff < bestDiff) { bestDiff = diff; best = girder; }
        }
        return best;
    }

    private static Girder? FindGirderBelow(IReadOnlyList<Girder> girders, float x, float y, float tolerance)
    {
        Girder? best = null;
        float bestDiff = float.MaxValue;
        foreach (var girder in girders)
        {
            if (!girder.ContainsX(x)) continue;
            float surfaceY = girder.GetSurfaceYAt(x);
            float diff = MathF.Abs(surfaceY - y);
            if (diff <= tolerance && diff < bestDiff) { bestDiff = diff; best = girder; }
        }
        return best;
    }

    private static Girder? FindLandingGirder(IReadOnlyList<Girder> girders, float x, float prevY, float currY)
    {
        foreach (var girder in girders)
        {
            if (!girder.ContainsX(x)) continue;
            float surfaceY = girder.GetSurfaceYAt(x);
            if (prevY <= surfaceY + 4f && currY >= surfaceY - 1f && currY <= surfaceY + 12f)
                return girder;
        }
        return null;
    }
}
