using Godot;
using System.Collections.Generic;
using Tower.Core;

namespace Tower.Game;

public partial class SettlementView
{
    private const float DepositAlphaThreshold=.40f;
    private sealed record DepositHitMesh(Vector3[] Vertices,Vector2[] UV,int[] Indices,byte[]? Alpha,int Width,int Height)
    {
        internal bool Hit(Vector3 start,Vector3 segment,ref float limit)
        {
            bool accepted=false;
            for(int i=0;i<Indices.Length;i+=3)
            {
                int ia=Indices[i],ib=Indices[i+1],ic=Indices[i+2];
                var a=Vertices[ia];
                var edge1=Vertices[ib]-a;
                var edge2=Vertices[ic]-a;
                var cross=segment.Cross(edge2);
                float det=edge1.Dot(cross);
                // Reliefs are double-sided; the volume culls back faces.
                if(Alpha==null?det>=-.0000001f:Mathf.Abs(det)<.0000001f)continue;
                float inv=1/det;
                var delta=start-a;
                float u=inv*delta.Dot(cross);
                if(u<0||u>1)continue;
                var q=delta.Cross(edge1);
                float v=inv*segment.Dot(q);
                if(v<0||u+v>1)continue;
                float at=inv*edge2.Dot(q);
                if(at<0||at>=limit)continue;
                var uv=UV[ia]*(1-u-v)+UV[ib]*u+UV[ic]*v;
                if(Alpha!=null && !SolidAt(uv))continue;
                limit=at;accepted=true;
            }
            return accepted;
        }
        internal bool SolidAt(Vector2 uv)
        {
            // Match the cutout's linear filter and alpha threshold at base
            // level so transparent margins don't intercept adjacent ground.
            if(Alpha==null)return true;
            float x=Mathf.Clamp(uv.X*Width-.5f,0,Width-1);
            float y=Mathf.Clamp(uv.Y*Height-.5f,0,Height-1);
            int x0=(int)x,y0=(int)y,x1=System.Math.Min(x0+1,Width-1),y1=System.Math.Min(y0+1,Height-1);
            float a=Mathf.Lerp(Alpha[y0*Width+x0],Alpha[y0*Width+x1],x-x0);
            float b=Mathf.Lerp(Alpha[y1*Width+x0],Alpha[y1*Width+x1],x-x0);
            return Mathf.Lerp(a,b,y-y0)>=(255*DepositAlphaThreshold);
        }
    }

    private readonly Dictionary<SettlementTile,(MeshInstance3D Node,DepositHitMesh Pick)> depositTargets=new();

    private SettlementTile PickBundledDeposit(Vector3 top,Vector3 ground,SettlementTile current,ref float nearest,
        int minX,int maxX,int minZ,int maxZ)
    {
        if(depositTargets.Count==0)return current;
        var segment=ground-top;
        float total=segment.LengthSquared();
        if(total<=.0000001f)return current;
        float limit=Mathf.Sqrt(nearest/total);
        for(int z=minZ;z<=maxZ;z++)
        for(int x=minX;x<=maxX;x++)
        {
            var tile=new SettlementTile(x,z);
            if(!depositTargets.TryGetValue(tile,out var target)||!target.Node.Visible)continue;
            // Built-in relief transforms are translations only. Both the
            // mesh's AABB and all alpha-aware triangle tests use local space.
            var local=top-target.Node.GlobalPosition;
            if(!target.Node.Mesh.GetAabb().IntersectsSegment(local,local+segment) ||
                !target.Pick.Hit(local,segment,ref limit))continue;
            current=tile;
        }
        nearest=limit*limit*total;
        return current;
    }

    internal static bool VerifyTransparentDepositTarget()
    {
        // The front triangle is entirely clear and must not shadow the opaque
        // one behind it. An occluder before the opaque one wins over both.
        var mesh=new DepositHitMesh(
            new[]{new Vector3(-1,.7f,-1),new Vector3(1,.7f,-1),new Vector3(0,.7f,1),
                  new Vector3(-1,.3f,-1),new Vector3(1,.3f,-1),new Vector3(0,.3f,1)},
            new[]{new Vector2(.25f,.5f),new Vector2(.25f,.5f),new Vector2(.25f,.5f),
                  new Vector2(.75f,.5f),new Vector2(.75f,.5f),new Vector2(.75f,.5f)},
            new[]{0,1,2,3,4,5},new byte[]{0,255},2,1);
        var above=Vector3.Up;
        var down=Vector3.Down;
        float limit=1;
        if(!mesh.Hit(above,down,ref limit)||!Mathf.IsEqualApprox(limit,.7f))return false;
        limit=.5f;
        return !mesh.Hit(above,down,ref limit)&&Mathf.IsEqualApprox(limit,.5f);
    }
}
