namespace Donkey_Kong.World;

public sealed class Ladder
{
    public float X { get; }
    public float TopY { get; }
    public float BottomY { get; }
    public float HalfWidth { get; }
    public bool CanBarrelsClimb { get; }
    public bool IsBroken { get; }

    public Ladder(float x, float topY, float bottomY, float halfWidth = 6f, bool canBarrelsClimb = true, bool isBroken = false)
    {
        X = x;
        TopY = MathF.Min(topY, bottomY);
        BottomY = MathF.Max(topY, bottomY);
        HalfWidth = halfWidth;
        CanBarrelsClimb = canBarrelsClimb;
        IsBroken = isBroken;
    }

    public bool CanPlayerAttach(float px, float py, float verticalMargin = 10f, float horizontalReach = 0f)
    {
        if (IsBroken) return false;
        float reach = MathF.Max(HalfWidth, horizontalReach);
        bool withinX = MathF.Abs(px - X) <= reach;
        bool withinY = py >= TopY - verticalMargin && py <= BottomY + verticalMargin;
        return withinX && withinY;
    }
}
