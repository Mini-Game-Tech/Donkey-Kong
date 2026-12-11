using Raylib_cs;

namespace Donkey_Kong.Graphics;

public sealed class SpriteAnimation
{
    private readonly List<Rectangle> _frames;
    private readonly float _frameDuration;
    private float _timer;
    private int _currentIndex;

    public SpriteAnimation(IEnumerable<Rectangle> frames, float frameDuration = 0.12f)
    {
        _frames = frames.ToList();
        _frameDuration = MathF.Max(0.01f, frameDuration);
    }

    public bool HasFrames => _frames.Count > 0;

    public void Reset()
    {
        _timer = 0f;
        _currentIndex = 0;
    }

    public void Update(float dt, bool active = true)
    {
        if (!active || _frames.Count <= 1)
            return;

        _timer += dt;
        while (_timer >= _frameDuration)
        {
            _timer -= _frameDuration;
            _currentIndex = (_currentIndex + 1) % _frames.Count;
        }
    }

    public Rectangle GetCurrentFrame(bool flipHorizontal = false)
    {
        if (_frames.Count == 0)
            return new Rectangle(0, 0, 16, 16);

        Rectangle rect = _frames[_currentIndex];
        return flipHorizontal
            ? new Rectangle(rect.X, rect.Y, -rect.Width, rect.Height)
            : rect;
    }
}