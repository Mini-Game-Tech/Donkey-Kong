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

    private List<Rectangle> _sprites = new();
    private GameState _state = GameState.Title;

    private int _score;
    private int _highScore;
    private int _lives = GameConfig.InitialLives;
    private int _bonus = GameConfig.InitialBonus;
    private float _bonusTimer;
    private bool _debugOverlay = true;
    private bool _disposed;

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

        StartNewGame();
        _state = GameState.Title;
    }

    public void Update(float dt)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.F1))
            _debugOverlay = !_debugOverlay;

        if (_state == GameState.Title)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                StartNewGame();
                _state = GameState.Playing;
            }
            return;
        }

        if (_state == GameState.StageClear)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                ResetRound();
                _bonus = GameConfig.InitialBonus;
                _state = GameState.Playing;
            }
            return;
        }

        if (_state == GameState.GameOver)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.R))
            {
                StartNewGame();
                _state = GameState.Playing;
            }
            return;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            ResetRound();
            return;
        }

        UpdatePlaying(dt);
    }

    private void UpdatePlaying(float dt)
    {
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
        if (_dk.Update(dt, GameConfig.BarrelSpawnInterval))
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
                GameConfig.BarrelRollSpeed * unitScale,
                GameConfig.BarrelFallSpeed * unitScale,
                GameConfig.BarrelClimbSpeed * unitScale,
                GameConfig.BarrelClimbChance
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
            return;
        }

        ResetRound();
    }

    private void StartNewGame()
    {
        _score = 0;
        _lives = GameConfig.InitialLives;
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
            _debugOverlay
        );
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _assets.Dispose();
        _disposed = true;
    }
}