using System.Numerics;
using Donkey_Kong.Core;
using Donkey_Kong.Entities;
using Donkey_Kong.World;
using Raylib_cs;

namespace Donkey_Kong.Graphics;

public sealed class Renderer
{
    public static Rectangle[] LastSettingsRectsStatic { get; private set; } = Array.Empty<Rectangle>();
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
        bool debugOverlay,
        bool showFps,
        MenuManager menu,
        GameSettings settings,
        int settingsIndex,
        float stateTimer)
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(8, 8, 16, 255));

        int screenW = Raylib.GetScreenWidth();
        int screenH = Raylib.GetScreenHeight();
        float scaleX = (float)screenW / assets.Background.Width;
        float scaleY = (float)screenH / assets.Background.Height;

        // Background
        Rectangle bgSrc = new(0, 0, assets.Background.Width, assets.Background.Height);
        Rectangle bgDst = new(0, 0, screenW, screenH);
        Raylib.DrawTexturePro(assets.Background, bgSrc, bgDst, Vector2.Zero, 0f, Color.White);

        // Subtle vignette/overlay to make UI pop
        Raylib.DrawRectangleGradientV(0, 0, screenW, (int)(screenH * 0.22f), new Color(0, 0, 0, 120), new Color(0, 0, 0, 0));
        Raylib.DrawRectangleGradientV(0, (int)(screenH * 0.72f), screenW, (int)(screenH * 0.28f), new Color(0, 0, 0, 0), new Color(0, 0, 0, 140));

        DrawHudOverlay(screenW, screenH, score, highScore, lives, bonus);

        Rectangle? marioSprite = FindMarioSprite(sprites, player.IsClimbing);
        Rectangle? dkSprite = FindDonkeyKongSprite(sprites, dk.IsThrowing);
        Rectangle? paulineSprite = FindPaulineSprite(sprites);
        Rectangle? barrelSprite = FindBarrelSprite(sprites);

        // Pauline
        if (paulineSprite is Rectangle pRect)
        {
            DrawSprite(assets.SpriteSheet, pRect, level.PaulinePosition, player.Height * 1.15f, scaleX, scaleY, false, 0f);
        }

        // Donkey Kong
        if (dkSprite is Rectangle dRect)
        {
            DrawSprite(assets.SpriteSheet, dRect, dk.Position, dk.Height, scaleX, scaleY, false, 0f);
        }

        // Barili
        foreach (var barrel in barrels)
        {
            if (!barrel.IsActive)
                continue;

            Vector2 bPos = new(barrel.Position.X * scaleX, barrel.Position.Y * scaleY);
            float bSize = barrel.Radius * 2.2f * scaleY;

            if (barrelSprite is Rectangle bRect)
            {
                Rectangle dst = new(bPos.X, bPos.Y - bSize * 0.5f, bSize, bSize);
                Vector2 origin = new(bSize * 0.5f, bSize * 0.5f);
                Raylib.DrawTexturePro(assets.SpriteSheet, bRect, dst, origin, barrel.GetRotation(), Color.White);
            }
            else
            {
                Raylib.DrawCircleV(new Vector2(bPos.X, bPos.Y - bSize * 0.5f), bSize * 0.5f, Color.Orange);
            }
        }

        // Giocatore (Mario)
        Vector2 pPos = new(player.Position.X * scaleX, player.Position.Y * scaleY);
        float pDrawH = player.Height * scaleY;

        if (marioSprite is Rectangle mRect)
        {
            float aspect = mRect.Width / mRect.Height;
            float pDrawW = pDrawH * aspect;
            // Gli sprite del foglio (Mario) guardano verso sinistra di default.
            // Li ribaltiamo quando Mario va a destra.
            bool flipHorizontal = !player.IsClimbing && !player.FacingLeft;
            Rectangle srcFlipped = new(mRect.X, mRect.Y, flipHorizontal ? -mRect.Width : mRect.Width, mRect.Height);
            Rectangle dst = new(pPos.X, pPos.Y, pDrawW, pDrawH);
            Vector2 origin = new(pDrawW * 0.5f, pDrawH);
            Raylib.DrawTexturePro(assets.SpriteSheet, srcFlipped, dst, origin, 0f, Color.White);
        }
        else
        {
            float pDrawW = player.Width * scaleX;
            Raylib.DrawRectangle((int)(pPos.X - pDrawW * 0.5f), (int)(pPos.Y - pDrawH), (int)pDrawW, (int)pDrawH, Color.Red);
        }

        // Goal hint
        if (state is GameState.Playing or GameState.Paused or GameState.StageClear)
            DrawGoalHint(level, scaleX, scaleY, screenH, stateTimer);

        if (debugOverlay)
        {
            DrawDebug(level, scaleX, scaleY, screenW, screenH, sprites.Count);
        }

        // State overlays
        switch (state)
        {
            case GameState.MainMenu:
                DrawMainMenu(screenW, screenH, menu, stateTimer);
                break;
            case GameState.HowToPlay:
                DrawHowToPlay(screenW, screenH);
                break;
            case GameState.Settings:
                DrawSettings(screenW, screenH, settings, settingsIndex);
                break;
            case GameState.Paused:
                DrawPauseOverlay(screenW, screenH);
                break;
            case GameState.StageClear:
                DrawBanner(screenW, screenH, "LIVELLO COMPLETATO!", "Hai salvato il momento! Premi INVIO per continuare\nESC per tornare al menu", new Color(255, 215, 90, 255));
                break;
            case GameState.GameOver:
                DrawBanner(screenW, screenH, "GAME OVER", "Premi INVIO o R per riprovare\nM o ESC per tornare al menu", new Color(255, 90, 90, 255));
                break;
        }

        if (showFps)
        {
            Raylib.DrawFPS(screenW - 90, 10);
        }

        Raylib.EndDrawing();
    }

    private static void DrawGoalHint(LevelData level, float scaleX, float scaleY, int screenH, float t)
    {
        // small pulsing arrow above goal area
        float cx = (level.GoalBoundsMin.X + level.GoalBoundsMax.X) * 0.5f * scaleX;
        float cy = (level.GoalBoundsMin.Y * scaleY) - 18f + MathF.Sin(t * 4f) * 4f;
        Color c = new(255, 230, 120, 220);
        Raylib.DrawTriangle(new Vector2(cx, cy + 10), new Vector2(cx - 8, cy - 2), new Vector2(cx + 8, cy - 2), c);
        Raylib.DrawText("SALVA PAULINE!", (int)cx - 55, (int)cy - 22, Math.Max(10, screenH / 50), c);
    }

    private static void DrawDebug(LevelData level, float scaleX, float scaleY, int screenW, int screenH, int spriteCount)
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
            Color lc = ladder.CanBarrelsClimb ? Color.SkyBlue : new Color(120, 180, 255, 255);
            Raylib.DrawLineEx(
                new Vector2(ladder.X * scaleX, ladder.TopY * scaleY),
                new Vector2(ladder.X * scaleX, ladder.BottomY * scaleY),
                2f,
                lc
            );
        }

        Raylib.DrawText($"Sprites: {spriteCount} | F1 Debug | F3 FPS | R Reset | P Pausa", 10, screenH - 24, 16, Color.Yellow);
    }

    private static void DrawMainMenu(int screenW, int screenH, MenuManager menu, float t)
    {
        // Dim background for readability
        Raylib.DrawRectangle(0, 0, screenW, screenH, new Color(0, 0, 0, 90));

        int panelW = (int)(screenW * 0.62f);
        int panelH = (int)(screenH * 0.62f);
        int panelX = (screenW - panelW) / 2;
        int panelY = (int)(screenH * 0.20f);

        DrawPanel(panelX, panelY, panelW, panelH);

        // Title
        string title = "DONKEY KONG";
        int titleSize = Math.Max(36, screenW / 14);
        int titleW = Raylib.MeasureText(title, titleSize);
        int titleX = (screenW - titleW) / 2;
        int titleY = panelY + (int)(panelH * 0.10f);

        // Shadow
        Raylib.DrawText(title, titleX + 3, titleY + 3, titleSize, new Color(0, 0, 0, 180));
        Raylib.DrawText(title, titleX, titleY, titleSize, new Color(255, 70, 70, 255));

        string subtitle = "Raylib-cs Edition";
        int subSize = Math.Max(14, screenW / 42);
        int subW = Raylib.MeasureText(subtitle, subSize);
        Raylib.DrawText(subtitle, (screenW - subW) / 2, titleY + titleSize + 8, subSize, new Color(255, 220, 120, 255));

        // Menu items
        int itemStartY = titleY + titleSize + (int)(panelH * 0.18f);
        int itemGap = Math.Max(34, panelH / 8);
        Rectangle[] itemRects = new Rectangle[menu.Items.Count];
        for (int i = 0; i < menu.Items.Count; i++)
        {
            bool selected = i == menu.SelectedIndex;
            string label = menu.Items[i];
            int fontSize = Math.Max(20, screenW / 30);
            int textW = Raylib.MeasureText(label, fontSize);
            int x = (screenW - textW) / 2;
            int y = itemStartY + i * itemGap;
            int padX = 40;
            int padY = 10;
            itemRects[i] = new Rectangle(x - padX, y - padY, textW + padX * 2, fontSize + padY * 2);

            if (selected)
            {
                float pulse = 0.6f + 0.4f * (0.5f + 0.5f * MathF.Sin(t * 5f));
                Color selColor = new Color((byte)255, (byte)215, (byte)90, (byte)(255 * pulse));
                Raylib.DrawRectangleRounded(itemRects[i], 0.35f, 8, new Color(120, 40, 40, 210));
                Raylib.DrawRectangleRoundedLinesEx(itemRects[i], 0.35f, 8, 2f, selColor);
                Raylib.DrawText(">", x - 50, y, fontSize, selColor);
                Raylib.DrawText("<", x + textW + 28, y, fontSize, selColor);
                Raylib.DrawText(label, x, y, fontSize, Color.White);
            }
            else
            {
                Raylib.DrawRectangleRounded(itemRects[i], 0.35f, 8, new Color(40, 40, 55, 120));
                Raylib.DrawRectangleRoundedLinesEx(itemRects[i], 0.35f, 8, 1f, new Color(120, 120, 140, 120));
                Raylib.DrawText(label, x, y, fontSize, new Color(210, 210, 210, 255));
            }
        }
        menu.SetItemRects(itemRects);

        string hint = "Usa ↑/↓ o W/S per scegliere • INVIO o CLICK per confermare";
        int hintSize = Math.Max(12, screenW / 58);
        int hintW = Raylib.MeasureText(hint, hintSize);
        Raylib.DrawText(hint, (screenW - hintW) / 2, panelY + panelH - hintSize - 18, hintSize, new Color(200, 200, 200, 220));

        // Footer credit
        string footer = "F3 FPS  •  F1 Debug";
        int footerSize = Math.Max(10, screenW / 70);
        Raylib.DrawText(footer, 12, screenH - footerSize - 10, footerSize, new Color(180, 180, 180, 180));
    }

    private static void DrawHowToPlay(int screenW, int screenH)
    {
        Raylib.DrawRectangle(0, 0, screenW, screenH, new Color(0, 0, 0, 140));
        int panelW = (int)(screenW * 0.72f);
        int panelH = (int)(screenH * 0.72f);
        int panelX = (screenW - panelW) / 2;
        int panelY = (screenH - panelH) / 2;
        DrawPanel(panelX, panelY, panelW, panelH);

        string title = "COME GIOCARE";
        int titleSize = Math.Max(28, screenW / 22);
        int titleW = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (screenW - titleW) / 2, panelY + 28, titleSize, new Color(255, 215, 90, 255));

        int fontSize = Math.Max(16, screenW / 48);
        int lineH = fontSize + 10;
        int x = panelX + 50;
        int y = panelY + 90;

        string[] lines =
        {
            "Obiettivo:",
            "  Scala le piattaforme e raggiungi Pauline in cima per completare il livello.",
            "",
            "Comandi:",
            "  ← / →  oppure  A / D  : Muovi Mario",
            "  ↑ / ↓  oppure  W / S  : Sali / Scendi dalle scale",
            "  SPAZIO                : Salta",
            "  P o ESC               : Pausa",
            "  R                     : Ricomincia il round",
            "",
            "Suggerimenti:",
            "  • Salta sopra i barili per guadagnare punti bonus.",
            "  • Il bonus tempo scende col passare dei secondi: sii veloce!",
            "  • Alcune scale non possono essere usate dai barili... sfruttale.",
        };

        foreach (string line in lines)
        {
            Color color = line.StartsWith("Obiettivo") || line.StartsWith("Comandi") || line.StartsWith("Suggerimenti")
                ? new Color(255, 140, 140, 255)
                : new Color(235, 235, 235, 255);
            Raylib.DrawText(line, x, y, fontSize, color);
            y += lineH;
        }

        string back = "Premi INVIO o ESC per tornare al menu";
        int backSize = Math.Max(14, screenW / 52);
        int backW = Raylib.MeasureText(back, backSize);
        Raylib.DrawText(back, (screenW - backW) / 2, panelY + panelH - 36, backSize, new Color(255, 220, 120, 255));
    }

    private static void DrawSettings(int screenW, int screenH, GameSettings settings, int selectedIndex)
    {
        Raylib.DrawRectangle(0, 0, screenW, screenH, new Color(0, 0, 0, 140));
        int panelW = (int)(screenW * 0.60f);
        int panelH = (int)(screenH * 0.52f);
        int panelX = (screenW - panelW) / 2;
        int panelY = (screenH - panelH) / 2;
        DrawPanel(panelX, panelY, panelW, panelH);

        string title = "IMPOSTAZIONI";
        int titleSize = Math.Max(28, screenW / 22);
        int titleW = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (screenW - titleW) / 2, panelY + 28, titleSize, new Color(255, 215, 90, 255));

        (string label, string value, bool isAction)[] options =
        {
            ("Difficoltà", settings.HardMode ? "DIFFICILE" : "NORMALE", false),
            ("Mostra FPS", settings.ShowFps ? "ON" : "OFF", false),
            ("Modalità Debug", settings.ShowDebug ? "ON" : "OFF", false),
            ("Torna al menu", "", true),
        };

        int fontSize = Math.Max(18, screenW / 40);
        int startY = panelY + 110;
        int gap = Math.Max(44, panelH / 7);

        Rectangle[] rects = new Rectangle[options.Length];
        for (int i = 0; i < options.Length; i++)
        {
            bool selected = i == selectedIndex;
            string line = options[i].isAction ? options[i].label : $"{options[i].label}:  {options[i].value}";
            int w = Raylib.MeasureText(line, fontSize);
            int x = (screenW - w) / 2;
            int y = startY + i * gap;
            rects[i] = new Rectangle(x - 30, y - 10, w + 60, fontSize + 20);

            if (selected)
            {
                Raylib.DrawRectangleRounded(rects[i], 0.3f, 8, new Color(80, 30, 30, 200));
                Raylib.DrawRectangleRoundedLinesEx(rects[i], 0.3f, 8, 2f, new Color(255, 215, 90, 255));
                Raylib.DrawText(">", x - 50, y, fontSize, new Color(255, 215, 90, 255));
            }
            else
            {
                Raylib.DrawRectangleRounded(rects[i], 0.3f, 8, new Color(40, 40, 55, 90));
            }

            if (options[i].isAction)
            {
                Raylib.DrawText(options[i].label, x, y, fontSize, selected ? Color.White : new Color(220, 220, 220, 255));
            }
            else
            {
                Color valueColor = options[i].value is "ON" or "DIFFICILE" ? new Color(255, 140, 140, 255) : new Color(120, 230, 160, 255);
                Raylib.DrawText(options[i].label + ":  ", x, y, fontSize, Color.White);
                int labelW = Raylib.MeasureText(options[i].label + ":  ", fontSize);
                Raylib.DrawText(options[i].value, x + labelW, y, fontSize, valueColor);
            }
        }
        // expose rects via a static-ish hack? no - better store in menu/settings. We'll pass through GameController by making Renderer return them.
        // Instead, we store on a shared object: use menu not available here. Simpler: set via settings? no.
        LastSettingsRectsStatic = rects;

        string hint = "↑/↓ per selezionare • INVIO per cambiare • ESC per tornare";
        int hintSize = Math.Max(12, screenW / 58);
        int hintW = Raylib.MeasureText(hint, hintSize);
        Raylib.DrawText(hint, (screenW - hintW) / 2, panelY + panelH - 36, hintSize, new Color(220, 220, 220, 220));
    }

    private static void DrawPauseOverlay(int screenW, int screenH)
    {
        Raylib.DrawRectangle(0, 0, screenW, screenH, new Color(0, 0, 0, 150));
        string title = "PAUSA";
        int titleSize = Math.Max(40, screenW / 14);
        int w = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (screenW - w) / 2, screenH / 2 - 60, titleSize, new Color(255, 215, 90, 255));

        string hint = "INVIO / P / ESC per riprendere  •  M per il menu";
        int hintSize = Math.Max(14, screenW / 52);
        int hw = Raylib.MeasureText(hint, hintSize);
        Raylib.DrawText(hint, (screenW - hw) / 2, screenH / 2 + 10, hintSize, Color.White);
    }

    private static void DrawPanel(int x, int y, int w, int h)
    {
        Raylib.DrawRectangleRounded(new Rectangle(x, y, w, h), 0.03f, 10, new Color(18, 18, 30, 235));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x, y, w, h), 0.03f, 10, 3f, new Color(200, 60, 60, 255));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x + 6, y + 6, w - 12, h - 12), 0.03f, 10, 1.5f, new Color(255, 215, 90, 180));
    }

    private static Rectangle? FindMarioSprite(IReadOnlyList<Rectangle> sprites, bool climbing)
    {
        var candidates = sprites
            .Where(r => r.Width is >= 8 and <= 24 && r.Height is >= 10 and <= 24)
            .OrderBy(r => r.Y)
            .ThenBy(r => r.X)
            .ToList();

        if (candidates.Count == 0)
            return null;

        // walking/standing = first in top row, climbing = another small sprite a bit later
        return climbing && candidates.Count > 6 ? candidates[6] : candidates[0];
    }

    private static Rectangle? FindPaulineSprite(IReadOnlyList<Rectangle> sprites)
    {
        var candidates = sprites
            .Where(r => r.Width is >= 8 and <= 22 && r.Height is >= 14 and <= 26)
            .OrderBy(r => r.Y)
            .ThenBy(r => r.X)
            .ToList();

        if (candidates.Count == 0)
            return null;

        // Pauline is among small human sprites near the top; pick one in the middle of the small group
        int idx = Math.Min(candidates.Count - 1, candidates.Count / 2);
        return candidates[idx];
    }

    private static Rectangle? FindDonkeyKongSprite(IReadOnlyList<Rectangle> sprites, bool throwing)
    {
        var candidates = sprites
            .Where(r => r.Width >= 24 && r.Height >= 20)
            .OrderBy(r => r.Y)
            .ThenBy(r => r.X)
            .ToList();

        if (candidates.Count == 0)
            return null;

        return throwing && candidates.Count > 1 ? candidates[1] : candidates[0];
    }

    private static Rectangle? FindBarrelSprite(IReadOnlyList<Rectangle> sprites)
    {
        var candidates = sprites
            .Where(r => r.Width is >= 8 and <= 18 && r.Height is >= 8 and <= 18)
            .OrderByDescending(r => r.Y)
            .ThenBy(r => r.X)
            .ToList();

        return candidates.Count > 0 ? candidates[0] : null;
    }

    private static void DrawHudOverlay(int screenW, int screenH, int score, int highScore, int lives, int bonus)
    {
        int fontSize = Math.Max(14, (int)(12f * (screenH / 256f)));

        // Semi-transparent panels behind original HUD areas
        DrawHudPanel((int)(screenW * 0.03f), (int)(screenH * 0.028f), (int)(screenW * 0.22f), (int)(screenH * 0.048f));
        DrawHudPanel((int)(screenW * 0.39f), (int)(screenH * 0.028f), (int)(screenW * 0.22f), (int)(screenH * 0.048f));
        DrawHudPanel((int)(screenW * 0.75f), (int)(screenH * 0.188f), (int)(screenW * 0.18f), (int)(screenH * 0.045f));
        DrawHudPanel((int)(screenW * 0.82f), (int)(screenH * 0.088f), (int)(screenW * 0.12f), (int)(screenH * 0.045f));

        Raylib.DrawText("SCORE", (int)(screenW * 0.04f), (int)(screenH * 0.012f), Math.Max(10, fontSize - 2), new Color(255, 100, 100, 255));
        Raylib.DrawText("HIGH SCORE", (int)(screenW * 0.40f), (int)(screenH * 0.012f), Math.Max(10, fontSize - 2), new Color(255, 100, 100, 255));

        Raylib.DrawText($"{score:D6}", (int)(screenW * 0.04f), (int)(screenH * 0.036f), fontSize, Color.White);
        Raylib.DrawText($"{highScore:D6}", (int)(screenW * 0.40f), (int)(screenH * 0.036f), fontSize, Color.White);
        Raylib.DrawText($"{bonus:D4}", (int)(screenW * 0.77f), (int)(screenH * 0.196f), fontSize, new Color(255, 225, 90, 255));

        // Lives as hearts/icons text
        string livesText = lives.ToString();
        Raylib.DrawText("♥", (int)(screenW * 0.835f), (int)(screenH * 0.094f), fontSize, new Color(255, 80, 80, 255));
        Raylib.DrawText(livesText, (int)(screenW * 0.87f), (int)(screenH * 0.096f), fontSize, Color.White);
    }

    private static void DrawHudPanel(int x, int y, int w, int h)
    {
        Raylib.DrawRectangleRounded(new Rectangle(x, y, w, h), 0.25f, 6, new Color(0, 0, 0, 160));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x, y, w, h), 0.25f, 6, 1f, new Color(120, 120, 160, 160));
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

    private static void DrawBanner(int screenW, int screenH, string title, string subtitle, Color accent)
    {
        int boxW = (int)(screenW * 0.78f);
        int boxH = (int)(screenH * 0.22f);
        int x = (screenW - boxW) / 2;
        int y = (screenH - boxH) / 2;

        Raylib.DrawRectangle(0, 0, screenW, screenH, new Color(0, 0, 0, 120));
        Raylib.DrawRectangleRounded(new Rectangle(x, y, boxW, boxH), 0.05f, 10, new Color(18, 18, 30, 240));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x, y, boxW, boxH), 0.05f, 10, 3f, accent);
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x + 6, y + 6, boxW - 12, boxH - 12), 0.05f, 10, 1.5f, new Color(255, 215, 90, 160));

        int titleSize = Math.Max(28, screenW / 20);
        int titleW = Raylib.MeasureText(title, titleSize);
        Raylib.DrawText(title, (screenW - titleW) / 2, y + 26, titleSize, accent);

        // subtitle can be multiline
        int subSize = Math.Max(14, screenW / 52);
        string[] lines = subtitle.Split('\n');
        int lineY = y + 26 + titleSize + 16;
        foreach (var line in lines)
        {
            int lw = Raylib.MeasureText(line, subSize);
            Raylib.DrawText(line, (screenW - lw) / 2, lineY, subSize, Color.White);
            lineY += subSize + 8;
        }
    }
}
