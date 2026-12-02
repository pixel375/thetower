namespace Tower.Core;

public enum StatusKind { None, Burn, Poison, Slow }

/// <summary>One strongest active effect per kind; equal strength refreshes duration,
/// retains original attribution and pulse phase. Weaker effects do not refresh.
/// Numerical limits and shield interaction are provisional preview rules.</summary>
public readonly record struct StatusEffect(long SourceId, int Magnitude, int RemainingTicks, int PulseTicks)
{
    public bool Active => RemainingTicks > 0;
    public StatusEffect Tick() => RemainingTicks <= 1 ? default : this with
    {
        RemainingTicks = RemainingTicks - 1,
        PulseTicks = PulseTicks == 1 ? ExpeditionRun.TicksPerSecond : PulseTicks - 1
    };
}

public readonly record struct EnemyEffects(StatusEffect Burn, StatusEffect Poison, StatusEffect Slow)
{
    public EnemyEffects Apply(StatusKind kind,long sourceId,int magnitude,int duration)
    {
        if(kind==StatusKind.None) return this;
        if(!Enum.IsDefined(kind)||sourceId<=0||magnitude<=0||duration is < 1 or > 100 ||
            (kind==StatusKind.Slow?magnitude>50:magnitude>20)) throw new ArgumentOutOfRangeException();
        var existing=kind switch {StatusKind.Burn=>Burn,StatusKind.Poison=>Poison,_=>Slow};
        if(existing.Active && magnitude<existing.Magnitude) return this;
        var next=existing.Active && magnitude==existing.Magnitude
            ? existing with { RemainingTicks=Math.Max(existing.RemainingTicks,duration) }
            : new StatusEffect(sourceId,magnitude,duration,ExpeditionRun.TicksPerSecond);
        return kind switch {StatusKind.Burn=>this with {Burn=next},StatusKind.Poison=>this with {Poison=next},_=>this with {Slow=next}};
    }

    public int Movement(int baseMovement) => Math.Max(1,(int)((long)baseMovement*(100-(Slow.Active?Slow.Magnitude:0))/100));
    public EnemyEffects Tick() => new(Burn.Tick(),Poison.Tick(),Slow.Tick());
}
