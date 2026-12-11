using System.Numerics;
using Donkey_Kong.Entities;
using Donkey_Kong.Graphics;
using Donkey_Kong.Utils;
using Donkey_Kong.World;
using Raylib_cs;

namespace Donkey_Kong.Core;

public sealed class GameController : IDisposable
{
    private readonly AssetManager _assets = new();
    private readonly LevelData _level = new();
    private readonly Player _player = new();
    private readonly DonkeyKong _dk = new();
    private readonly List<Barrel> _barrels = new();
    private readonly Renderer _renderer = new();
    private readonly MenuManager _menu = new();
    private readonly GameSettings _settings = new();

    private List<Rectangle> _sprites = new();
    private GameState _state = GameState.MainMenu;

    private int _score;
    private int _highScore;
    private int _lives = GameConfig.InitialLives;
    private int _bonus = GameConfig.InitialBonus;
    private float _bonusTimer;
    private float _stateTimer;
    private bool _disposed;
    private bool _requestExit;

    public bool ShouldClose => _requestExit;

    public void Initialize()
    {
        _assets.Load();

        string sheetPath = Path.Combine(AppContext.BaseDirectory, "assets", "donkey-kong.png");
        _sprites = SpriteSheetExtractor.ExtractSprites(sheetPath);

        _level.Build(_assets.Background.Width, _assets.Background.Height);

        float unitScale = _assets.Background.Height / 256f;
        _player.Width = 14f * unitScale;
        _player.Height = 16f * unitScale;
        _dk.Width = 34f * unitScale;
        _dk.Height = 28f * unitScale;

        ResetRound();
        _state = GameState.MainMenu;
    }

    public void Update(float dt)
    {
        _stateTimer += dt;

        // Global toggles
        if (Raylib.IsKeyPressed(KeyboardKey.F3))
            _settings.ShowFps = !_settings.ShowFps;
        if (Raylib.IsKeyPressed(KeyboardKey.F1))
            _settings.ShowDebug = !_settings.ShowDebug;

        switch (_state)
        {
            case GameState.MainMenu:
                UpdateMainMenu();
                break;
            case GameState.HowToPlay:
                UpdateHowToPlay();
                break;
            case GameState.Settings:
                UpdateSettings();
                break;
            case GameState.Playing:
                UpdatePlaying(dt);
                break;
            case GameState.Paused:
                UpdatePaused();
                break;
            case GameState.StageClear:
                UpdateStageClear();
                break;
            case GameState.GameOver:
                UpdateGameOver();
                break;
        }
    }

    private void UpdateMainMenu()
    {
        MenuAction action = _menu.Update();
        switch (action)
        {
            case MenuAction.Play:
                StartNewGame();
                _state = GameState.Playing;
                _stateTimer = 0f;
                break;
            case MenuAction.HowToPlay:
                _state = GameState.HowToPlay;
                _stateTimer = 0f;
                break;
            case MenuAction.Settings:
                _state = GameState.Settings;
                _stateTimer = 0f;
                break;
            case MenuAction.Exit:
                _requestExit = true;
                break;
        }
    }

