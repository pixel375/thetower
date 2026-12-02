namespace Tower.Core;

public enum SnapshotRelation
{
    DifferentScope,
    Identical,
    LeftIsDirectParent,
    RightIsDirectParent,
    DifferentAtSameRevision,
    UnprovenAncestry
}

/// <summary>
/// Conservative local revision comparison. Only equality and a directly matching
/// parent link establish a relationship here. A higher revision alone does not
/// establish ancestry. Never selects a cloud winner or verifies trusted ownership.
/// </summary>
public static class SnapshotRelations
{
    public static SnapshotRelation Compare(LocalSnapshot left, LocalSnapshot right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.ScopeId != right.ScopeId) return SnapshotRelation.DifferentScope;
        if (string.Equals(left.Fingerprint, right.Fingerprint, StringComparison.Ordinal))
            return SnapshotRelation.Identical;
        if (left.Revision == right.Revision) return SnapshotRelation.DifferentAtSameRevision;
        // Revisions are positive, so subtraction in the direction of larger is safe.
        if (right.Revision > left.Revision && right.Revision - left.Revision == 1 &&
            string.Equals(right.ParentFingerprint, left.Fingerprint, StringComparison.Ordinal))
            return SnapshotRelation.LeftIsDirectParent;
        if (left.Revision > right.Revision && left.Revision - right.Revision == 1 &&
            string.Equals(left.ParentFingerprint, right.Fingerprint, StringComparison.Ordinal))
            return SnapshotRelation.RightIsDirectParent;
        return SnapshotRelation.UnprovenAncestry;
    }
}
