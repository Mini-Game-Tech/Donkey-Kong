using Donkey_Kong.Entities;
using Raylib_cs;

namespace Donkey_Kong.Utils;

public static class CollisionHelper
{
    public static bool CheckPlayerBarrelHit(Player player, Barrel barrel)
    {
        if (!barrel.IsActive)
            return false;

        return Raylib.CheckCollisionRecs(player.Hitbox, barrel.Hitbox);
    }

    public static bool CheckPlayerJumpedBarrel(Player player, Barrel barrel)
    {
        if (!barrel.IsActive || barrel.HasScoredJump || player.IsClimbing || player.IsGrounded)
            return false;

        float dx = MathF.Abs(player.Position.X - barrel.Position.X);
        bool horizontalOverlap = dx <= (player.Width * 0.5f + barrel.Radius);
        bool aboveBarrel = player.Position.Y < barrel.Position.Y - barrel.Radius * 0.4f &&
                           player.Position.Y > barrel.Position.Y - barrel.Radius * 4.5f;

        return horizontalOverlap && aboveBarrel;
    }
}