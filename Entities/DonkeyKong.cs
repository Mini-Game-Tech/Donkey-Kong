using System.Numerics;

namespace Donkey_Kong.Entities;

public sealed class DonkeyKong
{
    public Vector2 Position;
    public float Width { get; set; } = 32f;
    public float Height { get; set; } = 28f;

    private float _spawnTimer;
    private float _throwAnimTimer;

    public bool IsThrowing => _throwAnimTimer > 0f;

    public void Reset(Vector2 position)
    {
        Position = position;
        _spawnTimer = 0.8f;
        _throwAnimTimer = 0f;
    }

    /// <summary>
    /// Returns true when a barrel should be spawned.
    /// </summary>
    public bool Update(float dt, float spawnInterval)
    {
        if (_throwAnimTimer > 0f)
            _throwAnimTimer = MathF.Max(0f, _throwAnimTimer - dt);

        _spawnTimer += dt;
        if (_spawnTimer >= spawnInterval)
        {
            _spawnTimer = 0f;
            _throwAnimTimer = 0.45f;
            return true;
        }

        return false;
    }
}
