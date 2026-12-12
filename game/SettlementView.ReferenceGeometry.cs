using Godot;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private readonly Dictionary<(Vector3 Size,float Bevel),ArrayMesh> referenceBevelMeshes=new();

    // Real 3-D geometry: a faceted chamfer catches light at normal play distance.
    private MeshInstance3D ReferenceChamfer(Node3D parent,Vector3 center,Vector3 size,float bevel,Color tint)
    {
        if(!referenceBevelMeshes.TryGetValue((size,bevel),out var mesh))
        {
            var h=size*.5f;
            float b=Mathf.Min(bevel,Mathf.Min(h.X,Mathf.Min(h.Y,h.Z))*.49f);
            var ring = new Vector3[4,8];
            for(int i=0;i<4;i++)
            {
                float y=i switch {0=>-h.Y,1=>-h.Y+b,2=>h.Y-b,_=>h.Y};
                float x=i==0||i==3?h.X-b*.65f:h.X;
                float z=i==0||i==3?h.Z-b*.65f:h.Z;
                var v=new Vector2[]{new(-x+b,-z),new(x-b,-z),new(x,-z+b),new(x,z-b),
                    new(x-b,z),new(-x+b,z),new(-x,z-b),new(-x,-z+b)};
                for(int k=0;k<8;k++)ring[i,k]=new(v[k].X,y,v[k].Y);
            }
            using var t=new SurfaceTool();
            t.Begin(Mesh.PrimitiveType.Triangles);t.SetSmoothGroup(uint.MaxValue);
            void Face(Vector3 a,Vector3 b,Vector3 c){t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);}
            for(int i=0;i<3;i++)for(int k=0;k<8;k++)
            {
                int l=(k+1)%8;
                Face(ring[i,k],ring[i,l],ring[i+1,l]);
                Face(ring[i,k],ring[i+1,l],ring[i+1,k]);
            }
            for(int k=0;k<8;k++)
            {
                int l=(k+1)%8;
                Face(new(0,-h.Y,0),ring[0,l],ring[0,k]);
                Face(new(0,h.Y,0),ring[3,k],ring[3,l]);
            }
            t.GenerateNormals();mesh=t.Commit();
            referenceBevelMeshes.Add((size,bevel),mesh);
        }
        var instance=new MeshInstance3D{Position=center,Mesh=mesh,MaterialOverride=Material(tint)};
        parent.AddChild(instance);return instance;
    }

    private readonly Dictionary<Color,ShaderMaterial> riverStoneMaterials=new();

    private MeshInstance3D RiverStone(Node3D parent,Vector3 center,Vector3 size,float bevel,Color tint)
    {
        var instance=ReferenceChamfer(parent,center,size,bevel,tint);
        if(!riverStoneMaterials.TryGetValue(tint,out var material))
        {
            material=new ShaderMaterial {Shader=GD.Load<Shader>("res://art/settlement-river-masonry.gdshader")};
            material.SetShaderParameter("stone_tint",tint);
            riverStoneMaterials.Add(tint,material);
        }
        instance.MaterialOverride=material;
        return instance;
    }

    private void ReferenceRivet(Node3D parent,Vector3 center,float radius,Color color)
    {
        var m=new MeshInstance3D{Position=center,RotationDegrees=new(0,0,90),
            Mesh=new CylinderMesh{Height=.026f,TopRadius=radius*.86f,BottomRadius=radius,
                RadialSegments=10,Rings=1},MaterialOverride=Material(color)};
        parent.AddChild(m);
    }
}
