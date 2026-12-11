namespace Donkey_Kong.Core;

public static class GameConfig
{
    public const int BaseWidth = 256;
    public const int BaseHeight = 296;
    public const float RenderScale = 3.0f;

    public static int ScreenWidth => (int)(BaseWidth * RenderScale);
    public static int ScreenHeight => (int)(BaseHeight * RenderScale);

    public const int TargetFps = 60;
    public const string WindowTitle = "Donkey Kong - Raylib-cs";

    public const int InitialLives = 3;
    public const int InitialBonus = 5000;
    public const float BonusTickInterval = 1.2f;
    public const int BonusTickDecrement = 100;

    public const int BarrelJumpScore = 100;
    public const int StageClearScore = 1000;

    public const float PlayerMoveSpeed = 68f;
    public const float PlayerClimbSpeed = 48f;
    public const float PlayerJumpVelocity = -132f;
    public const float Gravity = 420f;

    public const float BarrelRollSpeed = 62f;
    public const float BarrelFallSpeed = 95f;
    public const float BarrelClimbSpeed = 42f;
    public const float BarrelSpawnInterval = 2.6f;
    public const float BarrelClimbChance = 0.35f;
}