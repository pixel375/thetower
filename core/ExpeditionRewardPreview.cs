namespace Tower.Core;

/// <summary>Provisional, isolated preview accounting. Not currency issuance,
/// an entitlement, a save format, a chest roll or a production reward receipt.</summary>
public readonly record struct PreviewRewards(long Resources, long Xp, long Keys, long Gems)
{
    public static PreviewRewards operator +(PreviewRewards a,PreviewRewards b) => new(
        checked(a.Resources+b.Resources),checked(a.Xp+b.Xp),checked(a.Keys+b.Keys),checked(a.Gems+b.Gems));
}

public static class ExpeditionRewardPreview
{
    // No ordinary enemy permanent drop. HQ resource yield applies once to
    // eligible wave and boss resource amounts; no bonus to XP, gems or keys.
    // Exact reward tables and resource identities are deliberately provisional.
    public static PreviewRewards Wave(HeadquartersCombatSnapshot hq) =>
        new(HeadquartersCombatSnapshot.ApplyAdditivePercent(20,hq.ResourceYieldBonusPercent),5,0,0);
    public static PreviewRewards MiniBoss(HeadquartersCombatSnapshot hq) =>
        new(HeadquartersCombatSnapshot.ApplyAdditivePercent(20,hq.ResourceYieldBonusPercent),0,1,1);
    public static PreviewRewards Victory(HeadquartersCombatSnapshot hq) =>
        new(HeadquartersCombatSnapshot.ApplyAdditivePercent(40,hq.ResourceYieldBonusPercent),20,1,3);
}

public readonly record struct PreviewWaveReceipt(int EncounterIndex, PreviewRewards Rewards, int CompletionCoins);
public readonly record struct DamageFeedback(long EnemyId, BattlefieldPoint Position, int Damage, int Height, bool StatusPulse);
