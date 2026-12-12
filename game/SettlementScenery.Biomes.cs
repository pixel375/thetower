using Godot;
using Tower.Core;
using System.Collections.Generic;

namespace Tower.Game;

internal static partial class SettlementScenery
{
    private static readonly Dictionary<(TerritoryBiome Biome,int Form),ArrayMesh> biomePlants=new();

    internal static ArrayMesh? Vegetation(TerritoryBiome biome,int form)
    {
        if(biome==TerritoryBiome.Grassland)return LayeredTree(form);
        if(biome is not (TerritoryBiome.Woodland or TerritoryBiome.RockyUplands or TerritoryBiome.Frozen or TerritoryBiome.Arid))
            return null;
        var key=(biome,form);
        if(!biomePlants.TryGetValue(key,out var model))
        {
            model=BuildBiomePlant(biome,form);
            biomePlants.Add(key,model);
        }
        return model;
    }

    internal static Vector2 VegetationContact(TerritoryBiome biome)=>biome switch
    {
        TerritoryBiome.Woodland=>new(.50f,.44f),
        TerritoryBiome.RockyUplands=>new(.62f,.51f),
        TerritoryBiome.Frozen=>new(.47f,.42f),
        TerritoryBiome.Arid=>new(.57f,.52f),
        _=>new(.52f,.48f)
    };

