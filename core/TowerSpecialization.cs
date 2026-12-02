namespace Tower.Core;

public enum TowerUpgradeResult { Allowed, UnknownTower, InvalidBranch, MaximumTier, CrossPathLimit, NotUnlocked, InsufficientCoins, RunEnded }

/// <summary>Independent permanent tier eligibility and restricted deployment progress.</summary>
public readonly record struct TowerTiers(int A, int B, int C)
{
    public bool IsValidUnlock => A is >= 0 and <= 5 && B is >= 0 and <= 5 && C is >= 0 and <= 5;
    public bool IsValidDeployment => IsValidUnlock &&
        (A > 0 ? 1 : 0) + (B > 0 ? 1 : 0) + (C > 0 ? 1 : 0) <= 2 &&
        (A > 2 ? 1 : 0) + (B > 2 ? 1 : 0) + (C > 2 ? 1 : 0) <= 1;
    public int At(int branch) => branch switch
    {
        0 => A, 1 => B, 2 => C, _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };
    public TowerTiers With(int branch, int tier) => branch switch
    {
        0 => this with { A = tier }, 1 => this with { B = tier }, 2 => this with { C = tier },
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };
}

public static class TowerSpecialization
{
    public static TowerUpgradeResult Check(TowerTiers purchased, TowerTiers unlocked, int branch)
    {
        if (!purchased.IsValidDeployment || !unlocked.IsValidUnlock ||
            purchased.A > unlocked.A || purchased.B > unlocked.B || purchased.C > unlocked.C)
            throw new ArgumentException("Invalid tower tier state.");
        if (branch is < 0 or > 2) return TowerUpgradeResult.InvalidBranch;
        int next = purchased.At(branch) + 1;
        if (next > 5) return TowerUpgradeResult.MaximumTier;
        if (!purchased.With(branch, next).IsValidDeployment) return TowerUpgradeResult.CrossPathLimit;
        if (next > unlocked.At(branch)) return TowerUpgradeResult.NotUnlocked;
        return TowerUpgradeResult.Allowed;
    }

    // Preview-only pricing; no HQ mapping or permanent crafting rule.
    public static int PreviewCost(int tier) => tier is >= 1 and <= 5
        ? tier * 5 : throw new ArgumentOutOfRangeException(nameof(tier));
}
