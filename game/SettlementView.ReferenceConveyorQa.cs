using Godot;
using System;

namespace Tower.Game;

public partial class SettlementView
{
    // QA display only; no items, placement, connectivity or production rules.
    // Amber drive caps belong at the ends; neighboring one-cell pieces
    // share the same rail ends and tread phase instead of duplicating motors.
    internal Action<float> BuildReferenceConveyorQa(Vector3 start,int count)
    {
        var root=new Node3D{Name="Conveyor art fixture",Position=start};
        AddChild(root);
        var steel=new Color("#4b5673");
        var outer=new Color("#65708b");
        var amber=new Color("#d08124");
        var baseGray=new Color("#77717e");
        var tread=new Color("#433f4c");
        var treadLight=new Color("#514b58");
        var fastener=new Color("#b0a4ad");
        const float zOffset=.0f,pitch=.20f;
        for(int i=0;i<count;i++)foreach(float side in new[]{-.326f,.326f})
        {
            ReferenceChamfer(root,new(side,.067f,i+.5f),new(.13f,.121f,.998f),.024f,steel);
            ReferenceChamfer(root,new(side,.208f,i+.5f),new(.117f,.115f,.999f),.023f,outer);
            ReferenceChamfer(root,new(side,.135f,i+.50f),new(.103f,.049f,.72f),.014f,amber);
        }
        for(int i=0;i<=count;i++)foreach(float side in new[]{-.326f,.326f})
        {
            float z=Math.Clamp(i,.09f,count-.09f);
            ReferenceChamfer(root,new(side,.042f,z),new(.23f,.080f,.178f),.019f,baseGray);
            bool end=i==0||i==count;
            ReferenceChamfer(root,new(side,.164f,z),new(.163f,end?.215f:.175f,.162f),
                .038f,end?amber:outer);
            ReferenceRivet(root,new(side+Mathf.Sign(side)*.082f,.172f,z),.033f,fastener);
        }
        foreach(float z in new[]{.092f,count-.092f})
        {
            var roller=new MeshInstance3D{Position=new(0,.187f,z),RotationDegrees=new(0,0,90),
                Mesh=new CylinderMesh{TopRadius=.077f,BottomRadius=.077f,Height=.544f,
                    RadialSegments=16,Rings=1},MaterialOverride=Material(tread)};
            root.AddChild(roller);
        }
        Box(new(0,.109f,count*.5f),new(.542f,.07f,count-.2f),tread,root);
        var slats=new MeshInstance3D[count*5];
        for(int i=0;i<slats.Length;i++)
            slats[i]=ReferenceChamfer(root,new(0,.204f,.1f),new(.542f,.054f,.172f),
                .013f,i%4==0?treadLight:tread);
        return (elapsed)=>{
            float offset=Mathf.PosMod(elapsed*.48f,pitch);
            for(int i=0;i<slats.Length;i++)
            {
                float raw=i*pitch+offset+zOffset;
                float a=Mathf.Max(.16f,raw-.086f),b=Mathf.Min(count-.16f,raw+.086f);
                slats[i].Visible=b-a>.001f;
                if(slats[i].Visible)
                {
                    slats[i].Scale=new(1,1,(b-a)/.172f);
                    slats[i].Position=new(0,.204f,(a+b)*.5f);
                }
            }
        };
    }
}
