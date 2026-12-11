using Donkey_Kong.Core;
using Raylib_cs;

Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint);
Raylib.InitWindow(GameConfig.ScreenWidth, GameConfig.ScreenHeight, GameConfig.WindowTitle);
Raylib.SetExitKey(KeyboardKey.Null); // Handle ESC manually (pause/menu)
Raylib.SetTargetFPS(GameConfig.TargetFps);

using var game = new GameController();
game.Initialize();

while (!Raylib.WindowShouldClose() && !game.ShouldClose)
{
    float dt = Raylib.GetFrameTime();
    game.Update(dt);
    game.Draw();
}

Raylib.CloseWindow();