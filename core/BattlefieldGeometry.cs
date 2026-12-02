namespace Tower.Core;

public enum EnemyMovement { Ground, Flying, AdvancedFlying }
public sealed record BattlefieldObstacle(BattlefieldPoint Center, int HalfWidth, int Height);

/// <summary>Preview geometry: integer-mm positions, authored rectangular solid
/// obstacles; conservative closed-volume contact blocks direct fire.
/// Direct flight uses straight-line distance; ordinary flight follows the route.</summary>
public static class BattlefieldGeometry
{
    public const int TowerAttackHeight = 1100;
    public static int EnemyHeight(EnemyMovement movement) => movement == EnemyMovement.Ground ? 550 : 3050;
    public static int TravelLength(BattlefieldRoute route, EnemyMovement movement)
    {
        if (movement != EnemyMovement.AdvancedFlying) return route.Length;
        long squared = TowerCombat.SquaredDistance(route.Points[0], route.Points[^1]);
        int length = (int)Math.Sqrt(squared);
        return (long)length * length < squared ? length + 1 : length;
    }
    public static BattlefieldPoint PositionAt(BattlefieldRoute route, EnemyMovement movement, int distance)
    {
        if (movement != EnemyMovement.AdvancedFlying) return route.PositionAt(distance);
        int length = TravelLength(route,movement);
        if (distance < 0 || distance > length) throw new ArgumentOutOfRangeException(nameof(distance));
        var a=route.Points[0]; var b=route.Points[^1];
        if (length==0) return b;
        return new(a.X+(int)((long)(b.X-a.X)*distance/length),a.Z+(int)((long)(b.Z-a.Z)*distance/length));
    }

    public static bool HasLineOfSight(BattlefieldPoint from, int fromHeight, BattlefieldPoint to, int toHeight,
        IEnumerable<BattlefieldObstacle> obstacles)
    {
        foreach(var o in obstacles)
        {
            decimal low=0, high=1;
            if (Clip(from.X,to.X,o.Center.X-o.HalfWidth,o.Center.X+o.HalfWidth,ref low,ref high) &&
                Clip(from.Z,to.Z,o.Center.Z-o.HalfWidth,o.Center.Z+o.HalfWidth,ref low,ref high) &&
                Clip(fromHeight,toHeight,0,o.Height,ref low,ref high)) return false;
        }
        return true;
    }

    private static bool Clip(int a,int b,int min,int max,ref decimal low,ref decimal high)
    {
        if(a==b) return a>=min&&a<=max;
        decimal u=((decimal)min-a)/(b-a), v=((decimal)max-a)/(b-a);
        low=Math.Max(low,Math.Min(u,v)); high=Math.Min(high,Math.Max(u,v));
        return low<=high;
    }
}
