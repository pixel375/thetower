using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    internal int CheckExportedDeposits(List<string> missing)
    {
        int loaded=0;
        foreach(var (id,stem,required) in bundledDepositKinds)
        {
            if(!required && !HasDepositPack(stem))continue;
            // Optional P0/expansion models can legitimately occupy these cells
            // instead. Decode the exported fallback directly in that case and
            // never let a user's Downloads ZIP satisfy this package check.
            if(ReadLocalDeposit(stem,bundledOnly:true)==null)
                missing.Add("deposits/"+id);
            else loaded++;
        }
        return loaded;
    }

    internal bool VerifyAdditionalBundledReliefs((string Id,string Stem)[] expected)
    {
        var prior=Session.Fingerprint();
        foreach(var (id,stem) in expected)
        {
            if(DepositStem(id)!=stem ||
                !bundledDepositKinds.Any(kind=>kind.Id==id && kind.Stem==stem) ||
                ReadLocalDeposit(stem,bundledOnly:true) is not {} packed)return false;
            int visible=0;
            foreach(var d in region.PreviewDeposits.Where(d=>d.ResourceId==id))
            {
                if(optionalDepositModels.ContainsKey(d.Tile))continue;
                var center=new Vector3(d.Tile.X+.5f,0,d.Tile.Z+.5f);
                if(!depositTargets.TryGetValue(d.Tile,out var target) || target.Node.Position!=center ||
                    !ReferenceEquals(target.Node.Mesh,packed.Item1) || !ReferenceEquals(target.Pick,packed.Item3))
                    return false;
                visible++;
            }
            // The stock fixture always has these deposits; optional P0 art
            // may occupy all of them (archive verification still ran).
            if(visible==0 && !region.PreviewDeposits.Any(d=>d.ResourceId==id && optionalDepositModels.ContainsKey(d.Tile)))
                return false;
            GD.Print($"TOWER_ADDITIONAL_DEPOSIT_RELIEF_OK {id} visible={visible} footprint=one_cell");
        }
        return Session.Fingerprint()==prior;
    }

    internal bool VerifyBundledDepositReuse()
    {
        var loaded=bundledDepositKinds.Where(k=>HasDepositPack(k.Stem) &&
            localDepositArt.TryGetValue(k.Id,out var candidate) && candidate.HasValue &&
            shippedDepositArt.TryGetValue(k.Stem,out var shipped) && ReferenceEquals(candidate.Value.Mesh,shipped.Mesh)).ToArray();
        if(loaded.Length==0)return true;
        // Build the same real view as a settlement switch, using an isolated
        // synthetic session and retaining no extra map once this check ends.
        var clone=new SettlementView
        {
            Session=new SettlementSession(expandedWorld:true,riverFrontier:true,riverBends:true)
        };
        var prior=Session.Fingerprint();
        var t=Stopwatch.StartNew();
        AddChild(clone);
        t.Stop();
        try
        {
            if(!clone.IsReady)return false;
            int shared=0;
            foreach(var kind in loaded)
            {
                var original=localDepositArt[kind.Id]!.Value;
                if(!clone.localDepositArt.TryGetValue(kind.Id,out var maybe) || maybe is not { } other)
                    return false;
                if(ReferenceEquals(original.Mesh,other.Mesh) && ReferenceEquals(original.Material,other.Material) &&
                    ReferenceEquals(original.Pick,other.Pick))shared++;
            }
            foreach(var (tile,entry) in depositTargets)
                if(clone.depositTargets.TryGetValue(tile,out var cloned) && ReferenceEquals(entry.Node,cloned.Node))
                    return false;
            GD.Print($"TOWER_DEPOSIT_REOPEN_QA shared={shared}/{loaded.Length} elapsed_ms={t.Elapsed.TotalMilliseconds:F2}");
            return shared==loaded.Length && Session.Fingerprint()==prior;
        }
        finally
        {
            RemoveChild(clone);clone.QueueFree();
            camera.MakeCurrent();
        }
    }
}
