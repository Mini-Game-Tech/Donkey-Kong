using System.Numerics;
using Donkey_Kong.Core;
using Donkey_Kong.Entities;
using Donkey_Kong.World;
using Raylib_cs;

namespace Donkey_Kong.Graphics;

public sealed class Renderer
{
    public void Draw(
        GameState state,
        AssetManager assets,
        LevelData level,
        Player player,
        DonkeyKong dk,
        IReadOnlyList<Barrel> barrels,
        IReadOnlyList<Rectangle> sprites,
        int score,
        int highScore,
        int lives,
        int bonus,
        bool debugOverlay)
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);

        int screenW = Raylib.GetScreenWidth();
        int screenH = Raylib.GetScreenHeight();
        float scaleX = (float)screenW / assets.Background.Width;
        float scaleY = (float)screenH / assets.Background.Height;

        Rectangle bgSrc = new(0, 0, assets.Background.Width, assets.Background.Height);
        Rectangle bgDst = new(0, 0, screenW, screenH);
        Raylib.DrawTexturePro(assets.Background, bgSrc, bgDst, Vector2.Zero, 0f, Color.White);

        DrawHudOverlay(screenW, screenH, score, highScore, lives, bonus);

        // Pauline
        if (sprites.Count > 25)
        {
            DrawSprite(assets.SpriteSheet, sprites[25], level.PaulinePosition, player.Height * 0.95f, scaleX, scaleY, false, 0f);
        }

        // Donkey Kong
        if (sprites.Count > 32)
        {
            int dkIdx = dk.IsThrowing ? 30 : 32;
            DrawSprite(assets.SpriteSheet, sprites[dkIdx], dk.Position, dk.Height, scaleX, scaleY, false, 0f);
        }

        // Barili
        foreach (var barrel in barrels)
        {
            if (!barrel.IsActive)
                continue;

            Vector2 bPos = new(barrel.Position.X * scaleX, barrel.Position.Y * scaleY);
            float bRadius = barrel.Radius * scaleY;

            if (sprites.Count > 52)
            {
                Rectangle src = sprites[52];
                float size = bRadius * 2f;
                Rectangle dst = new(bPos.X, bPos.Y - bRadius, size, size);
                Vector2 origin = new(size * 0.5f, size * 0.5f);
                Raylib.DrawTexturePro(assets.SpriteSheet, src, dst, origin, barrel.GetRotation(), Color.White);
            }
            else
            {
                Raylib.DrawCircleV(new Vector2(bPos.X, bPos.Y - bRadius), bRadius, Color.Orange);
            }
        }

        // Giocatore (Mario)
        Vector2 pPos = new(player.Position.X * scaleX, player.Position.Y * scaleY);
        float pDrawH = player.Height * scaleY;

        if (sprites.Count > 0)
        {
            int spriteIdx = player.IsClimbing ? 6 : 0;
            Rectangle src = sprites[Math.Min(spriteIdx, sprites.Count - 1)];
            float aspect = src.Width / src.Height;
            float pDrawW = pDrawH * aspect;

            Rectangle srcFlipped = new(src.X, src.Y, player.FacingLeft ? -src.Width : src.Width, src.Height);
            Rectangle dst = new(pPos.X, pPos.Y, pDrawW, pDrawH);
            Vector2 origin = new(pDrawW * 0.5f, pDrawH);
            Raylib.DrawTexturePro(assets.SpriteSheet, srcFlipped, dst, origin, 0f, Color.White);
        }
        else
        {
            float pDrawW = player.Width * scaleX;
            Raylib.DrawRectangle((int)(pPos.X - pDrawW * 0.5f), (int)(pPos.Y - pDrawH), (int)pDrawW, (int)pDrawH, Color.Red);
        }

        if (debugOverlay)
        {
            foreach (var girder in level.Girders)
            {
                Raylib.DrawLineEx(
                    new Vector2(girder.StartX * scaleX, girder.StartY * scaleY),
                    new Vector2(girder.EndX * scaleX, girder.EndY * scaleY),
                    2f,
                    Color.Lime
                );
            }

            foreach (var ladder in level.Ladders)
            {
                Raylib.DrawLineEx(
                    new Vector2(ladder.X * scaleX, ladder.TopY * scaleY),
                    new Vector2(ladder.X * scaleX, ladder.BottomY * scaleY),
                    2f,
                    Color.SkyBlue
                );
            }

            Raylib.DrawText($"Sprites: {sprites.Count} | F1: Debug | R: Reset", 10, screenH - 24, 16, Color.Yellow);
        }

        if (state == GameState.Title)
        {
            DrawBanner(screenW, screenH, "DONKEY KONG", "Premi INVIO o SPAZIO per iniziare");
        }
        else if (state == GameState.StageClear)
        {
            DrawBanner(screenW, screenH, "LIVELLO COMPLETATO!", "Premi INVIO per continuare");
        }
        else if (state == GameState.GameOver)
        {
            DrawBanner(screenW, screenH, "GAME OVER", "Premi INVIO o R per riprovare");
        }

        Raylib.EndDrawing();
    }

    private static void DrawHudOverlay(int screenW, int screenH, int score, int highScore, int lives, int bonus)
    {
        int fontSize = Math.Max(14, (int)(12f * (screenH / 256f)));

        // Copre i blocchi verdi segnaposto nello sfondo superiore
        Raylib.DrawRectangle((int)(screenW * 0.03f), (int)(screenH * 0.032f), (int)(screenW * 0.22f), (int)(screenH * 0.035f), Color.Black);
        Raylib.DrawRectangle((int)(screenW * 0.39f), (int)(screenH * 0.032f), (int)(screenW * 0.22f), (int)(screenH * 0.035f), Color.Black);
        Raylib.DrawRectangle((int)(screenW * 0.75f), (int)(screenH * 0.195f), (int)(screenW * 0.18f), (int)(screenH * 0.032f), Color.Black);
        Raylib.DrawRectangle((int)(screenW * 0.82f), (int)(screenH * 0.095f), (int)(screenW * 0.12f), (int)(screenH * 0.032f), Color.Black);

        Raylib.DrawText($"{score:D6}", (int)(screenW * 0.04f), (int)(screenH * 0.035f), fontSize, Color.White);
        Raylib.DrawText($"{highScore:D6}", (int)(screenW * 0.40f), (int)(screenH * 0.035f), fontSize, Color.White);
        Raylib.DrawText($"{bonus:D4}", (int)(screenW * 0.77f), (int)(screenH * 0.198f), fontSize, Color.Yellow);
        Raylib.DrawText($"{lives}", (int)(screenW * 0.85f), (int)(screenH * 0.098f), fontSize, Color.Lime);
    }

    private static void DrawSprite(
        Texture2D sheet,
        Rectangle src,
        Vector2 worldPos,
        float drawHeight,
        float scaleX,
        float scaleY,
        bool flipX,
        float rotation)
    {
        float h = drawHeight * scaleY;
        float w = h * (src.Width / src.Height);
        Vector2 screenPos = new(worldPos.X * scaleX, worldPos.Y * scaleY);

        Rectangle srcRect = new(src.X, src.Y, flipX ? -src.Width : src.Width, src.Height);
        Rectangle dstRect = new(screenPos.X, screenPos.Y, w, h);
        Vector2 origin = new(w * 0.5f, h);

        Raylib.DrawTexturePro(sheet, srcRect, dstRect, origin, rotation, Color.White);
    }

    private static void DrawBanner(int screenW, int screenH, string title, string subtitle)
    {
        int boxW = (int)(screenW * 0.78f);
        int boxH = (int)(screenH * 0.16f);
        int x = (screenW - boxW) / 2;
        int y = (screenH - boxH) / 2;

        Raylib.DrawRectangle(x, y, boxW, boxH, new Color(15, 15, 25, 225));
        Raylib.DrawRectangleLines(x, y, boxW, boxH, Color.Gold);

        Raylib.DrawText(title, x + 20, y + 20, 28, Color.Gold);
        Raylib.DrawText(subtitle, x + 20, y + 60, 18, Color.White);
    }
}