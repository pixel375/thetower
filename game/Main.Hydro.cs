using Godot;
using Tower.Core;
using System;

namespace Tower.Game;

public partial class Main
{
    private Action CreateHydroControls(VBoxContainer column,Func<SettlementView> current,Action persist)
    {
        var row=new VBoxContainer {Visible=false};
        column.AddChild(row);
        var details=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart};
        row.AddChild(details);
        var apply=new Button();
        row.AddChild(apply);
        var confirm=new ConfirmationDialog();
        AddChild(confirm);
        SettlementTile? pendingTile=null,pendingAnchor=null;
        bool pendingRemoval=false;

        string CurrentReason(BuildResult reason)=>reason switch
        {
            BuildResult.HeadquartersUnlock=>string.Format(Tr("settlement.build_unlock"),SettlementHydro.MinimumHeadquartersLevel),
            BuildResult.HeadquartersLimit=>Tr("settlement.build_hq_limit"),
            BuildResult.InsufficientMaterials=>Tr("settlement.build_unaffordable"),
            BuildResult.StartingAccess=>Tr("settlement.reserve_start"),
            BuildResult.Occupied=>Tr("settlement.occupied"),
            BuildResult.ExpeditionInProgress=>Tr("settlement.build_invalid"),
            BuildResult.Allowed=>string.Empty,
            _=>Tr("settlement.hydro_site_invalid")
        };
        void Refresh()
        {
            var world=current();
            row.Visible=world.IsHydroContext();
            if(!row.Visible || world.SelectedTile is not SettlementTile tile)
            {
                if(confirm.Visible)confirm.Hide();
                pendingTile=null;pendingAnchor=null;
                return;
            }
            var existing=world.Session.HydroAt(tile);
            apply.Text=existing.HasValue?Tr("settlement.hydro_remove"):Tr("settlement.hydro_build");
            if(existing.HasValue)
            {
                details.Text=string.Format(Tr("settlement.hydro_active"),SettlementHydro.Capacity);
                apply.Disabled=world.Session.ManagementLocked;
            }
            else
            {
                var result=world.Session.CheckHydro(tile);
                string reason=CurrentReason(result);
                apply.Disabled=result!=BuildResult.Allowed;
                details.Text=Tr("settlement.hydro_cost")+(reason.Length==0?"":"\n"+reason);
            }
        }
        apply.Pressed+=()=>
        {
            var world=current();
            if(!world.IsHydroContext() || world.SelectedTile is not SettlementTile tile)return;
            pendingTile=tile;pendingAnchor=world.Session.HydroAt(tile);pendingRemoval=pendingAnchor.HasValue;
            if(!pendingRemoval && world.Session.CheckHydro(tile)!=BuildResult.Allowed)return;
            confirm.Title=pendingRemoval?Tr("settlement.hydro_remove"):Tr("settlement.hydro_build");
            confirm.DialogText=pendingRemoval?Tr("settlement.hydro_remove_confirm"):Tr("settlement.hydro_cost");
            confirm.PopupCentered();
        };
        confirm.Confirmed+=()=>
        {
            var world=current();
            if(pendingTile is SettlementTile tile && world.SelectedTile==tile)
            {
                bool changed=pendingRemoval && pendingAnchor is SettlementTile anchor?world.RemoveSelectedHydro(anchor):
                    !pendingRemoval && world.BuildSelectedHydro(tile)==BuildResult.Allowed;
                if(changed)persist();
            }
            pendingTile=null;pendingAnchor=null;Refresh();
        };
        return Refresh;
    }
}
