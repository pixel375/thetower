namespace Tower.Core;

public enum HeadquartersAttribute { MaximumHealth, Regeneration, TowerDamage, TowerAttackSpeed, ResourceYield, EnemyCoins, SellRefund }

/// <summary>Independent purchased tiers, never automatically granted by HQ level.
/// Purchased through the settlement inventory; durable save integration remains separate.</summary>
public readonly record struct HeadquartersCombatTiers(int MaximumHealth, int Regeneration, int TowerDamage,
    int TowerAttackSpeed, int ResourceYield, int EnemyCoins, int SellRefund)
{
    public int At(HeadquartersAttribute attribute) => attribute switch
    {
        HeadquartersAttribute.MaximumHealth => MaximumHealth,
        HeadquartersAttribute.Regeneration => Regeneration,
        HeadquartersAttribute.TowerDamage => TowerDamage,
        HeadquartersAttribute.TowerAttackSpeed => TowerAttackSpeed,
        HeadquartersAttribute.ResourceYield => ResourceYield,
        HeadquartersAttribute.EnemyCoins => EnemyCoins,
        HeadquartersAttribute.SellRefund => SellRefund,
        _ => throw new ArgumentOutOfRangeException(nameof(attribute))
    };
    public HeadquartersCombatTiers With(HeadquartersAttribute attribute, int tier) => attribute switch
    {
        HeadquartersAttribute.MaximumHealth => this with { MaximumHealth=tier },
        HeadquartersAttribute.Regeneration => this with { Regeneration=tier },
        HeadquartersAttribute.TowerDamage => this with { TowerDamage=tier },
        HeadquartersAttribute.TowerAttackSpeed => this with { TowerAttackSpeed=tier },
        HeadquartersAttribute.ResourceYield => this with { ResourceYield=tier },
        HeadquartersAttribute.EnemyCoins => this with { EnemyCoins=tier },
        HeadquartersAttribute.SellRefund => this with { SellRefund=tier },
        _ => throw new ArgumentOutOfRangeException(nameof(attribute))
    };

    public bool IsEligible(int headquartersLevel)
    {
        int maximum=SettlementProgression.MaximumTier(headquartersLevel);
        foreach(var attribute in Enum.GetValues<HeadquartersAttribute>())
        {
            int tier=At(attribute);
            if(tier<0 || tier>maximum) return false;
        }
        return true;
    }
}

/// <summary>Immutable captured HQ state. All numerical coefficients, rounding
/// and delay below are provisional preview balancing, not final content.
/// Only health and regeneration scale automatically with HQ building level.
/// Resource yield is retained for later reward settlement; no rewards issued here.</summary>
public sealed class HeadquartersCombatSnapshot
{
    public int HeadquartersLevel { get; }
    public HeadquartersCombatTiers Tiers { get; }
    public int MaximumHealth { get; }
    public int RegenerationPerSecond { get; }
    public int RegenerationDelayTicks { get; }
    public int DamageBonusPercent { get; }
    public int AttackSpeedBonusPercent { get; }
    public int ResourceYieldBonusPercent { get; }
    public int EnemyCoinBonusPercent { get; }
    public int SellRefundPercent { get; }

    private HeadquartersCombatSnapshot(int level, HeadquartersCombatTiers tiers, int health, int regeneration,
        int delay, int damage, int speed, int resourceYield, int coins, int refund)
    {
        HeadquartersLevel=level; Tiers=tiers; MaximumHealth=health; RegenerationPerSecond=regeneration;
        RegenerationDelayTicks=delay; DamageBonusPercent=damage; AttackSpeedBonusPercent=speed;
        ResourceYieldBonusPercent=resourceYield; EnemyCoinBonusPercent=coins; SellRefundPercent=refund;
    }

    public static HeadquartersCombatSnapshot Capture(int level, HeadquartersCombatTiers tiers = default)
    {
        if (level < 1 || !tiers.IsEligible(level)) throw new ArgumentOutOfRangeException(nameof(tiers));
        return new(level,tiers,checked(100+5*(level-1)+10*tiers.MaximumHealth),
            checked(1+(level-1)+tiers.Regeneration),20,
            checked(25*tiers.TowerDamage),checked(25*tiers.TowerAttackSpeed),
            checked(5*tiers.ResourceYield),checked(25*tiers.EnemyCoins),
            (int)Math.Min(100,50L+5L*tiers.SellRefund));
    }

    // Compatibility for explicit legacy combat fixtures. Real settlement preview
    // entry always captures current HQ progression, including regeneration.
    internal static HeadquartersCombatSnapshot Legacy(int health)
    {
        if (health <= 0) throw new ArgumentOutOfRangeException(nameof(health));
        return new(1,default,health,0,20,0,0,0,0,50);
    }

    public static int ApplyAdditivePercent(int baseValue, params int[] bonuses)
    {
        if (baseValue < 0 || bonuses.Any(b=>b<0)) throw new ArgumentOutOfRangeException();
        long sum=100;
        foreach (int bonus in bonuses) sum=checked(sum+bonus);
        return checked((int)(checked(baseValue*sum)/100));
    }

    public int KillCoins(int baseline) => ApplyAdditivePercent(baseline,EnemyCoinBonusPercent);
    public int Refund(int invested) => checked((int)((long)invested*SellRefundPercent/100));
    public int AttackInterval(int baselineTicks)
    {
        if (baselineTicks<=0) throw new ArgumentOutOfRangeException(nameof(baselineTicks));
        long divisor=100L+AttackSpeedBonusPercent;
        return (int)Math.Max(1,((long)baselineTicks*100+divisor-1)/divisor);
    }
}

public static class HeadquartersCombatProgression
{
    // Authored preview recipes only. A missing recipe is not an approved
    // endgame ceiling. Each attribute pays for its own next tier independently.
    public static IReadOnlyList<MaterialAmount>? Cost(HeadquartersAttribute attribute, int tier)
    {
        if(!Enum.IsDefined(attribute) || tier<1) throw new ArgumentOutOfRangeException();
        return tier switch
        {
            1=>Array.AsReadOnly(new MaterialAmount[]{new("wood",3),new("stone",2)}),
            2=>Array.AsReadOnly(new MaterialAmount[]{new("wood",6),new("stone",4),new("plank",2),new("copper",1)}),
            _=>null
        };
    }

    public static UpgradeResult CheckTier(HeadquartersCombatTiers purchased,int level,HeadquartersAttribute attribute)
    {
        if(!Enum.IsDefined(attribute)) return UpgradeResult.UnknownAttribute;
        if(!purchased.IsEligible(level)) throw new ArgumentException("Invalid purchased HQ tiers.");
        int next=checked(purchased.At(attribute)+1);
        if(next>SettlementProgression.MaximumTier(level)) return UpgradeResult.HeadquartersTier;
        return Cost(attribute,next)==null?UpgradeResult.RecipeUnavailable:UpgradeResult.Allowed;
    }
}
