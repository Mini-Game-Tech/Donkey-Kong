namespace Donkey_Kong.Core;

public sealed class GameSettings
{
    public bool SoundEnabled { get; set; } = true;
    public bool ShowFps { get; set; } = false;
    public bool HardMode { get; set; } = false;

    public float BarrelSpawnInterval => HardMode ? 1.7f : GameConfig.BarrelSpawnInterval;
    public float BarrelRollSpeedMultiplier => HardMode ? 1.25f : 1.0f;
    public int StartingLives => HardMode ? 2 : GameConfig.InitialLives;
}
