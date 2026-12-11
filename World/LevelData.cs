using System.Numerics;

namespace Donkey_Kong.World;

public sealed class LevelData
{
    public List<Girder> Girders { get; } = new();
    public List<Ladder> Ladders { get; } = new();

    public Vector2 PlayerSpawn { get; private set; }
    public Vector2 DonkeyKongPosition { get; private set; }
    public Vector2 PaulinePosition { get; private set; }
    public Vector2 GoalMin { get; private set; }
    public Vector2 GoalMax { get; private set; }

    /// <summary>
    /// Build a classic-style single-screen layout in logical coordinates (256x256).
    /// </summary>
    public void Build(float w, float h)
    {
        Girders.Clear();
        Ladders.Clear();

        // Top platform (Pauline)
        Girders.Add(new Girder(0.36f * w, 0.20f * h, 0.64f * w, 0.20f * h));

        // Floor 6 (DK platform + slope down to right)
        Girders.Add(new Girder(0.00f * w, 0.30f * h, 0.62f * w, 0.30f * h));
        Girders.Add(new Girder(0.62f * w, 0.30f * h, 0.94f * w, 0.33f * h));

        // Floor 5 slopes up to the right
        Girders.Add(new Girder(0.06f * w, 0.45f * h, 1.00f * w, 0.40f * h));

        // Floor 4 slopes down to the right
        Girders.Add(new Girder(0.00f * w, 0.55f * h, 0.94f * w, 0.60f * h));

        // Floor 3 slopes up to the right
        Girders.Add(new Girder(0.06f * w, 0.72f * h, 1.00f * w, 0.67f * h));

        // Floor 2 slopes down to the right
        Girders.Add(new Girder(0.00f * w, 0.82f * h, 0.94f * w, 0.87f * h));

        // Ground
        Girders.Add(new Girder(0.00f * w, 0.96f * h, 0.50f * w, 0.96f * h));
        Girders.Add(new Girder(0.50f * w, 0.96f * h, 1.00f * w, 0.94f * h));

        float hw = 0.035f * w;

        // Ladders (bottom -> top). X positions chosen to align with classic feel.
        AddLadder(0.74f * w, 0.86f * h, 0.95f * h, hw, canBarrelsClimb: false);
        AddLadder(0.22f * w, 0.71f * h, 0.83f * h, hw, canBarrelsClimb: true);
        AddLadder(0.52f * w, 0.69f * h, 0.84f * h, hw, canBarrelsClimb: true);
        AddLadder(0.82f * w, 0.58f * h, 0.69f * h, hw, canBarrelsClimb: true);
        AddLadder(0.56f * w, 0.57f * h, 0.70f * h, hw, canBarrelsClimb: true);
        AddLadder(0.18f * w, 0.44f * h, 0.56f * h, hw, canBarrelsClimb: true);
        AddLadder(0.40f * w, 0.43f * h, 0.57f * h, hw, canBarrelsClimb: true);
        AddLadder(0.82f * w, 0.32f * h, 0.41f * h, hw, canBarrelsClimb: true);
        // Top ladder to Pauline platform
        AddLadder(0.50f * w, 0.20f * h, 0.30f * h, hw, canBarrelsClimb: false);

        // A broken ladder for flavor (not climbable) on ground area
        AddLadder(0.35f * w, 0.88f * h, 0.96f * h, hw, canBarrelsClimb: false, isBroken: true);

        PlayerSpawn = new Vector2(0.14f * w, 0.96f * h);
        DonkeyKongPosition = new Vector2(0.20f * w, 0.30f * h);
        PaulinePosition = new Vector2(0.48f * w, 0.20f * h);

        GoalMin = new Vector2(0.36f * w, 0.12f * h);
        GoalMax = new Vector2(0.64f * w, 0.205f * h);
    }

    private void AddLadder(float x, float approxTopY, float approxBottomY, float halfWidth, bool canBarrelsClimb, bool isBroken = false)
    {
        float topY = SnapToNearestGirderY(x, approxTopY);
        float bottomY = SnapToNearestGirderY(x, approxBottomY);
        Ladders.Add(new Ladder(x, topY, bottomY, halfWidth, canBarrelsClimb, isBroken));
    }

    private float SnapToNearestGirderY(float x, float y)
    {
        float best = y;
        float bestDiff = float.MaxValue;
        foreach (var girder in Girders)
        {
            if (!girder.ContainsX(x)) continue;
            float gy = girder.GetSurfaceYAt(x);
            float diff = MathF.Abs(gy - y);
            if (diff < bestDiff) { bestDiff = diff; best = gy; }
        }
        return best;
    }
}
