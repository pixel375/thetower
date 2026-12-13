using System.Linq;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal enum FacilityActivityState
{
    Idle, Working, NoStorage, OilFull, StorageFull, MissingInputs, OutputFull, StartingReserve,
    Paused, OrderComplete, TargetReached, NoFuel
}

internal static class FacilityActivity
{
    internal const string Pump = "oil-pump";
    internal const string BeamNode = "OilPumpBeamPivot";

    internal static bool Applies(string typeId) =>
        SettlementSession.TracksExtractionActivity(typeId) ||
        typeId is SettlementManufacturing.RefineryId or ExtractionDefinition.OilGeneratorId;

    internal static FacilityActivityState Read(SettlementSession session, ExtractionBuilding facility)
    {
        var currentWork = session.WorkedProductionLastSecond(facility.Id)
            ? FacilityActivityState.Working : FacilityActivityState.Idle;
        if (SettlementSession.TracksExtractionActivity(facility.TypeId))
        {
            var stock = session.Inventory.Get(SettlementSession.Definition(facility.TypeId).ResourceId);
            if (stock.Capacity == 0) return FacilityActivityState.NoStorage;
            if (stock.Quantity >= stock.Capacity!.Value)
                return facility.TypeId == Pump ? FacilityActivityState.OilFull : FacilityActivityState.StorageFull;
            return currentWork;
        }
        if (facility.TypeId == SettlementManufacturing.RefineryId)
            return session.CheckManufacturing(facility.Id) switch
            {
                ManufacturingStatus.MissingInputs => FacilityActivityState.MissingInputs,
                ManufacturingStatus.OutputFull => FacilityActivityState.OutputFull,
                ManufacturingStatus.StartingAccess => FacilityActivityState.StartingReserve,
                ManufacturingStatus.Paused => FacilityActivityState.Paused,
                ManufacturingStatus.OrderComplete => FacilityActivityState.OrderComplete,
                ManufacturingStatus.TargetReached => FacilityActivityState.TargetReached,
                _ => currentWork
            };

        var tick = session.LastPowerTick;
        var dispatch = tick?.Generators.FirstOrDefault(row => row.FacilityId == facility.Id);
        if (dispatch?.Generated > 0) return FacilityActivityState.Working;
        if (tick?.Delivery.Shortage == true && dispatch?.AffordableAtTurn == 0)
            return FacilityActivityState.NoFuel;
        return FacilityActivityState.Idle;
    }

    internal static Node3D? FindBeam(Node3D root)
    {
        var matches = root.FindChildren(BeamNode, "Node3D", true, false);
        if (matches.Count != 1 || matches[0] is not Node3D pivot || !pivot.Transform.IsFinite()) return null;
        var meshes = root.FindChildren("*", "MeshInstance3D", true, false);
        return meshes.Any(pivot.IsAncestorOf) && meshes.Any(mesh => !pivot.IsAncestorOf(mesh)) ? pivot : null;
    }
}

internal sealed class FacilityActivityIndicator
{
    private readonly Label3D lamp;
    private readonly Node3D? beam;
    private readonly Basis rest;
    private double seconds;
    internal FacilityActivityState State { get; private set; }
    internal Basis? BeamPose => beam?.Basis;

    internal FacilityActivityIndicator(Node3D root, Node3D? beam)
    {
        this.beam = beam;
        rest = beam?.Basis ?? Basis.Identity;
        lamp = new Label3D
        {
            Name = "Production indicator",
            Position = new Vector3(.41f, .26f, .41f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            PixelSize = .0075f,
            FontSize = 32,
            OutlineSize = 7,
            OutlineModulate = new Color("#182831")
        };
        root.AddChild(lamp);
        Set(FacilityActivityState.Idle);
    }

    internal void Set(FacilityActivityState state)
    {
        if (State == state && lamp.Text.Length != 0) return;
        State = state;
        (lamp.Text, lamp.Modulate) = state switch
        {
            FacilityActivityState.Working => ("●", new Color("#a1f0bd")),
            FacilityActivityState.Idle or FacilityActivityState.Paused or FacilityActivityState.OrderComplete
                or FacilityActivityState.TargetReached => ("○", new Color("#c3d1d6")),
            _ => ("◆", new Color("#ffd18a"))
        };
        if (state != FacilityActivityState.Working && seconds != 0)
        {
            seconds = 0;
            if (beam != null) beam.Basis = rest;
        }
    }

    internal void Animate(double delta)
    {
        if (beam == null || State != FacilityActivityState.Working) return;
        seconds += delta;
        float weight = (float)System.Math.Min(1, seconds * 4);
        float angle = Mathf.Sin((float)(seconds * 3.4 % Mathf.Tau)) * Mathf.DegToRad(10) * weight;
        beam.Basis = rest * new Basis(Vector3.Right, angle);
    }
}