    private static ArrayMesh BuildBiomePlant(TerritoryBiome biome,int form)
    {
        using var mesh=new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        float height=form switch {0=>1f,1=>.89f,_=>1.05f};
        float drift=form switch {0=>0,1=>-.028f,_=>.047f};
        Vector3 Shape(Vector3 p)=>new(p.X+drift*p.Y,p.Y*height,p.Z);
        var wood=new Color(biome==TerritoryBiome.Arid?"#795642":"#59463a");

        switch(biome)
        {
            case TerritoryBiome.Woodland:
                Stem(new(0,-.033f,0),new(.013f,.99f,-.02f),.085f,.027f);
                Roots(.15f);
                Fir(new(.012f,.39f,.005f),.307f,.33f,.89f,2,false);
                Fir(new(-.037f,.61f,.025f),.264f,.32f,.91f,8,false);
                Fir(new(.052f,.85f,-.047f),.206f,.33f,.90f,4,false);
                Fir(new(.004f,1.045f,-.034f),.146f,.39f,.90f,7,false);
                break;
            case TerritoryBiome.RockyUplands:
                // A rock-hugging juniper. Its flattened, sideways shelves
                // leave the fork readable against the upright outcrops.
                var elbow=new Vector3(-.075f,.28f,.012f);
                Stem(new(.031f,-.028f,0),elbow,.073f,.046f);
                Stem(elbow,new(-.24f,.50f,.027f),.047f,.020f);
                Stem(elbow,new(.099f,.66f,-.096f),.043f,.018f);
                Stem(new(.01f,.43f,-.03f),new(.217f,.46f,.085f),.034f,.014f);
                Roots(.18f);
                Cushion(new(-.167f,.50f,.035f),new(.218f,.110f,.151f),"#394e46","#7e9272",5);
                Cushion(new(.085f,.65f,-.086f),new(.213f,.123f,.161f),"#405950","#829675",9);
                Cushion(new(.190f,.44f,.093f),new(.157f,.098f,.128f),"#42594e","#748966",11);
                Cushion(new(.045f,.273f,.096f),new(.109f,.064f,.100f),"#3e5445","#849177",2);
                break;
            case TerritoryBiome.Frozen:
                // Wind-shaped spruce lacks the broad lowest tier of a
                // woodland fir. Uneven caps leave dark boughs exposed.
                Stem(new(-.035f,-.029f,0),new(.115f,1.04f,-.068f),.070f,.031f);
                Roots(.12f);
                Fir(new(.030f,.38f,.008f),.224f,.42f,.76f,7,true);
                Fir(new(.063f,.66f,-.018f),.192f,.39f,.73f,1,true);
                Fir(new(.094f,.91f,-.064f),.130f,.48f,.77f,11,true);
                break;
            case TerritoryBiome.Arid:
                // Low saltbrush around a visible open twig fan. The vertical
                // rise stays far below the other profiles.
                var basePoint=new Vector3(.01f,.09f,-.014f);
                Stem(new(.003f,-.027f,0),basePoint,.053f,.040f);
                Stem(basePoint,new(-.241f,.315f,.06f),.034f,.011f);
                Stem(basePoint,new(.114f,.44f,-.124f),.031f,.010f);
                Stem(basePoint,new(.217f,.266f,.111f),.027f,.009f);
                Stem(basePoint,new(-.04f,.332f,.162f),.022f,.008f);
                Cushion(new(-.201f,.325f,.052f),new(.160f,.094f,.135f),"#6d6848","#a2aa7a",4);
                Cushion(new(.105f,.438f,-.103f),new(.134f,.090f,.118f),"#655e47","#9da77e",9);
                Cushion(new(.205f,.278f,.094f),new(.139f,.082f,.117f),"#70684d","#a7a775",3);
                Cushion(new(-.033f,.329f,.157f),new(.119f,.078f,.097f),"#70644d","#b0a46e",13);
                break;
        }

        mesh.Index();
        return mesh.Commit();

        void Roots(float extent)
        {
            Stem(new(0,.096f,0),new(-extent,-.024f,extent*.29f),.047f,.012f);
            Stem(new(.018f,.083f,-.015f),new(extent*.71f,-.022f,extent*.65f),.039f,.011f);
        }

        void Stem(Vector3 start,Vector3 end,float root,float tip)
        {
            const int sides=7;
            start=Shape(start);end=Shape(end);
            var axis=(end-start).Normalized();
            var right=axis.Cross(Vector3.Forward).Normalized();
            var front=axis.Cross(right);
            Point Ring(int i,bool upper)
            {
                float angle=(i%sides)*Mathf.Tau/sides+.13f;
                var normal=right*Mathf.Cos(angle)+front*Mathf.Sin(angle);
                var tint=wood.Lightened(.10f+.24f*(.5f+.5f*Mathf.Sin(angle*2+form)));
                return new((upper?end:start)+normal*(upper?tip:root),normal,tint);
            }
            for(int i=0;i<sides;i++)
            {
                Triangle(mesh,Ring(i,false),Ring(i+1,false),Ring(i+1,true),1);
                Triangle(mesh,Ring(i,false),Ring(i+1,true),Ring(i,true),1);
            }
        }

        void Fir(Vector3 center,float width,float rise,float depth,int seed,bool snow)
        {
            const int sides=14;
            float phase=seed*.62f+form*.38f;
            float[] radii=[.37f,1f,.73f,.36f,.045f];
            float[] levels=[.05f,.19f,.43f,.73f,1f];
            var deep=new Color(snow?"#324c4b":"#2c4b38");
            var edge=new Color(snow?"#71958e":"#7c9860");
            var rime=new Color("#cfddd4");
            Point Ring(int step,int band)
            {
                int i=step%sides;
                float angle=i*Mathf.Tau/sides+phase;
                float spread=(i%2==0?1f:.82f)+.105f*Mathf.Sin(angle*3+seed);
                float r=width*radii[band]*spread;
                float scallop=band==1?(i%2==0?-.104f:.075f)*rise:0;
                float wind=snow?(.04f*levels[band]+.11f*r*Mathf.Cos(angle+phase)):0;
                var p=center+new Vector3(r*Mathf.Cos(angle)+wind,rise*levels[band]+scallop,r*depth*Mathf.Sin(angle));
                var normal=new Vector3(Mathf.Cos(angle),band==0?-.55f:band==1?.44f:.83f,
                    Mathf.Sin(angle)/depth).Normalized();
                var tint=deep.Lerp(edge,Mathf.Clamp(.13f+band*.15f+(i%2==0?.11f:0)+.13f*Mathf.Sin(angle+seed),0,1));
                if(snow && band>=2)
                {
                    float blanket=Mathf.Clamp(.72f+.26f*Mathf.Sin(angle*2+seed)+.08f*(band-2),0,1);
                    tint=tint.Lerp(rime,blanket);
                }
                return new(Shape(p),normal,tint);
            }
            var underside=new Point(Shape(center+new Vector3(0,rise*.07f,0)),Vector3.Down,deep);
            var peak=new Point(Shape(center+new Vector3(snow?.04f:0,rise*1.01f,0)),Vector3.Up,
                snow?rime:edge);
            for(int i=0;i<sides;i++)
            {
                Triangle(mesh,underside,Ring(i,0),Ring(i+1,0),0);
                for(int band=0;band<levels.Length-1;band++)
                {
                    Triangle(mesh,Ring(i,band),Ring(i+1,band),Ring(i+1,band+1),0);
                    Triangle(mesh,Ring(i,band),Ring(i+1,band+1),Ring(i,band+1),0);
                }
                Triangle(mesh,peak,Ring(i,4),Ring(i+1,4),0);
            }
        }

        void Cushion(Vector3 center,Vector3 radii,string dark,string light,int seed)
        {
            const int sides=11;
            float[] levels=[-.97f,-.37f,.23f,.85f];
            var low=new Color(dark);var high=new Color(light);
            Point Ring(int step,int band)
            {
                int i=step%sides;
                float a=i*Mathf.Tau/sides+.44f*seed;
                float y=Mathf.Sin(levels[band]);
                float r=Mathf.Cos(levels[band])*(1+.15f*Mathf.Sin(a*3+seed)+.05f*Mathf.Cos(a*5));
                var unit=new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
                float pigment=Mathf.Clamp(.45f+y*.38f+.13f*Mathf.Sin(a*2+seed),0,1);
                return new(Shape(center+unit*radii),(unit/radii).Normalized(),low.Lerp(high,pigment));
            }
            var bottom=new Point(Shape(center-new Vector3(0,radii.Y,0)),Vector3.Down,low);
            var top=new Point(Shape(center+new Vector3(0,radii.Y,0)),Vector3.Up,high);
            for(int i=0;i<sides;i++)
            {
                Triangle(mesh,bottom,Ring(i,0),Ring(i+1,0),0);
                for(int band=0;band<levels.Length-1;band++)
                {
                    Triangle(mesh,Ring(i,band),Ring(i+1,band),Ring(i+1,band+1),0);
                    Triangle(mesh,Ring(i,band),Ring(i+1,band+1),Ring(i,band+1),0);
                }
                Triangle(mesh,top,Ring(i,3),Ring(i+1,3),0);
            }
        }
    }
}
