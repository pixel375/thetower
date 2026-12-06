namespace Tower.Core;

public enum TowerPlacementResult { Allowed, UnknownTower, NotInLoadout, OutsideMap, PathOrObstacle, Occupied, InsufficientCoins, RunEnded, CommanderAlreadyPlaced, CommanderPlacementClosed }
public sealed record BattleTowerDefinition(string Id, int HalfWidth, int Cost, bool TargetsGround = true, bool TargetsAir = false, bool Indirect = false, StatusKind Effect = StatusKind.None);
public sealed record BattleTower(long Id, string TypeId, BattlefieldPoint Position, int InvestedCoins, TowerTiers Tiers = default,
    TargetPriority Priority = TargetPriority.First, int CooldownTicks = 0, long Kills = 0, long DamageDealt = 0, long CoinsEarned = 0);

/// <summary>Provisional preview catalog. Permanent eligibility and tower-specific
/// branch tier requirements belong to a separate future crafting catalog.</summary>
public static class BattleTowerCatalog
{
    public const int PreviewStartingCoins = 120;
    public const int PathHalfWidth = 675;
    public static BattleTowerDefinition Starter { get; } = new("starter-projectile", 550, 30);
    public static BattleTowerDefinition Ballista { get; } = new("heavy-ballista",550,60);
    public static BattleTowerDefinition Slowing { get; } = new("slowing-tower",550,45,Effect:StatusKind.Slow);
    public static BattleTowerDefinition AntiAir { get; } = new("anti-air-tower",550,50,TargetsGround:false,TargetsAir:true);
    public static BattleTowerDefinition Commander { get; } = new(StarterCommander.Id,550,0);

    // Explicit test/preview catalog entry; not a permanent unlock or starter loadout grant.
    public static BattleTowerDefinition DualPurpose { get; } = new("preview-dual",550,40,true,true);
    // Candidate indirect fire: ground-only, slow single-target physical shot.
    // No splash, unlock, owned loadout entitlement or final art in this pass.
    public static BattleTowerDefinition MortarPreview { get; } = new("preview-mortar",550,75,Indirect:true);
    public static BattleTowerDefinition BurnPreview { get; } = new("preview-burn",550,30,Effect:StatusKind.Burn);
    public static BattleTowerDefinition PoisonPreview { get; } = new("preview-poison",550,30,Effect:StatusKind.Poison);
    public static BattleTowerDefinition SlowPreview { get; } = new("preview-slow",550,30,Effect:StatusKind.Slow);
    public static BattleTowerDefinition? Find(string id) => id == Starter.Id ? Starter : id == Ballista.Id ? Ballista : id == Slowing.Id ? Slowing : id == AntiAir.Id ? AntiAir : id == Commander.Id ? Commander : id == DualPurpose.Id ? DualPurpose :
        id == BurnPreview.Id ? BurnPreview : id == PoisonPreview.Id ? PoisonPreview : id == SlowPreview.Id ? SlowPreview : id == MortarPreview.Id ? MortarPreview : null;

    // Integer coordinates and axis-aligned square footprints; touching edges is legal.
    internal static bool Overlaps(BattlefieldPoint a, int halfA, BattlefieldPoint b, int halfB)
        => Math.Abs((long)a.X - b.X) < (long)halfA + halfB &&
           Math.Abs((long)a.Z - b.Z) < (long)halfA + halfB;

    internal static bool OverlapsRoute(BattlefieldRoute route, BattlefieldPoint p, int half)
    {
        var points = route.Points;
        for (int i = 1; i < points.Count; i++)
        {
            var a = points[i-1]; var b = points[i];
            if ((long)p.X + half > Math.Min(a.X,b.X) - PathHalfWidth &&
                (long)p.X - half < Math.Max(a.X,b.X) + PathHalfWidth &&
                (long)p.Z + half > Math.Min(a.Z,b.Z) - PathHalfWidth &&
                (long)p.Z - half < Math.Max(a.Z,b.Z) + PathHalfWidth) return true;
        }
        return false;
    }

    public static BattlefieldPoint Snap(BattlefieldPoint p)
    {
        // Nearest metre, with midpoint rounded away from zero.
        static int Round(int value) => checked((int)(Math.Round(value / 1000.0, MidpointRounding.AwayFromZero) * 1000));
        return new(Round(p.X), Round(p.Z));
    }
}
