namespace Donkey_Kong.World;

public sealed class Girder
{
    public float StartX { get; }
    public float StartY { get; }
    public float EndX { get; }
    public float EndY { get; }

    public Girder(float startX, float startY, float endX, float endY)
    {
        StartX = startX;
        StartY = startY;
        EndX = endX;
        EndY = endY;
    }

    public bool ContainsX(float x) => x >= MathF.Min(StartX, EndX) && x <= MathF.Max(StartX, EndX);

    public float GetSurfaceYAt(float x)
    {
        float dx = EndX - StartX;
        if (MathF.Abs(dx) < 0.001f)
            return StartY;

        float t = Math.Clamp((x - StartX) / dx, 0f, 1f);
        return StartY + (EndY - StartY) * t;
    }

    public int GetRollDirection() => EndX >= StartX ? 1 : -1;
}