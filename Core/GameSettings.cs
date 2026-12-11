namespace Donkey_Kong.Core;

public sealed class GameSettings
{
    public bool ShowDebug { get; set; } = false;
    public bool ShowFps { get; set; } = false;
    public bool HardMode { get; set; } = false;

    public float BarrelSpawnInterval => HardMode ? 1.8f : GameConfig.BarrelSpawnInterval;
    public float BarrelRollSpeedMultiplier => HardMode ? 1.2f : 1.0f;
    public int StartingLives => HardMode ? 2 : GameConfig.InitialLives;
}
