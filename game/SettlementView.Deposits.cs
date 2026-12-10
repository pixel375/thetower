using Godot;
using System.Collections.Generic;

namespace Tower.Game;

public partial class SettlementView
{
    private static readonly string[] DepositFallbackIds={"wood","stone","copper","iron","coal","oil"};
    private readonly Dictionary<string,ArrayMesh> depositFallbackMeshes=new();
    private StandardMaterial3D? depositMatte,depositGloss;

    private MeshInstance3D DrawDepositFallback(string resource,Vector3 tileCenter)
    {
        depositMatte??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.91f};
        depositGloss??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.32f};
        var node=new MeshInstance3D{
            Mesh=GetDepositFallbackMesh(resource),
            MaterialOverride=resource=="oil"?depositGloss:depositMatte,
            Position=tileCenter
        };
        AddChild(node);
        return node;
    }

    private ArrayMesh GetDepositFallbackMesh(string id)
    {
        if(depositFallbackMeshes.TryGetValue(id,out var existing))return existing;
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            // SurfaceTool winds clockwise; duplicate face vertices for crisp facets.
            var normal=(c-a).Cross(b-a).Normalized();
            if(normal.LengthSquared()<.5f)return;
            foreach(var v in new[]{a,b,c})
            {tool.SetNormal(normal);tool.SetColor(color);tool.AddVertex(v);}
        }
        void Ring(float x,float z,float width,float depth,float yaw,int seed,int count,
            (float Y,float Radius,string Tone)[] levels,bool fractured=false)
        {
            Vector3 V(int side,(float Y,float Radius,string Tone) level)
            {
                float angle=Mathf.Tau*side/count;
                float squash=1f+.058f*Mathf.Sin(angle*3f+seed)+.028f*Mathf.Cos(angle*2f-seed);
                float u=Mathf.Cos(angle)*width*level.Radius*squash;
                float v=Mathf.Sin(angle)*depth*level.Radius*squash;
                if(fractured)
                {
                    u *= 1f+.12f*Mathf.Cos(angle*3f+level.Y*6f+seed);
                    v *= 1f+.10f*Mathf.Sin(angle*4f-level.Y*8f+seed*.3f);
                }
                float relief=fractured && level.Y>.04f?.023f*Mathf.Cos(angle*2f+seed)
                    +.018f*Mathf.Sin(angle+level.Y*4f):0f;
                return new Vector3(x+u*Mathf.Cos(yaw)-v*Mathf.Sin(yaw),level.Y+relief,z+u*Mathf.Sin(yaw)+v*Mathf.Cos(yaw));
            }
            for(int ring=0;ring<levels.Length-1;ring++)
                for(int side=0;side<count;side++)
                {
                    int next=(side+1)%count;
                    var lower=levels[ring];var upper=levels[ring+1];
                    var tone=new Color(lower.Tone).Lerp(new Color("#383b35"),.17f*(.5f+.5f*Mathf.Sin(side*2.31f+seed)));
                    Triangle(V(side,lower),V(next,lower),V(next,upper),tone);
                    Triangle(V(side,lower),V(next,upper),V(side,upper),fractured?tone.Lightened(.085f):tone);
                }
            var top=levels[^1];
            for(int side=0;side<count;side++)
                Triangle(new Vector3(x,top.Y,z),V(side,top),V((side+1)%count,top),
                    fractured?new Color(top.Tone).Darkened(.13f*(.5f+.5f*Mathf.Sin(side*2.6f+seed))):new Color(top.Tone));
        }
        void Boulder(float x,float z,float w,float d,float h,float yaw,int seed,string flank,string face,string cap)
            =>Ring(x,z,w,d,yaw,seed,7,new[]{(.003f,.62f,flank),(.16f*h,1f,flank),(.69f*h,.86f,face),(h,.41f,cap)});
        void Strata(float x,float z,float w,float d,float h,float yaw,int seed,string flank,string seam,string cap)
            =>Ring(x,z,w,d,yaw,seed,7,new[]{(.003f,.69f,flank),(.19f*h,1f,flank),(.46f*h,.93f,seam),
                (.66f*h,.86f,flank),(.84f*h,.66f,cap),(h,.37f,cap)});
        void Cedar(float x,float z,float w,float h,int seed)
        {
            Ring(x,z,.036f,.036f,.2f,seed,6,new[]{(.006f,1f,"#695440"),(.58f*h,.69f,"#80684e")});
            Ring(x,z,w,w,.16f*seed,seed,7,new[]{(.22f*h,.62f,"#293e37"),(.30f*h,1f,"#3d5647"),
                (.66f*h,.17f,"#5d7354")});
            Ring(x,z,w*.81f,w*.81f,.16f*seed+.19f,seed+3,7,new[]{(.43f*h,.54f,"#354c41"),
                (.50f*h,1f,"#49634e"),(.80f*h,.30f,"#617652"),(h,.065f,"#758460")});
        }
        switch(id)
        {
            case "wood":
                Ring(0,0,.39f,.35f,.1f,17,9,new[]{(.002f,.94f,"#585344"),(.02f,1f,"#6b674e"),(.038f,.80f,"#756c50")});
                Cedar(-.20f,.12f,.174f,.69f,3);Cedar(.149f,.025f,.187f,.94f,7);Cedar(-.047f,-.189f,.155f,.78f,5);
                break;
            case "stone":
                // StoneDeposit.png: broad violet-gray layered shelves with
                // a dark cut below each pale fractured cap, not a pebble pile.
                Ring(0,0,.421f,.355f,.14f,7,13,new[]{(.002f,.90f,"#72523e"),(.018f,1f,"#8a6349"),(.026f,.89f,"#997758")});
                void Slab(float x,float z,float w,float d,float h,float yaw,int seed)
                   =>Ring(x,z,w,d,yaw,seed,9,new[]{(.012f,.71f,"#45404a"),
                     (h*.19f,1f,"#514956"),(h*.61f,1f,"#635a65"),
                     (h*.70f,.96f,"#514a51"),(h*.86f,.97f,"#80767b"),
                     (h,.85f,"#948a8e")},fractured:true);
                Slab(-.057f,-.151f,.259f,.157f,.50f,-.16f,9);
                Slab(-.106f,.020f,.265f,.178f,.388f,-.16f,12);
                Slab(.128f,.129f,.222f,.165f,.268f,-.16f,20);
                Slab(.168f,-.099f,.159f,.131f,.317f,-.16f,5);
                foreach(var at in new Vector2[]{new(-.281f,.207f),new(.308f,.077f),new(.111f,.322f)})
                    for(int blade=0;blade<5;blade++)
                    {
                        float a=blade*Mathf.Tau/5f;
                        var root=new Vector3(at.X,.022f,at.Y);
                        var outwards=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        var side=new Vector3(-outwards.Z,0,outwards.X)*.010f;
                        var tip=root+outwards*.039f+Vector3.Up*(.056f+.014f*(blade%2));
                        var middle=root+outwards*.019f+Vector3.Up*.035f;
                        Triangle(root,middle+side,tip,new("#777544"));
                        Triangle(root,tip,middle-side,new("#9b914e"));
                    }
                Boulder(-.274f,.201f,.107f,.085f,.122f,-.22f,7,"#5b525a","#7c7079","#9b8b91");
                Boulder(.205f,.294f,.105f,.065f,.095f,.22f,11,"#554d55","#766871","#96888c");
                break;
            case "copper":
                Strata(-.087f,.071f,.27f,.147f,.32f,-.53f,9,"#665747","#ad6f4d","#8e7b66");
                Strata(.165f,-.119f,.178f,.135f,.22f,-.52f,3,"#73604e","#b47a53","#a08a6b");
                Boulder(-.06f,.278f,.09f,.074f,.104f,.3f,5,"#725a49","#a06144","#b57e54");
                break;
            case "iron":
                Strata(-.143f,-.025f,.185f,.17f,.47f,-.03f,7,"#555950","#8c5849","#747970");
                Strata(.110f,-.089f,.164f,.181f,.56f,.19f,13,"#565c56","#9a6651","#868983");
                Strata(.069f,.19f,.165f,.143f,.34f,.27f,4,"#565b52","#805044","#757b70");
                break;
            case "coal":
                Strata(-.062f,-.023f,.313f,.172f,.27f,.32f,13,"#555b56","#292e30","#828680");
                Strata(.112f,.14f,.24f,.137f,.18f,.28f,9,"#505451","#262c30","#727770");
                Boulder(-.255f,.158f,.104f,.088f,.113f,-.12f,3,"#333a3b","#44494a","#59605c");
                break;
            case "oil":
                Ring(0,0,.40f,.316f,.26f,22,12,new[]{(.004f,.84f,"#5e5848"),(.022f,1f,"#746953"),
                    (.053f,.94f,"#4c443c"),(.057f,.82f,"#302b29")});
                Ring(0,0,.333f,.258f,.26f,22,12,new[]{(.058f,.98f,"#262629"),(.062f,1f,"#1e2022")});
                Ring(-.067f,-.047f,.148f,.021f,.29f,9,9,new[]{(.063f,.91f,"#303133"),(.064f,1f,"#464844")});
                Ring(.10f,.044f,.11f,.012f,.26f,7,7,new[]{(.063f,.91f,"#323434"),(.064f,1f,"#414444")});
                break;
            default:
                Boulder(0,0,.19f,.17f,.22f,.18f,7,"#696b61","#85877b","#a0a392");
                break;
        }
        var mesh=tool.Commit();
        depositFallbackMeshes.Add(id,mesh);
        return mesh;
    }

    internal bool VerifyDepositFallbackFit()
    {
        foreach(string id in DepositFallbackIds)
        {
            var model=GetDepositFallbackMesh(id);
            var extent=model.GetAabb();
            if(!extent.Position.IsFinite() || !extent.Size.IsFinite() || extent.Position.Y<0 || extent.End.Y>1.45f ||
                extent.Size.X<.47f || extent.Size.Z<.37f || extent.Size.Y<.02f)return false;
            var pts=model.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if(pts.Length<18)return false;
            foreach(var pt in pts)
                if(!pt.IsFinite() || pt.X*pt.X+pt.Z*pt.Z>.48f*.48f)return false;
        }
        return true;
    }
}
