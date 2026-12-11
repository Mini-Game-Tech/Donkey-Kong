using System.Numerics;

namespace Donkey_Kong.World;

public sealed class LevelData
{
    public List<Girder> Girders { get; } = new();
    public List<Ladder> Ladders { get; } = new();

    public Vector2 PlayerSpawn { get; private set; }
    public Vector2 DonkeyKongPosition { get; private set; }
    public Vector2 PaulinePosition { get; private set; }
    public Vector2 GoalBoundsMin { get; private set; }
    public Vector2 GoalBoundsMax { get; private set; }

    public void Build(float width, float height)
    {
        Girders.Clear();
        Ladders.Clear();

        // Piattaforma alta di Pauline
        Girders.Add(new Girder(0.388f * width, 0.242f * height, 0.612f * width, 0.242f * height));

        // 6° piano (in alto: tratto orizzontale dove sta DK + discesa a destra)
        Girders.Add(new Girder(0.000f * width, 0.328f * height, 0.640f * width, 0.328f * height));
        Girders.Add(new Girder(0.640f * width, 0.328f * height, 0.930f * width, 0.344f * height));

        // 5° piano (sale leggermente verso destra)
        Girders.Add(new Girder(0.070f * width, 0.468f * height, 1.000f * width, 0.422f * height));

        // 4° piano (scende verso destra)
        Girders.Add(new Girder(0.000f * width, 0.562f * height, 0.930f * width, 0.609f * height));

        // 3° piano (sale leggermente verso destra)
        Girders.Add(new Girder(0.070f * width, 0.734f * height, 1.000f * width, 0.688f * height));

        // 2° piano (scende verso destra)
        Girders.Add(new Girder(0.000f * width, 0.828f * height, 0.930f * width, 0.875f * height));

        // 1° piano (in basso: tratto orizzontale a sinistra + leggera pendenza a destra)
        Girders.Add(new Girder(0.000f * width, 0.968f * height, 0.500f * width, 0.968f * height));
        Girders.Add(new Girder(0.500f * width, 0.968f * height, 1.000f * width, 0.945f * height));

        float hw = 0.034f * width;

        // Scale dal basso verso l'alto (top/bottom agganciati alle superfici delle travi)
        AddLadder(0.750f * width, 0.865f * height, 0.955f * height, hw, canBarrelsClimb: false);
        AddLadder(0.240f * width, 0.722f * height, 0.838f * height, hw, canBarrelsClimb: true);
        AddLadder(0.520f * width, 0.703f * height, 0.850f * height, hw, canBarrelsClimb: true);
        AddLadder(0.840f * width, 0.598f * height, 0.700f * height, hw, canBarrelsClimb: true);
        AddLadder(0.560f * width, 0.588f * height, 0.715f * height, hw, canBarrelsClimb: true);
        AddLadder(0.200f * width, 0.460f * height, 0.572f * height, hw, canBarrelsClimb: true);
        AddLadder(0.380f * width, 0.452f * height, 0.582f * height, hw, canBarrelsClimb: true);
        AddLadder(0.840f * width, 0.340f * height, 0.432f * height, hw, canBarrelsClimb: true);
        AddLadder(0.450f * width, 0.242f * height, 0.328f * height, hw, canBarrelsClimb: false);

        PlayerSpawn = new Vector2(0.18f * width, 0.968f * height);
        DonkeyKongPosition = new Vector2(0.24f * width, 0.328f * height);
        PaulinePosition = new Vector2(0.46f * width, 0.242f * height);

        GoalBoundsMin = new Vector2(0.38f * width, 0.16f * height);
        GoalBoundsMax = new Vector2(0.62f * width, 0.25f * height);
    }

    private void AddLadder(float x, float approxTopY, float approxBottomY, float halfWidth, bool canBarrelsClimb)
    {
        float topY = SnapToNearestGirderY(x, approxTopY);
        float bottomY = SnapToNearestGirderY(x, approxBottomY);
        Ladders.Add(new Ladder(x, topY, bottomY, halfWidth, canBarrelsClimb));
    }

    private float SnapToNearestGirderY(float x, float y)
    {
        float best = y;
        float bestDiff = float.MaxValue;
        foreach (var girder in Girders)
        {
            if (!girder.ContainsX(x))
                continue;
            float gy = girder.GetSurfaceYAt(x);
            float diff = MathF.Abs(gy - y);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                best = gy;
            }
        }
        return best;
    }
}