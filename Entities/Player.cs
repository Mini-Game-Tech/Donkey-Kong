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

        // Avvio arrampicata: freccia SU sale, freccia GIÙ scende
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

        // Movimento sulla scala
        if (IsClimbing && _climbingLadder is not null)
        {
            Ladder ladder = _climbingLadder;

            // Mantieni il giocatore centrato sulla scala
            Position.X = ladder.X;
            Velocity.X = 0f;

            float climbDir = 0f;
            if (up) climbDir -= 1f;
            if (down) climbDir += 1f;

            // Permetti di scendere lateralmente solo se non si sta salendo/scendendo
            if (MathF.Abs(climbDir) < 0.01f && (left || right))
            {
                bool atTop = MathF.Abs(Position.Y - ladder.TopY) <= 2f;
                bool atBottom = MathF.Abs(Position.Y - ladder.BottomY) <= 2f;
                if (atTop || atBottom)
                {
                    IsClimbing = false;
                    _climbingLadder = null;
                    if (atTop)
                        SnapToGirderAtY(girders, ladder.X, ladder.TopY);
                    else
                        SnapToGirderAtY(girders, ladder.X, ladder.BottomY);
                    // prosegue con movimento normale in questo frame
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

                // Uscita in cima: continuando a premere SU si arriva sulla piattaforma superiore
                if (Position.Y <= ladder.TopY)
                {
                    Position.Y = ladder.TopY;
                    if (up && !down)
                    {
                        IsClimbing = false;
                        _climbingLadder = null;
                        SnapToGirderAtY(girders, ladder.X, ladder.TopY);
                        return;
                    }

                    // Fermati in cima ma resta agganciato (così puoi premere GIÙ)
                    Velocity.Y = 0f;
                    return;
                }

                // Uscita in fondo: continuando a premere GIÙ si arriva sulla piattaforma inferiore
                if (Position.Y >= ladder.BottomY)
                {
                    Position.Y = ladder.BottomY;
                    if (down && !up)
                    {
                        IsClimbing = false;
                        _climbingLadder = null;
                        SnapToGirderAtY(girders, ladder.X, ladder.BottomY);
                        return;
                    }

                    // Fermati in fondo ma resta agganciato (così puoi premere SU)
                    Velocity.Y = 0f;
                    return;
                }

                return;
            }
        }

        // Movimento orizzontale e salto
        float inputX = 0f;
        if (left && !right)
        {
            inputX = -1f;
            FacingLeft = true;
        }
        else if (right && !left)
        {
            inputX = 1f;
            FacingLeft = false;
        }
        // se non premi nulla, mantiene l'ultimo facing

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
            Girder? support = FindGirderBelow(girders, Position.X, previousY, tolerance: 14f)
                              ?? FindGirderBelow(girders, Position.X, Position.Y, tolerance: 14f);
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
            const float verticalMargin = 12f;
            if (!ladder.CanPlayerAttach(x, y, verticalMargin))
                continue;

            float distX = MathF.Abs(x - ladder.X);
            if (distX > ladder.HalfWidth)
                continue;

            bool nearTop = MathF.Abs(y - ladder.TopY) <= verticalMargin;
            bool nearBottom = MathF.Abs(y - ladder.BottomY) <= verticalMargin;
            bool inside = y > ladder.TopY + 1f && y < ladder.BottomY - 1f;

            // SU: solo se sei in basso o dentro la scala
            // GIÙ: solo se sei in alto o dentro la scala
            bool canUse = (wantsUp && (nearBottom || inside)) || (wantsDown && (nearTop || inside));
            if (!canUse)
                continue;

            float score = distX;
            if (score < bestScore)
            {
                bestScore = score;
                best = ladder;
            }
        }

        return best;
    }

    private void SnapToGirderAtY(IReadOnlyList<Girder> girders, float x, float targetY)
    {
        Girder? girder = FindGirderNear(girders, x, targetY, tolerance: 12f);
        if (girder is not null)
        {
            Position.X = x;
            Position.Y = girder.GetSurfaceYAt(x);
            IsGrounded = true;
            Velocity = Vector2.Zero;
            return;
        }

        // fallback: appoggiati comunque al punto richiesto
        Position.X = x;
        Position.Y = targetY;
        IsGrounded = true;
        Velocity = Vector2.Zero;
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