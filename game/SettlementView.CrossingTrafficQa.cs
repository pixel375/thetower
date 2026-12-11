using Godot;
using Tower.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tower.Game;

public partial class SettlementView
{
    private static IEnumerable<SettlementTile> TrafficNeighbors(SettlementTile t)=>Enumerable.Range(0,4).Select(edge=>RoadNeighbor(t,edge));

    internal static (SettlementSession Session,SettlementTile Anchor,SettlementTile Cut) CrossingTrafficFixture(bool bends)
    {
        var (session,anchor)=BridgeInspectionFixture(bends);
        var landing=SettlementSession.BridgeFootprint(anchor).Last();
        var starts=TrafficNeighbors(landing).Where(t=>session.CheckRoad(t)==BuildResult.Allowed &&
            OptionalTransport.CanTraverse(session.Region,landing,t)).ToArray();
        var queue=new Queue<SettlementTile>(starts);
        var visited=starts.ToDictionary(x=>x,x=>x);
        while(queue.TryDequeue(out var cell))
        {
            if(TrafficNeighbors(cell).Any(neighbor=>session.Region.ManagementBuildingAt(neighbor)=="hq"))
            {
                var cut=cell;
                for(;;)
                {
                    if(session.TryBuildRoad(cell)!=BuildResult.Allowed)
                        throw new InvalidOperationException("Could not build paid approach fixture.");
                    var next=visited[cell];
                    if(next==cell)return (session,anchor,cut);
                    cell=next;
                }
            }
            foreach(var next in TrafficNeighbors(cell))
            {
                if(visited.ContainsKey(next)||session.CheckRoad(next)!=BuildResult.Allowed)continue;
                visited.Add(next,cell);queue.Enqueue(next);
            }
        }
        throw new InvalidOperationException("No clear route from HQ to the paid crossing.");
    }

    internal static bool VerifyCrossingTraffic(Node parent,bool bends)
    {
        var (session,anchor,cut)=CrossingTrafficFixture(bends);
        var oldCamera=parent.GetViewport().GetCamera3D();
        var view=new SettlementView{Session=session};
        parent.AddChild(view);
        view.SetProcess(false);
        try
        {
            var given=session.Fingerprint();
            var north=SettlementSession.BridgeFootprint(anchor).First();
            var south=SettlementSession.BridgeFootprint(anchor).Last();
            var tracks=new Dictionary<Node3D,HashSet<SettlementTile>>();
            bool rampPitch=false,flatDeck=false,forward=false,backward=false;
            for(int frame=0;frame<=120;frame++)
            {
                view.UpdateRoadVehicles(.25);
                foreach(var car in view.roadVehicles)
                {
                    var pos=car.Node.Position;
                    if(Mathf.Abs(pos.X-anchor.X-.5f)>.001f)continue;
                    var tile=new SettlementTile(anchor.X,Mathf.FloorToInt(pos.Z));
                    if(!session.HasBridge(tile))continue;
                    if(!tracks.TryGetValue(car.Node,out var seen))tracks.Add(car.Node,seen=new());
                    seen.Add(tile);
                    if(Mathf.Abs(pos.Y-(BridgeSurfaceY(anchor,pos.Z)+.003f))>.001f)return false;
                    if(tile==north || tile==south)rampPitch|=Mathf.Abs(car.Node.Rotation.X)>.20f;
                    else if(pos.Z>anchor.Z+.3f && pos.Z<anchor.Z+SettlementSession.BridgeDeckWidth-.3f)
                        flatDeck|=Mathf.Abs(car.Node.Rotation.X)<.0001f;
                    forward|=car.Node.Basis.Z.Z>.6f;
                    backward|=car.Node.Basis.Z.Z<-.6f;
                }
            }
            var cells=tracks.Values.OrderByDescending(track=>track.Count).FirstOrDefault()??new();
            if(cells.Count!=6 || !cells.Contains(north) || !cells.Contains(south) || !flatDeck || !rampPitch ||
                !forward || !backward || view.RenderedRoadVehicles>MaxRoadVehicles || session.Fingerprint()!=given)
            {
                GD.PushError($"Bridge traffic doesn't finish the crossing or follow its slope: bend={bends} cells={cells.Count} pitched={rampPitch}.");
                return false;
            }
            view.InspectTile(cut);
            if(!view.RemoveSelectedRoad(cut) || view.RenderedRoadVehicles!=0)return false;
            GD.Print($"TOWER_FULL_BRIDGE_TRAFFIC_OK bend={bends} span={cells.Count} pitch=true disconnection=true bounds=true save_unchanged=true");
            return true;
        }
        finally
        {
            parent.RemoveChild(view);view.QueueFree();oldCamera?.MakeCurrent();
        }
    }
}
