using System.Linq;
using Godot;
using Tower.Core;

namespace Tower.Game;

internal enum OilProductionState
{
    Idle, Working, NoStorage, OilFull, MissingInputs, OutputFull, StartingReserve,
    Paused, OrderComplete, TargetReached, NoFuel
}

internal static class OilProductionStatus
{
    internal const string Pump = "oil-pump";
    internal const string BeamNode = "OilPumpBeamPivot";

    internal static bool Applies(string typeId) =>
        typeId is Pump or SettlementManufacturing.RefineryId or ExtractionDefinition.OilGeneratorId;

    internal static OilProductionState Read(SettlementSession session, ExtractionBuilding facility)
    {
        var currentWork = session.WorkedOilProcessLastSecond(facility.Id)
            ? OilProductionState.Working : OilProductionState.Idle;
        if (facility.TypeId == Pump)
        {
            var oil = session.Inventory.Get("oil");
            if (oil.Capacity == 0) return OilProductionState.NoStorage;
            return oil.Quantity >= oil.Capacity!.Value ? OilProductionState.OilFull : currentWork;
        }
        if (facility.TypeId == SettlementManufacturing.RefineryId)
            return session.CheckManufacturing(facility.Id) switch
            {
                ManufacturingStatus.MissingInputs => OilProductionState.MissingInputs,
                ManufacturingStatus.OutputFull => OilProductionState.OutputFull,
                ManufacturingStatus.StartingAccess => OilProductionState.StartingReserve,
                ManufacturingStatus.Paused => OilProductionState.Paused,
                ManufacturingStatus.OrderComplete => OilProductionState.OrderComplete,
                ManufacturingStatus.TargetReached => OilProductionState.TargetReached,
                _ => currentWork
            };

        var tick = session.LastPowerTick;
        var dispatch = tick?.Generators.FirstOrDefault(row => row.FacilityId == facility.Id);
        if (dispatch?.Generated > 0) return OilProductionState.Working;
        if (tick?.Delivery.Shortage == true && dispatch?.AffordableAtTurn == 0)
            return OilProductionState.NoFuel;
        return OilProductionState.Idle;
    }

    internal static Node3D? FindBeam(Node3D root)
    {
        var matches = root.FindChildren(BeamNode, "Node3D", true, false);
        if (matches.Count != 1 || matches[0] is not Node3D pivot || !pivot.Transform.IsFinite()) return null;
        var meshes = root.FindChildren("*", "MeshInstance3D", true, false);
        return meshes.Any(pivot.IsAncestorOf) && meshes.Any(mesh => !pivot.IsAncestorOf(mesh)) ? pivot : null;
    }
}

internal sealed class OilProductionIndicator
{
    private readonly Label3D lamp;
    private readonly Node3D? beam;
    private readonly Basis rest;
    private double seconds;
    internal OilProductionState State { get; private set; }
    internal Basis? BeamPose => beam?.Basis;

    internal OilProductionIndicator(Node3D root, Node3D? beam)
    {
        this.beam = beam;
        rest = beam?.Basis ?? Basis.Identity;
        lamp = new Label3D
        {
            Name = "Oil production indicator",
            Position = new Vector3(.41f, .26f, .41f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            PixelSize = .0075f,
            FontSize = 32,
            OutlineSize = 7,
            OutlineModulate = new Color("#182831")
        };
        root.AddChild(lamp);
        Set(OilProductionState.Idle);
    }

    internal void Set(OilProductionState state)
    {
        if (State == state && lamp.Text.Length != 0) return;
        State = state;
        (lamp.Text, lamp.Modulate) = state switch
        {
            OilProductionState.Working => ("●", new Color("#a1f0bd")),
            OilProductionState.Idle or OilProductionState.Paused or OilProductionState.OrderComplete
                or OilProductionState.TargetReached => ("○", new Color("#c3d1d6")),
            _ => ("◆", new Color("#ffd18a"))
        };
        if (state != OilProductionState.Working && seconds != 0)
        {
            seconds = 0;
            if (beam != null) beam.Basis = rest;
        }
    }

    internal void Animate(double delta)
    {
        if (beam == null || State != OilProductionState.Working) return;
        seconds += delta;
        float weight = (float)System.Math.Min(1, seconds * 4);
        float angle = Mathf.Sin((float)(seconds * 3.4 % Mathf.Tau)) * Mathf.DegToRad(10) * weight;
        beam.Basis = rest * new Basis(Vector3.Right, angle);
    }
}
