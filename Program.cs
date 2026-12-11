using Donkey_Kong.Core;
using Raylib_cs;

Raylib.InitWindow(GameConfig.ScreenWidth, GameConfig.ScreenHeight, GameConfig.WindowTitle);
Raylib.SetTargetFPS(GameConfig.TargetFps);

using var game = new GameController();
game.Initialize();

while (!Raylib.WindowShouldClose())
{
    float dt = Raylib.GetFrameTime();
    game.Update(dt);
    game.Draw();
}

Raylib.CloseWindow();