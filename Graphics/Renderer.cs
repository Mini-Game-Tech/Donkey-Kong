using System.Numerics;
using Donkey_Kong.Core;
using Donkey_Kong.Entities;
using Donkey_Kong.World;
using Raylib_cs;

namespace Donkey_Kong.Graphics;

public sealed class Renderer
{
    public static Rectangle[] LastSettingsRects { get; private set; } = Array.Empty<Rectangle>();

    public void Draw(
        GameState state,
        AssetManager assets,
        LevelData level,
        Player player,
        DonkeyKong dk,
        IReadOnlyList<Barrel> barrels,
        int score,
        int highScore,
        int lives,
        int bonus,
        MenuManager menu,
        GameSettings settings,
        int settingsIndex,
        float stateTimer)
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(10, 10, 18, 255));

        int sw = Raylib.GetScreenWidth();
        int sh = Raylib.GetScreenHeight();
        float sx = (float)sw / GameConfig.BaseWidth;
        float sy = (float)sh / GameConfig.BaseHeight;

        DrawWorld(assets, level, player, dk, barrels, sx, sy, sw, sh, stateTimer);
        DrawHud(assets, sw, sh, score, highScore, lives, bonus);

        switch (state)
        {
            case GameState.MainMenu:
                DrawMainMenu(sw, sh, menu, stateTimer);
                break;
            case GameState.HowToPlay:
                DrawHowToPlay(sw, sh);
                break;
            case GameState.Settings:
                DrawSettings(sw, sh, settings, settingsIndex);
                break;
            case GameState.Playing:
                DrawPlayingHint(sw, sh);
                break;
            case GameState.Paused:
                DrawPause(sw, sh);
                break;
            case GameState.StageClear:
                DrawBanner(sw, sh, "LIVELLO COMPLETATO!", "Hai salvato Pauline!\nINVIO/SPACE: prossimo round   ESC: menu", new Color(255, 215, 90, 255));
                break;
            case GameState.GameOver:
                DrawBanner(sw, sh, "GAME OVER", "Donkey Kong ha vinto...\nINVIO/R: riprova   M/ESC: menu", new Color(255, 90, 90, 255));
                break;
        }

        if (settings.ShowFps)
            Raylib.DrawFPS(sw - 90, 8);

        Raylib.EndDrawing();
    }

    private static void DrawWorld(AssetManager assets, LevelData level, Player player, DonkeyKong dk, IReadOnlyList<Barrel> barrels, float sx, float sy, int sw, int sh, float t)
    {
        // Background frame
        DrawRect(0, 0, sw, sh, new Color(8, 8, 18, 255));
        // Subtle stars
        DrawStars(sw, sh);

        // Girders
        foreach (var g in level.Girders)
        {
            Vector2 a = new(g.StartX * sx, g.StartY * sy);
            Vector2 b = new(g.EndX * sx, g.EndY * sy);
            Raylib.DrawLineEx(a, b, Math.Max(3f, 3f * sy / 3f), new Color(200, 60, 60, 255));
            // little girder ticks
            DrawGirderTicks(a, b, sx, sy);
        }

        // Ladders
        foreach (var l in level.Ladders)
        {
            DrawLadder(l, sx, sy);
        }

        // Goal area marker (platform where Pauline stands)
        DrawGoal(level, sx, sy, t);

        // Pauline
        DrawTex(assets.PaulineTex, level.PaulinePosition, 18f, sx, sy, false, 0f, Color.White);

        // DK
        float dkBob = dk.IsThrowing ? -2f : 0f;
        DrawTex(assets.DonkeyKongTex, new Vector2(dk.Position.X, dk.Position.Y + dkBob), dk.Height, sx, sy, false, 0f, Color.White);

        // Barrels
        foreach (var barrel in barrels)
        {
            if (!barrel.IsActive) continue;
            DrawTex(assets.BarrelTex, barrel.Position, barrel.Radius * 2.2f, sx, sy, false, barrel.GetRotation(), Color.White);
        }

        // Player
        Texture2D mario = player.IsClimbing ? assets.MarioClimb : assets.MarioSmall;
        DrawTex(mario, player.Position, player.Height, sx, sy, player.FacingLeft, 0f, Color.White);
    }

    private static void DrawStars(int sw, int sh)
    {
        // deterministic "stars"
        int[] xs = { 30, 90, 160, 240, 320, 420, 520, 610, 700, 120, 500, 660 };
        int[] ys = { 40, 70, 30, 90, 55, 35, 80, 45, 70, 110, 120, 100 };
        for (int i = 0; i < xs.Length; i++)
        {
            int x = xs[i] % Math.Max(1, sw);
            int y = ys[i] % Math.Max(1, sh / 2);
            Raylib.DrawPixel(x, y, new Color(255, 255, 255, 120));
        }
    }

    private static void DrawGirderTicks(Vector2 a, Vector2 b, float sx, float sy)
    {
        float len = Vector2.Distance(a, b);
        if (len < 1f) return;
        int steps = Math.Max(1, (int)(len / (8f * sx / 3f)));
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            Vector2 p = a + (b - a) * t;
            Raylib.DrawLineV(new Vector2(p.X, p.Y - 2f), new Vector2(p.X, p.Y + 2f), new Color(255, 120, 120, 180));
        }
    }

    private static void DrawLadder(Ladder l, float sx, float sy)
    {
        float x = l.X * sx;
        float top = l.TopY * sy;
        float bot = l.BottomY * sy;
        float half = l.HalfWidth * sx;
        Color c = l.IsBroken ? new Color(120, 170, 255, 120) : new Color(120, 210, 255, 255);

        Raylib.DrawLineEx(new Vector2(x - half, top), new Vector2(x - half, bot), 2f, c);
        Raylib.DrawLineEx(new Vector2(x + half, top), new Vector2(x + half, bot), 2f, c);
        int rungs = Math.Max(2, (int)((bot - top) / (8f * sy / 3f)));
        for (int i = 0; i <= rungs; i++)
        {
            float t = (float)i / rungs;
            float y = top + (bot - top) * t;
            // broken ladders miss middle rungs
            if (l.IsBroken && t > 0.3f && t < 0.7f) continue;
            Raylib.DrawLineEx(new Vector2(x - half, y), new Vector2(x + half, y), 2f, c);
        }
    }

    private static void DrawGoal(LevelData level, float sx, float sy, float t)
    {
        float cx = (level.GoalMin.X + level.GoalMax.X) * 0.5f * sx;
        float cy = level.GoalMin.Y * sy - 18f + MathF.Sin(t * 4f) * 3f;
        Color c = new(255, 230, 120, 230);
        Raylib.DrawTriangle(new Vector2(cx, cy + 10), new Vector2(cx - 7, cy - 2), new Vector2(cx + 7, cy - 2), c);
        string msg = "SALVA PAULINE!";
        int fs = Math.Max(10, (int)(10 * sy / 3f));
        int w = Raylib.MeasureText(msg, fs);
        Raylib.DrawText(msg, (int)cx - w / 2, (int)cy - 18, fs, c);
    }

    private static void DrawHud(AssetManager assets, int sw, int sh, int score, int highScore, int lives, int bonus)
    {
        int font = Math.Max(14, sh / 38);
        int small = Math.Max(10, font - 3);

        DrawPanel(10, 8, (int)(sw * 0.28f), font + 28, 0.2f);
        DrawPanel((int)(sw * 0.36f), 8, (int)(sw * 0.28f), font + 28, 0.2f);
        DrawPanel((int)(sw * 0.74f), 8, (int)(sw * 0.22f), font + 28, 0.2f);

        Raylib.DrawText("SCORE", 18, 12, small, new Color(255, 100, 100, 255));
        Raylib.DrawText($"{score:D6}", 18, 12 + small + 2, font, Color.White);

        int hsLabelW = Raylib.MeasureText("HIGH SCORE", small);
        Raylib.DrawText("HIGH SCORE", (int)(sw * 0.36f) + ((int)(sw * 0.28f) - hsLabelW) / 2, 12, small, new Color(255, 100, 100, 255));
        string hs = $"{highScore:D6}";
        int hsW = Raylib.MeasureText(hs, font);
        Raylib.DrawText(hs, (int)(sw * 0.36f) + ((int)(sw * 0.28f) - hsW) / 2, 12 + small + 2, font, Color.White);

        Raylib.DrawText("BONUS", (int)(sw * 0.75f), 12, small, new Color(255, 200, 80, 255));
        Raylib.DrawText($"{bonus:D4}", (int)(sw * 0.75f), 12 + small + 2, font, new Color(255, 225, 120, 255));

        // Lives (hearts)
        int lx = (int)(sw * 0.75f);
        int ly = 58;
        int heartSize = Math.Max(14, sh / 45);
        for (int i = 0; i < Math.Max(0, lives) && i < 5; i++)
        {
            int hx = lx + i * (heartSize + 6);
            Rectangle src = new(0, 0, assets.HeartTex.Width, assets.HeartTex.Height);
            Rectangle dst = new(hx, ly, heartSize, heartSize);
            Raylib.DrawTexturePro(assets.HeartTex, src, dst, Vector2.Zero, 0f, Color.White);
        }
    }

    private static void DrawMainMenu(int sw, int sh, MenuManager menu, float t)
    {
        Dim(sw, sh, 120);
        int panelW = (int)(sw * 0.62f);
        int panelH = (int)(sh * 0.62f);
        int px = (sw - panelW) / 2;
        int py = (int)(sh * 0.20f);
        DrawFrame(px, py, panelW, panelH);

        string title = "DONKEY KONG";
        int titleSize = Math.Max(36, sw / 14);
        int tw = Raylib.MeasureText(title, titleSize);
        int tx = (sw - tw) / 2;
        int ty = py + (int)(panelH * 0.10f);
        Raylib.DrawText(title, tx + 3, ty + 3, titleSize, new Color(0, 0, 0, 180));
        Raylib.DrawText(title, tx, ty, titleSize, new Color(255, 70, 70, 255));

        string sub = "Remake in Raylib-cs";
        int subSize = Math.Max(14, sw / 44);
        int subW = Raylib.MeasureText(sub, subSize);
        Raylib.DrawText(sub, (sw - subW) / 2, ty + titleSize + 8, subSize, new Color(255, 220, 120, 255));

        int itemStartY = ty + titleSize + (int)(panelH * 0.20f);
        int gap = Math.Max(36, panelH / 8);
        Rectangle[] rects = new Rectangle[menu.Items.Count];
        for (int i = 0; i < menu.Items.Count; i++)
        {
            bool selected = i == menu.SelectedIndex;
            string label = menu.Items[i];
            int fs = Math.Max(20, sw / 30);
            int w = Raylib.MeasureText(label, fs);
            int x = (sw - w) / 2;
            int y = itemStartY + i * gap;
            rects[i] = new Rectangle(x - 40, y - 10, w + 80, fs + 20);

            if (selected)
            {
                float pulse = 0.6f + 0.4f * (0.5f + 0.5f * MathF.Sin(t * 5f));
                Color sel = new Color((byte)255, (byte)215, (byte)90, (byte)(255 * pulse));
                Raylib.DrawRectangleRounded(rects[i], 0.35f, 8, new Color(120, 40, 40, 210));
                Raylib.DrawRectangleRoundedLinesEx(rects[i], 0.35f, 8, 2f, sel);
                Raylib.DrawText(">", x - 34, y, fs, sel);
                Raylib.DrawText("<", x + w + 16, y, fs, sel);
                Raylib.DrawText(label, x, y, fs, Color.White);
            }
            else
            {
                Raylib.DrawRectangleRounded(rects[i], 0.35f, 8, new Color(40, 40, 55, 120));
                Raylib.DrawRectangleRoundedLinesEx(rects[i], 0.35f, 8, 1f, new Color(120, 120, 140, 120));
                Raylib.DrawText(label, x, y, fs, new Color(210, 210, 210, 255));
            }
        }
        menu.SetItemRects(rects);

        string hint = "Usa ↑/↓ o W/S + INVIO  •  oppure il mouse";
        int hs = Math.Max(12, sw / 60);
        int hw = Raylib.MeasureText(hint, hs);
        Raylib.DrawText(hint, (sw - hw) / 2, py + panelH - hs - 18, hs, new Color(200, 200, 200, 220));
    }

    private static void DrawHowToPlay(int sw, int sh)
    {
        Dim(sw, sh, 150);
        int pw = (int)(sw * 0.74f);
        int ph = (int)(sh * 0.74f);
        int px = (sw - pw) / 2;
        int py = (sh - ph) / 2;
        DrawFrame(px, py, pw, ph);

        string title = "COME GIOCARE";
        int ts = Math.Max(28, sw / 22);
        int tw = Raylib.MeasureText(title, ts);
        Raylib.DrawText(title, (sw - tw) / 2, py + 28, ts, new Color(255, 215, 90, 255));

        int fs = Math.Max(16, sw / 50);
        int lh = fs + 10;
        int x = px + 50;
        int y = py + 90;
        string[] lines = {
            "Obiettivo:",
            "  Scala le piattaforme e raggiungi Pauline in cima per vincere il livello.",
            "",
            "Comandi:",
            "  Frecce / A-D    : Muovi Mario a sinistra e a destra",
            "  Frecce / W-S    : Sali / scendi dalle scale",
            "  SPAZIO          : Salta",
            "  P o ESC         : Pausa",
            "  R               : Ricomincia il round",
            "",
            "Suggerimenti:",
            "  - Salta sopra i barili per guadagnare punti.",
            "  - Il bonus scende col tempo: sii veloce!",
            "  - Le scale rotte non si possono usare.",
        };
        foreach (var line in lines)
        {
            bool header = line.StartsWith("Obiettivo") || line.StartsWith("Comandi") || line.StartsWith("Suggerimenti");
            Color c = header ? new Color(255, 140, 140, 255) : new Color(235, 235, 235, 255);
            Raylib.DrawText(line, x, y, fs, c);
            y += lh;
        }

        string back = "Premi INVIO / ESC / CLICK per tornare al menu";
        int bs = Math.Max(14, sw / 56);
        int bw = Raylib.MeasureText(back, bs);
        Raylib.DrawText(back, (sw - bw) / 2, py + ph - 36, bs, new Color(255, 220, 120, 255));
    }

    private static void DrawSettings(int sw, int sh, GameSettings settings, int selectedIndex)
    {
        Dim(sw, sh, 150);
        int pw = (int)(sw * 0.62f);
        int ph = (int)(sh * 0.56f);
        int px = (sw - pw) / 2;
        int py = (sh - ph) / 2;
        DrawFrame(px, py, pw, ph);

        string title = "IMPOSTAZIONI";
        int ts = Math.Max(28, sw / 22);
        int tw = Raylib.MeasureText(title, ts);
        Raylib.DrawText(title, (sw - tw) / 2, py + 28, ts, new Color(255, 215, 90, 255));

        (string label, string value, bool isAction)[] options = {
            ("Audio", settings.SoundEnabled ? "ON" : "OFF", false),
            ("Difficolta", settings.HardMode ? "DIFFICILE" : "NORMALE", false),
            ("Mostra FPS", settings.ShowFps ? "ON" : "OFF", false),
            ("Torna al menu", "", true),
        };

        int fs = Math.Max(18, sw / 40);
        int startY = py + 110;
        int gap = Math.Max(44, ph / 7);
        var rects = new Rectangle[options.Length];

        for (int i = 0; i < options.Length; i++)
        {
            bool selected = i == selectedIndex;
            string line = options[i].isAction ? options[i].label : $"{options[i].label}:  {options[i].value}";
            int w = Raylib.MeasureText(line, fs);
            int x = (sw - w) / 2;
            int y = startY + i * gap;
            rects[i] = new Rectangle(x - 30, y - 10, w + 60, fs + 20);

            if (selected)
            {
                Raylib.DrawRectangleRounded(rects[i], 0.3f, 8, new Color(80, 30, 30, 200));
                Raylib.DrawRectangleRoundedLinesEx(rects[i], 0.3f, 8, 2f, new Color(255, 215, 90, 255));
                Raylib.DrawText(">", x - 50, y, fs, new Color(255, 215, 90, 255));
            }
            else
            {
                Raylib.DrawRectangleRounded(rects[i], 0.3f, 8, new Color(40, 40, 55, 90));
            }

            if (options[i].isAction)
            {
                Raylib.DrawText(options[i].label, x, y, fs, selected ? Color.White : new Color(220, 220, 220, 255));
            }
            else
            {
                Color valueColor = options[i].value is "ON" or "DIFFICILE" ? new Color(255, 140, 140, 255) : new Color(120, 230, 160, 255);
                Raylib.DrawText(options[i].label + ":  ", x, y, fs, Color.White);
                int lw = Raylib.MeasureText(options[i].label + ":  ", fs);
                Raylib.DrawText(options[i].value, x + lw, y, fs, valueColor);
            }
        }
        LastSettingsRects = rects;

        string hint = "↑/↓ seleziona  •  INVIO cambia  •  ESC indietro";
        int hs = Math.Max(12, sw / 60);
        int hw = Raylib.MeasureText(hint, hs);
        Raylib.DrawText(hint, (sw - hw) / 2, py + ph - 36, hs, new Color(220, 220, 220, 220));
    }

    private static void DrawPlayingHint(int sw, int sh)
    {
        string hint = "P/ESC: pausa  •  R: ricomincia";
        int fs = Math.Max(10, sw / 78);
        int w = Raylib.MeasureText(hint, fs);
        Raylib.DrawText(hint, (sw - w) / 2, sh - fs - 8, fs, new Color(180, 180, 180, 160));
    }

    private static void DrawPause(int sw, int sh)
    {
        Dim(sw, sh, 150);
        string title = "PAUSA";
        int ts = Math.Max(40, sw / 14);
        int tw = Raylib.MeasureText(title, ts);
        Raylib.DrawText(title, (sw - tw) / 2, sh / 2 - 60, ts, new Color(255, 215, 90, 255));
        string hint = "INVIO / P / ESC: riprendi    M: menu";
        int hs = Math.Max(14, sw / 52);
        int hw = Raylib.MeasureText(hint, hs);
        Raylib.DrawText(hint, (sw - hw) / 2, sh / 2 + 10, hs, Color.White);
    }

    private static void DrawBanner(int sw, int sh, string title, string subtitle, Color accent)
    {
        Dim(sw, sh, 120);
        int bw = (int)(sw * 0.74f);
        int bh = (int)(sh * 0.24f);
        int bx = (sw - bw) / 2;
        int by = (sh - bh) / 2;
        DrawFrame(bx, by, bw, bh);

        int ts = Math.Max(28, sw / 20);
        int tw = Raylib.MeasureText(title, ts);
        Raylib.DrawText(title, (sw - tw) / 2, by + 24, ts, accent);

        int ss = Math.Max(14, sw / 52);
        int y = by + 24 + ts + 16;
        foreach (var line in subtitle.Split('\n'))
        {
            int lw = Raylib.MeasureText(line, ss);
            Raylib.DrawText(line, (sw - lw) / 2, y, ss, Color.White);
            y += ss + 8;
        }
    }

    // ---------------------- primitives ----------------------
    private static void Dim(int sw, int sh, byte alpha)
    {
        Raylib.DrawRectangle(0, 0, sw, sh, new Color((byte)0, (byte)0, (byte)0, alpha));
    }

    private static void DrawFrame(int x, int y, int w, int h)
    {
        Raylib.DrawRectangleRounded(new Rectangle(x, y, w, h), 0.03f, 10, new Color(18, 18, 30, 235));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x, y, w, h), 0.03f, 10, 3f, new Color(200, 60, 60, 255));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x + 6, y + 6, w - 12, h - 12), 0.03f, 10, 1.5f, new Color(255, 215, 90, 180));
    }

    private static void DrawPanel(int x, int y, int w, int h, float round)
    {
        Raylib.DrawRectangleRounded(new Rectangle(x, y, w, h), round, 6, new Color(0, 0, 0, 150));
        Raylib.DrawRectangleRoundedLinesEx(new Rectangle(x, y, w, h), round, 6, 1f, new Color(120, 120, 160, 160));
    }

    private static void DrawRect(int x, int y, int w, int h, Color c) => Raylib.DrawRectangle(x, y, w, h, c);

    private static void DrawTex(Texture2D tex, Vector2 worldPos, float drawHeight, float sx, float sy, bool flipX, float rotationDeg, Color tint)
    {
        if (tex.Id == 0) return;
        float h = drawHeight * sy;
        float aspect = (float)tex.Width / Math.Max(1, tex.Height);
        float w = h * aspect;
        Vector2 screenPos = new(worldPos.X * sx, worldPos.Y * sy);
        Rectangle src = new(0, 0, flipX ? -tex.Width : tex.Width, tex.Height);
        Rectangle dst = new(screenPos.X, screenPos.Y, w, h);
        Vector2 origin = new(w * 0.5f, h); // bottom-center anchor
        Raylib.DrawTexturePro(tex, src, dst, origin, rotationDeg, tint);
    }
}
