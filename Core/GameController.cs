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

    private GameState _state = GameState.MainMenu;

    private int _score;
    private int _highScore;
    private int _lives = GameConfig.InitialLives;
    private int _bonus = GameConfig.InitialBonus;
    private float _bonusTimer;
    private float _stateTimer;
    private bool _disposed;
    private bool _requestExit;

    private int _settingsIndex;

    public bool ShouldClose => _requestExit;

    public void Initialize()
    {
        _assets.Load();
        _level.Build(GameConfig.BaseWidth, GameConfig.BaseHeight);

        _player.Width = 12f;
        _player.Height = 16f;
        _dk.Width = 34f;
        _dk.Height = 28f;

        ResetRound();
        _state = GameState.MainMenu;
        _stateTimer = 0f;
    }

    /// <summary>Used by the --smoke-test mode to exercise states without input.</summary>
    public void Smoke_Trigger(GameState state)
    {
        if (state == GameState.Playing && _state != GameState.Playing)
            StartNewGame();
        _state = state;
        _stateTimer = 0f;
    }

    public void Update(float dt)
    {
        _stateTimer += dt;

        // Global hotkeys
        if (Raylib.IsKeyPressed(KeyboardKey.F3))
        {
            _settings.ShowFps = !_settings.ShowFps;
            PlayMenu();
        }

        switch (_state)
        {
            case GameState.MainMenu:   UpdateMainMenu(); break;
            case GameState.HowToPlay:  UpdateHowToPlay(); break;
            case GameState.Settings:   UpdateSettings(); break;
            case GameState.Playing:    UpdatePlaying(dt); break;
            case GameState.Paused:     UpdatePaused(); break;
            case GameState.StageClear: UpdateStageClear(); break;
            case GameState.GameOver:   UpdateGameOver(); break;
        }
    }

    private void UpdateMainMenu()
    {
        MenuAction action = _menu.Update();
        switch (action)
        {
            case MenuAction.Play:
                PlayStart();
                StartNewGame();
                _state = GameState.Playing;
                _stateTimer = 0f;
                break;
            case MenuAction.HowToPlay:
                PlayMenu();
                _state = GameState.HowToPlay;
                _stateTimer = 0f;
                break;
            case MenuAction.Settings:
                PlayMenu();
                _settingsIndex = 0;
                _state = GameState.Settings;
                _stateTimer = 0f;
                break;
            case MenuAction.Exit:
                PlayMenu();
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
            PlayMenu();
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdateSettings()
    {
        int optionCount = 4; // audio, difficulty, fps, back
        if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S)) { _settingsIndex = (_settingsIndex + 1) % optionCount; PlayMenu(); }
        if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W)) { _settingsIndex = (_settingsIndex - 1 + optionCount) % optionCount; PlayMenu(); }

        // Mouse
        var mouse = Raylib.GetMousePosition();
        var rects = Renderer.LastSettingsRects;
        for (int i = 0; i < rects.Length && i < optionCount; i++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, rects[i]))
            {
                if (_settingsIndex != i) { _settingsIndex = i; }
                if (Raylib.IsMouseButtonPressed(MouseButton.Left))
                {
                    ActivateSettingsOption(i);
                    return;
                }
            }
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            ActivateSettingsOption(_settingsIndex);

        if (Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            PlayMenu();
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void ActivateSettingsOption(int index)
    {
        switch (index)
        {
            case 0: _settings.SoundEnabled = !_settings.SoundEnabled; PlayMenu(); break;
            case 1: _settings.HardMode = !_settings.HardMode; PlayMenu(); break;
            case 2: _settings.ShowFps = !_settings.ShowFps; PlayMenu(); break;
            case 3:
                PlayMenu();
                _state = GameState.MainMenu;
                _stateTimer = 0f;
                break;
        }
    }

    private void UpdatePaused()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.P) || Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            PlayMenu();
            _state = GameState.Playing;
            _stateTimer = 0f;
            return;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.M))
        {
            PlayMenu();
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdateStageClear()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsMouseButtonPressed(MouseButton.Left))
        {
            PlayStart();
            ResetRound();
            _state = GameState.Playing;
            _stateTimer = 0f;
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.M))
        {
            PlayMenu();
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdateGameOver()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.R))
        {
            PlayStart();
            StartNewGame();
            _state = GameState.Playing;
            _stateTimer = 0f;
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.M) || Raylib.IsMouseButtonPressed(MouseButton.Right))
        {
            PlayMenu();
            _state = GameState.MainMenu;
            _stateTimer = 0f;
        }
    }

    private void UpdatePlaying(float dt)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.P))
        {
            PlayMenu();
            _state = GameState.Paused;
            _stateTimer = 0f;
            return;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            PlayMenu();
            ResetRound();
            return;
        }

        // Bonus countdown
        _bonusTimer += dt;
        if (_bonusTimer >= GameConfig.BonusTickInterval)
        {
            _bonusTimer -= GameConfig.BonusTickInterval;
            _bonus = Math.Max(0, _bonus - GameConfig.BonusTickDecrement);
        }

        bool wasGrounded = _player.IsGrounded;
        _player.Update(
            dt,
            _level.Girders,
            _level.Ladders,
            GameConfig.BaseWidth,
            GameConfig.PlayerMoveSpeed,
            GameConfig.PlayerClimbSpeed,
            GameConfig.PlayerJumpVelocity,
            GameConfig.Gravity
        );
        // jump sound: detect takeoff
        if (wasGrounded && !_player.IsGrounded && !_player.IsClimbing && _player.Velocity.Y < 0)
            PlayJump();

        // DK + barrels
        if (_dk.Update(dt, _settings.BarrelSpawnInterval))
            SpawnBarrel();

        for (int i = _barrels.Count - 1; i >= 0; i--)
        {
            Barrel barrel = _barrels[i];
            barrel.Update(
                dt,
                _level.Girders,
                _level.Ladders,
                GameConfig.BaseWidth,
                GameConfig.BaseHeight,
                GameConfig.BarrelRollSpeed * _settings.BarrelRollSpeedMultiplier,
                GameConfig.BarrelFallSpeed,
                GameConfig.BarrelClimbSpeed,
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
                PlayScore();
            }

            if (CollisionHelper.CheckPlayerBarrelHit(_player, barrel))
            {
                HandlePlayerHit();
                return;
            }
        }

        // Win condition: reach Pauline platform area
        if (_player.Position.X >= _level.GoalMin.X &&
            _player.Position.X <= _level.GoalMax.X &&
            _player.Position.Y <= _level.GoalMax.Y + 4f &&
            _player.IsGrounded)
        {
            AddScore(GameConfig.StageClearScore + _bonus);
            PlayWin();
            _state = GameState.StageClear;
            _stateTimer = 0f;
        }
    }

    private void SpawnBarrel()
    {
        var barrel = new Barrel { Radius = 5.5f };
        Vector2 spawnPos = new(_dk.Position.X + _dk.Width * 0.35f, _dk.Position.Y + 2f);
        barrel.Spawn(spawnPos, initialDirection: 1);
        _barrels.Add(barrel);
    }

    private void HandlePlayerHit()
    {
        PlayHit();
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
        _stateTimer = 0f;
        ResetRound();
    }

    private void ResetRound()
    {
        _barrels.Clear();
        _bonusTimer = 0f;
        _bonus = GameConfig.InitialBonus;
        _player.Reset(_level.PlayerSpawn);
        _dk.Reset(_level.DonkeyKongPosition);
    }

    private void AddScore(int points)
    {
        _score += points;
        if (_score > _highScore) _highScore = _score;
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
            _score,
            _highScore,
            _lives,
            _bonus,
            _menu,
            _settings,
            _settingsIndex,
            _stateTimer
        );
    }

    // --- sound helpers (respect setting) ---
    private void PlayMenu() { if (_settings.SoundEnabled) _assets.Play(_assets.SfxMenu, 0.5f); }
    private void PlayStart() { if (_settings.SoundEnabled) _assets.Play(_assets.SfxStart, 0.5f); }
    private void PlayJump() { if (_settings.SoundEnabled) _assets.Play(_assets.SfxJump, 0.4f); }
    private void PlayScore() { if (_settings.SoundEnabled) _assets.Play(_assets.SfxScore, 0.45f); }
    private void PlayHit() { if (_settings.SoundEnabled) _assets.Play(_assets.SfxHit, 0.6f); }
    private void PlayWin() { if (_settings.SoundEnabled) _assets.Play(_assets.SfxWin, 0.5f); }

    public void Dispose()
    {
        if (_disposed) return;
        _assets.Dispose();
        _disposed = true;
    }
}
