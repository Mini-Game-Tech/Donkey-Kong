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
            Ladder? candidate = FindBestLadder(ladders, Position.X, Position.Y, up, down);
            if (candidate is not null)
            {
                IsClimbing = true;
                IsGrounded = false;
                _climbingLadder = candidate;
                Position.X = candidate.X;
                Velocity = Vector2.Zero;
            }
        }

        // Gestione movimento lungo la scala attiva
        if (IsClimbing && _climbingLadder is not null)
        {
            float climbDir = 0f;
            if (up) climbDir -= 1f;
            if (down) climbDir += 1f;

            // Salto dalla scala solo se esplicitamente richiesto (evita detach accidentali)
            if (jumpPressed && (left || right) && MathF.Abs(climbDir) < 0.01f)
            {
                IsClimbing = false;
                _climbingLadder = null;
                IsGrounded = false;
                Velocity = new Vector2((left ? -1f : 1f) * moveSpeed * 0.7f, jumpVelocity * 0.55f);
                Position.X += Velocity.X * dt;
                Position.X = Math.Clamp(Position.X, Width * 0.5f, levelWidth - Width * 0.5f);
                Position.Y += Velocity.Y * dt;
                return;
            }

            // Consenti di staccarsi lateralmente solo ai bordi della scala (top/bottom)
            bool atTop = Position.Y <= _climbingLadder.TopY + 1.5f;
            bool atBottom = Position.Y >= _climbingLadder.BottomY - 1.5f;
            if (MathF.Abs(climbDir) < 0.01f && (left || right) && (atTop || atBottom))
            {
                Ladder current = _climbingLadder;
                IsClimbing = false;
                _climbingLadder = null;
                if (atTop)
                    ExitLadderAtTop(girders, current);
                else
                    ExitLadderAtBottom(girders, current);
                // continue into normal movement this frame (allows immediate walk away)
            }
            else
            {
                // Keep centered on ladder
                Position.X = _climbingLadder.X;
                Velocity = new Vector2(0f, climbDir * climbSpeed);
                Position.Y += Velocity.Y * dt;

                if (Position.Y <= _climbingLadder.TopY)
                {
                    Position.Y = _climbingLadder.TopY;
                    // Su in cima = esci sulla piattaforma superiore
                    if (up && !down)
                    {
                        ExitLadderAtTop(girders, _climbingLadder);
                        return;
                    }
                    // Giù = inizia a scendere
                    if (down)
                    {
                        // continue climbing down (already moved)
                    }
                    else
                    {
                        // Nessun input verticale: resta fermo in cima alla scala, pronto a scendere o camminare
                        Velocity = Vector2.Zero;
                        if (left || right)
                        {
                            ExitLadderAtTop(girders, _climbingLadder);
                        }
                        else
                        {
                            // keep attached at top so DOWN works immediately next frame
                            return;
                        }
                    }
                }

                if (IsClimbing && _climbingLadder is not null && Position.Y >= _climbingLadder.BottomY)
                {
                    Position.Y = _climbingLadder.BottomY;
                    // Giù al fondo = esci sulla piattaforma inferiore
                    if (down && !up)
                    {
                        ExitLadderAtBottom(girders, _climbingLadder);
                        return;
                    }
                    // Su = risali
                    if (up)
                    {
                        // continue climbing up
                    }
                    else
                    {
                        Velocity = Vector2.Zero;
                        if (left || right)
                        {
                            ExitLadderAtBottom(girders, _climbingLadder);
                        }
                        else
                        {
                            // keep attached at bottom so UP works immediately next frame
                            return;
                        }
                    }
                }

                if (IsClimbing)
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
            Girder? currentGirder = FindGirderBelow(girders, Position.X, previousY, tolerance: 12f);
            if (currentGirder is null)
                currentGirder = FindGirderBelow(girders, Position.X, Position.Y, tolerance: 12f);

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

    private Ladder? FindBestLadder(IReadOnlyList<Ladder> ladders, float x, float y, bool wantsUp, bool wantsDown)
    {
        Ladder? best = null;
        float bestScore = float.MaxValue;

        foreach (var ladder in ladders)
        {
            const float verticalMargin = 14f;
            if (!ladder.CanPlayerAttach(x, y, verticalMargin))
                continue;

            float distX = MathF.Abs(x - ladder.X);
            if (distX > ladder.HalfWidth)
                continue;

            bool nearTop = MathF.Abs(y - ladder.TopY) <= verticalMargin;
            bool nearBottom = MathF.Abs(y - ladder.BottomY) <= verticalMargin;
            bool inside = y > ladder.TopY + 2f && y < ladder.BottomY - 2f;

            bool canUse =
                (wantsUp && (nearBottom || inside)) ||
                (wantsDown && (nearTop || inside));

            if (!canUse)
                continue;

            // Prefer ladders where player is actually aligned
            float score = distX + (inside ? 0f : 1f);
            if (score < bestScore)
            {
                bestScore = score;
                best = ladder;
            }
        }

        return best;
    }

    private void ExitLadderAtTop(IReadOnlyList<Girder> girders, Ladder ladder)
    {
        IsClimbing = false;
        _climbingLadder = null;
        Velocity = Vector2.Zero;

        Girder? girder = FindGirderNear(girders, ladder.X, ladder.TopY, tolerance: 10f);
        if (girder is not null)
        {
            Position.X = ladder.X;
            Position.Y = girder.GetSurfaceYAt(ladder.X);
            IsGrounded = true;
        }
        else
        {
            // Stay on top of ladder if no girder found
            Position.Y = ladder.TopY;
            IsGrounded = false;
        }
    }

    private void ExitLadderAtBottom(IReadOnlyList<Girder> girders, Ladder ladder)
    {
        IsClimbing = false;
        _climbingLadder = null;
        Velocity = Vector2.Zero;

        Girder? girder = FindGirderNear(girders, ladder.X, ladder.BottomY, tolerance: 10f);
        if (girder is not null)
        {
            Position.X = ladder.X;
            Position.Y = girder.GetSurfaceYAt(ladder.X);
            IsGrounded = true;
        }
        else
        {
            Position.Y = ladder.BottomY;
            IsGrounded = true;
        }
    }

    private static Girder? FindGirderNear(IReadOnlyList<Girder> girders, float x, float y, float tolerance)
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