    private void UpdateHowToPlay()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Enter) ||
            Raylib.IsKeyPressed(KeyboardKey.Space) ||
            Raylib.IsKeyPressed(KeyboardKey.Escape) ||
            Raylib.IsMouseButtonPressed(MouseButton.Left))
        {
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdateSettings()
    {
        HandleSettingsInput();

        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private int _settingsIndex;
    private Rectangle[] _settingsRects = Array.Empty<Rectangle>();
    public void SetSettingsRects(Rectangle[] rects) => _settingsRects = rects;

    private void HandleSettingsInput()
    {
        int optionCount = 4; // 3 toggles + back
        if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
            _settingsIndex = (_settingsIndex + 1) % optionCount;
        if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
            _settingsIndex = (_settingsIndex - 1 + optionCount) % optionCount;

        // Mouse
        var mouse = Raylib.GetMousePosition();
        for (int i = 0; i < _settingsRects.Length && i < optionCount; i++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, _settingsRects[i]))
            {
                _settingsIndex = i;
                if (Raylib.IsMouseButtonPressed(MouseButton.Left))
                {
                    ActivateSettingsOption(i);
                    return;
                }
            }
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.Right) || Raylib.IsKeyPressed(KeyboardKey.Left))
        {
            ActivateSettingsOption(_settingsIndex);
        }
    }

    private void ActivateSettingsOption(int index)
    {
        switch (index)
        {
            case 0:
                _settings.HardMode = !_settings.HardMode;
                break;
            case 1:
                _settings.ShowFps = !_settings.ShowFps;
                break;
            case 2:
                _settings.ShowDebug = !_settings.ShowDebug;
                break;
            case 3:
                _state = GameState.MainMenu;
                _stateTimer = 0f;
                break;
        }
    }

    private void UpdatePaused()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.P) || Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            _state = GameState.Playing;
            _stateTimer = 0f;
            return;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.M))
        {
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdateStageClear()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsMouseButtonPressed(MouseButton.Left))
        {
            ResetRound();
            _bonus = GameConfig.InitialBonus;
            _state = GameState.Playing;
            _stateTimer = 0f;
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdateGameOver()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.R))
        {
            StartNewGame();
            _state = GameState.Playing;
            _stateTimer = 0f;
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.M) || Raylib.IsMouseButtonPressed(MouseButton.Right))
        {
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdatePlaying(float dt)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.P))
        {
            _state = GameState.Paused;
            _stateTimer = 0f;
            return;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            ResetRound();
            return;
        }

        float unitScale = _assets.Background.Height / 256f;

        // Bonus decrescente nel tempo
        _bonusTimer += dt;
        if (_bonusTimer >= GameConfig.BonusTickInterval)
        {
            _bonusTimer -= GameConfig.BonusTickInterval;
            _bonus = Math.Max(0, _bonus - GameConfig.BonusTickDecrement);
        }

        // Aggiornamento giocatore
        _player.Update(
            dt,
            _level.Girders,
            _level.Ladders,
            _assets.Background.Width,
            GameConfig.PlayerMoveSpeed * unitScale,
            GameConfig.PlayerClimbSpeed * unitScale,
            GameConfig.PlayerJumpVelocity * unitScale,
            GameConfig.Gravity * unitScale
        );

        // Aggiornamento Donkey Kong e lancio barili
        float spawnInterval = _settings.BarrelSpawnInterval;
        if (_dk.Update(dt, spawnInterval))
        {
            SpawnBarrel(unitScale);
        }

        // Aggiornamento barili e collisioni
        for (int i = _barrels.Count - 1; i >= 0; i--)
        {
            Barrel barrel = _barrels[i];
            barrel.Update(
                dt,
                _level.Girders,
                _level.Ladders,
                _assets.Background.Width,
                _assets.Background.Height,
                GameConfig.BarrelRollSpeed * unitScale * _settings.BarrelRollSpeedMultiplier,
                GameConfig.BarrelFallSpeed * unitScale,
                GameConfig.BarrelClimbSpeed * unitScale,
                _settings.HardMode ? 0.45f : GameConfig.BarrelClimbChance
            );

            if (!barrel.IsActive)
            {
                _barrels.RemoveAt(i);
                continue;
            }

            if (CollisionHelper.CheckPlayerJumpedBarrel(_player, barrel))
            {
                barrel.HasScoredJump = true;
                AddScore(GameConfig.BarrelJumpScore);
            }

            if (CollisionHelper.CheckPlayerBarrelHit(_player, barrel))
            {
                HandlePlayerHit();
                return;
            }
        }

        // Vittoria quando Mario raggiunge Pauline in alto
        if (_player.Position.X >= _level.GoalBoundsMin.X &&
            _player.Position.X <= _level.GoalBoundsMax.X &&
            _player.Position.Y <= _level.GoalBoundsMax.Y + 6f)
        {
            AddScore(GameConfig.StageClearScore + _bonus);
            _state = GameState.StageClear;
            _stateTimer = 0f;
        }
    }

    private void SpawnBarrel(float unitScale)
    {
        var barrel = new Barrel
        {
            Radius = 6f * unitScale
        };

        Vector2 spawnPos = new(_dk.Position.X + _dk.Width * 0.45f, _dk.Position.Y);
        barrel.Spawn(spawnPos, initialDirection: 1);
        _barrels.Add(barrel);
    }

    private void HandlePlayerHit()
    {
        _lives--;
        if (_lives <= 0)
        {
            _lives = 0;
            _state = GameState.GameOver;
            _stateTimer = 0f;
            return;
        }

        ResetRound();
    }

    private void StartNewGame()
    {
        _score = 0;
        _lives = _settings.StartingLives;
        _bonus = GameConfig.InitialBonus;
        _bonusTimer = 0f;
        ResetRound();
    }

    private void ResetRound()
    {
        _barrels.Clear();
        _bonusTimer = 0f;
        _player.Reset(_level.PlayerSpawn);
        _dk.Reset(_level.DonkeyKongPosition);
    }

    private void AddScore(int points)
    {
        _score += points;
        if (_score > _highScore)
            _highScore = _score;
    }

    public void Draw()
    {
        _renderer.Draw(
            _state,
            _assets,
            _level,
            _player,
            _dk,
            _barrels,
            _sprites,
            _score,
            _highScore,
            _lives,
            _bonus,
            _settings.ShowDebug,
            _settings.ShowFps,
            _menu,
            _settings,
            _settingsIndex,
            _stateTimer
        );
        // sync mouse hit rects for settings
        SetSettingsRects(Renderer.LastSettingsRectsStatic);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _assets.Dispose();
        _disposed = true;
    }
}
