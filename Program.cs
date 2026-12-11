using Donkey_Kong.Core;
using Raylib_cs;

Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint);
Raylib.InitWindow(GameConfig.ScreenWidth, GameConfig.ScreenHeight, GameConfig.WindowTitle);
Raylib.SetExitKey(KeyboardKey.Null); // Handle ESC manually (pause/menu)
Raylib.SetTargetFPS(GameConfig.TargetFps);

bool smokeTest = args.Contains("--smoke-test") || Environment.GetEnvironmentVariable("DK_SMOKE_TEST") == "1";

using var game = new GameController();
game.Initialize();

int frames = 0;
while (!Raylib.WindowShouldClose() && !game.ShouldClose)
{
    float dt = Raylib.GetFrameTime();
    game.Update(dt);
    game.Draw();

    if (smokeTest)
    {
        frames++;
        // Run a few frames through different states for a quick smoke test.
        if (frames == 5) game.Smoke_Trigger(GameState.HowToPlay);
        if (frames == 10) game.Smoke_Trigger(GameState.Settings);
        if (frames == 15) game.Smoke_Trigger(GameState.MainMenu);
        if (frames == 20) game.Smoke_Trigger(GameState.Playing);
        if (frames == 90) game.Smoke_Trigger(GameState.StageClear);
        if (frames == 110) game.Smoke_Trigger(GameState.GameOver);
        if (frames > 130) break;
    }
}

Raylib.CloseWindow();
