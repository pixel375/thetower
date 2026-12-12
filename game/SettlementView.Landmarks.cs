using System.Collections.Generic;
using Godot;

namespace Tower.Game;

public partial class SettlementView
{
    private readonly Dictionary<string,Node3D> authoredLandmarks=new();
    private readonly Dictionary<string,string> landmarkSources=new();

    internal string? HeadquartersArtPack=>authoredLandmarks.ContainsKey("hq")
        ?SettlementModelArt.PackName(SettlementModelArt.HeadquartersId(HeadquartersArtTier)):null;
    internal int AuthoredLandmarkCount=>authoredLandmarks.Count;
    internal string LandmarkSource(string id)=>landmarkSources.GetValueOrDefault(id,"fallback");
}
