using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    internal int CheckExportedDeposits(List<string> missing)
    {
        int loaded=0;
        foreach(var (id,stem) in new[]{("iron","Iron"),("coal","Coal"),("oil","Oil"),("stone","Stone")})
        {
            // Verify the actual scene used the decoded shipped mesh rather than
            // an optional Downloads ZIP or a procedural deposit fallback.
            if(!shippedDepositArt.TryGetValue(stem,out var shipped) ||
                !localDepositArt.TryGetValue(id,out var current) ||
                current is not { } art || !ReferenceEquals(art.Mesh,shipped.Mesh))
                missing.Add("deposits/"+id);
            else loaded++;
        }
        return loaded;
    }

    internal bool VerifyBundledDepositReuse()
    {
        if(LoadedDepositArtKindCount!=4)return true;
        foreach(string stem in new[]{"Iron","Coal","Oil","Stone"})
            if(!FileAccess.FileExists($"res://art/packs/{stem}.towerpack"))return true;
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
            if(!clone.IsReady || clone.LoadedDepositArtKindCount!=4) return false;
            int shared=0;
            foreach(var (id,art) in localDepositArt)
            {
                if(art is not { } original || !clone.localDepositArt.TryGetValue(id,out var maybe) ||
                    maybe is not { } other) return false;
                if(ReferenceEquals(original.Mesh,other.Mesh) && ReferenceEquals(original.Material,other.Material) &&
                    ReferenceEquals(original.Pick,other.Pick))shared++;
            }
            foreach(var (tile,entry) in depositTargets)
                if(clone.depositTargets.TryGetValue(tile,out var cloned) && ReferenceEquals(entry.Node,cloned.Node))
                    return false;
            GD.Print($"TOWER_DEPOSIT_REOPEN_QA shared={shared}/4 elapsed_ms={t.Elapsed.TotalMilliseconds:F2}");
            return shared==4 && Session.Fingerprint()==prior;
        }
        finally
        {
            RemoveChild(clone);clone.QueueFree();
            camera.MakeCurrent();
        }
    }
}
