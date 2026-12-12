using Godot;
using System.Collections.Generic;
using System.Linq;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private readonly Dictionary<SettlementTile,Node3D> optionalDepositModels=new();
    private static bool HasDepositPack(string stem)=>FileAccess.FileExists($"res://art/packs/{stem}.towerpack");
    internal static int PackagedDepositKindCount=>bundledDepositKinds.Count(kind=>
        HasDepositPack(kind.Stem) && ReadLocalDeposit(kind.Stem,bundledOnly:true)!=null);
    internal bool ComparingBundledDeposits {get;private set;}
    internal bool CanCompareBundledDeposits=>region.PreviewDeposits.Any(deposit=>
        optionalDepositModels.ContainsKey(deposit.Tile) &&
        DepositStem(deposit.ResourceId) is string stem && HasDepositPack(stem) &&
        ReadLocalDeposit(stem,bundledOnly:true)!=null);

    internal int VisibleBundledDepositKindCount
    {
        get
        {
            var visible=new HashSet<string>();
            foreach(var deposit in region.PreviewDeposits)
                if(DepositStem(deposit.ResourceId) is string stem &&
                    shippedDepositArt.TryGetValue(stem,out var shipped) &&
                    depositTargets.TryGetValue(deposit.Tile,out var target) &&
                    target.Node.Visible && ReferenceEquals(shipped.Mesh,target.Node.Mesh))
                    visible.Add(stem);
            return visible.Count;
        }
    }

    internal void SetBundledDepositComparison(bool enabled)
    {
        bool showing=false;
        foreach(var deposit in region.PreviewDeposits)
        {
            if(!optionalDepositModels.TryGetValue(deposit.Tile,out var original))continue;
            if(!depositTargets.TryGetValue(deposit.Tile,out var alternate))
            {
                if(!enabled || DepositStem(deposit.ResourceId) is not string stem || !HasDepositPack(stem))continue;
                var center=new Vector3(deposit.Tile.X+.5f,0,deposit.Tile.Z+.5f);
                if(TryLocalDepositArt(deposit.ResourceId,center,bundledOnly:true)==null)continue;
                alternate=depositTargets[deposit.Tile];
            }
            original.Visible=!enabled;
            alternate.Node.Visible=enabled;
            showing|=enabled;
        }
        ComparingBundledDeposits=showing;
    }

    internal bool VerifyDepositComparison(CheckButton toggle,Label status)
    {
        if(!CanCompareBundledDeposits)return !toggle.Visible && !ComparingBundledDeposits;
        string saved=Session.Fingerprint();
        var selected=SelectedTile;
        int before=VisibleBundledDepositKindCount;
        void Toggle(bool on)
        {
            toggle.SetPressedNoSignal(on);
            toggle.EmitSignal(BaseButton.SignalName.Toggled,on);
        }
        Toggle(true);
        int after=VisibleBundledDepositKindCount;
        var displayed=optionalDepositModels.Where(pair=>!pair.Value.Visible).Select(pair=>pair.Key).ToArray();
        bool valid=toggle.ButtonPressed && ComparingBundledDeposits && after>=before && displayed.Length>0 &&
            displayed.All(tile=>depositTargets.TryGetValue(tile,out var target) && target.Node.Visible) &&
            status.Text.Contains($"{after}/{PackagedDepositKindCount}");
        Toggle(false);
        valid&=!toggle.ButtonPressed && !ComparingBundledDeposits && VisibleBundledDepositKindCount==before &&
            displayed.All(tile=>optionalDepositModels[tile].Visible && !depositTargets[tile].Node.Visible);
        Toggle(true);
        valid&=displayed.All(tile=>depositTargets[tile].Node.Visible);
        Toggle(false);
        valid&=SelectedTile==selected && Session.Fingerprint()==saved;
        if(valid)GD.Print($"TOWER_DEPOSIT_COMPARE_OK before={before} showing={after} swaps={displayed.Length} save_unchanged=true");
        return valid;
    }
}
