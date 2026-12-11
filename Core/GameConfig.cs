namespace Donkey_Kong.Core;

public static class GameConfig
{
    // World coordinates (logical)
    public const int BaseWidth = 256;
    public const int BaseHeight = 256;
    public const float RenderScale = 3.0f;

    public static int ScreenWidth => (int)(BaseWidth * RenderScale);
    public static int ScreenHeight => (int)(BaseHeight * RenderScale);

    public const int TargetFps = 60;
    public const string WindowTitle = "Donkey Kong - Raylib-cs";

    public const int InitialLives = 3;
    public const int InitialBonus = 5000;
    public const float BonusTickInterval = 1.5f;
    public const int BonusTickDecrement = 100;

    public const int BarrelJumpScore = 100;
    public const int StageClearScore = 1000;

    public const float PlayerMoveSpeed = 62f;
    public const float PlayerClimbSpeed = 45f;
    public const float PlayerJumpVelocity = -165f;
    public const float Gravity = 520f;

    public const float BarrelRollSpeed = 55f;
    public const float BarrelFallSpeed = 110f;
    public const float BarrelClimbSpeed = 40f;
    public const float BarrelSpawnInterval = 2.4f;
    public const float BarrelClimbChance = 0.30f;
}
