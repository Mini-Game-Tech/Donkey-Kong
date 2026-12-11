namespace Donkey_Kong.World;

public sealed class Ladder
{
    public float X { get; }
    public float TopY { get; }
    public float BottomY { get; }
    public float HalfWidth { get; }
    public bool CanBarrelsClimb { get; }

    public Ladder(float x, float topY, float bottomY, float halfWidth = 6f, bool canBarrelsClimb = true)
    {
        X = x;
        TopY = MathF.Min(topY, bottomY);
        BottomY = MathF.Max(topY, bottomY);
        HalfWidth = halfWidth;
        CanBarrelsClimb = canBarrelsClimb;
    }

    public bool CanPlayerAttach(float px, float py)
    {
        bool withinX = MathF.Abs(px - X) <= HalfWidth;
        bool withinY = py >= TopY - 6f && py <= BottomY + 6f;
        return withinX && withinY;
    }
}