using FruitFlyParenting.Corridor;
using UnityEngine;

namespace FruitFlyParenting.Editor
{
    public static partial class RoomArtSetup
    {
        static void PrepareRefinedMaterials()
        {
            foreach(var p in new[]{("MarblePBR","marble_01"),("MarbleTilesPBR","marble_tiles"),("JacquardPBR","quatrefoil_jacquard_fabric")})
                DetailedMaterial(p.Item1,DetailedSource+p.Item2+"/","diff.jpg","nor_gl.jpg","metal_smooth.png",null,Color.white);
            foreach(var name in new[]{"CorridorWall","CorridorFloor","CorridorWood","CorridorCeiling","QuietStone","QuietWallpaper","SoftGreen"})MakeMaterial(name,Color.white);
            CopySurface("CorridorWall","InteriorLinen","E0D7C7",new Vector2(7,1.5f));
            Materials["CorridorWall"].SetTexture("_BumpMap",Materials["JacquardPBR"].GetTexture("_BumpMap"));Materials["CorridorWall"].EnableKeyword("_NORMALMAP");
            CopySurface("CorridorFloor","MarblePBR","E7DFD1",new Vector2(2.5f,1));
            CopySurface("CorridorWood","LaminatePBR","63503F",new Vector2(7,1));
            CopySurface("CorridorCeiling","InteriorIvory","E8E1D5",Vector2.one);
            CopySurface("QuietStone","MarblePBR","D2C8B9",new Vector2(2,1.5f));
            CopySurface("QuietWallpaper","InteriorLinen","D6CDBB",new Vector2(2,1.5f));
            Materials["QuietWallpaper"].SetTexture("_BumpMap",Materials["JacquardPBR"].GetTexture("_BumpMap"));Materials["QuietWallpaper"].EnableKeyword("_NORMALMAP");
            foreach(string name in new[]{"CorridorWall","QuietWallpaper"})Materials[name].SetFloat("_BumpScale",.13f);
            foreach(string name in new[]{"CorridorFloor","QuietStone"}) {Materials[name].SetFloat("_BumpScale",.18f);Materials[name].SetFloat("_Smoothness",.55f);}
            Materials["SoftGreen"].SetColor("_BaseColor",Hex("53634F"));
        }
        static void BuildRefinedCorridorDecor()
        {
            foreach(var stage in new[]{LifeStage.Childhood,LifeStage.Adolescence,LifeStage.YoungAdult,LifeStage.MiddleAge})
            {
                var root=new GameObject("CorridorTo"+stage);var t=root.transform;
                Box(t,"Large format marble floor",new Vector3(6.5f,.012f,0),new Vector3(14,.024f,4),"CorridorFloor");
                foreach(float side in new[]{-1f,1f})
                {
                    Box(t,"Woven wallcovering",new Vector3(6.5f,2.2f,side*1.94f),new Vector3(14,2.3f,.08f),"CorridorWall");
                    Box(t,"Walnut wainscot",new Vector3(6.5f,.53f,side*1.92f),new Vector3(14,1.06f,.10f),"CorridorWood");
                    Box(t,"Satin brass rail",new Vector3(6.5f,1.08f,side*1.85f),new Vector3(14,.035f,.035f),"DetailedBrass");
                    Box(t,"Recessed stone border",new Vector3(6.5f,.029f,side*1.7f),new Vector3(14,.012f,.035f),"DetailedBrass");
                    Box(t,"Cove shadow recess",new Vector3(6.5f,3.27f,side*1.85f),new Vector3(14,.16f,.16f),"CorridorWood");
                    Box(t,"Continuous warm cove",new Vector3(6.5f,3.32f,side*1.75f),new Vector3(14,.025f,.055f),"WarmGlow");
                    for(float x=1;x<14;x+=2.8f)Box(t,"Fine panel joint",new Vector3(x,.53f,side*1.86f),new Vector3(.018f,.94f,.012f),"InteriorCharcoal");
                }
                Box(t,"Quiet plaster ceiling",new Vector3(6.5f,3.45f,0),new Vector3(14,.12f,4),"CorridorCeiling");
                foreach(float x in new[]{1.2f,5.2f,9.2f,12.8f})
                {
                    var lamp=new GameObject("Warm gallery wash");lamp.transform.SetParent(t,false);lamp.transform.localPosition=new Vector3(x,3.1f,0);
                    lamp.transform.localRotation=Quaternion.Euler(90,0,0);
                    var light=lamp.AddComponent<Light>();light.type=LightType.Spot;light.spotAngle=115;light.innerSpotAngle=90;light.color=new Color(1,.91f,.8f);light.range=6;light.intensity=8;light.shadows=LightShadows.None;
                }
                foreach(float x in new[]{5.8f,10.5f})
                {
                    Box(t,"Gallery frame",new Vector3(x,2.15f,-1.84f),new Vector3(1.45f,1.65f,.07f),"CorridorWood");
                    Box(t,"Gallery brass inset",new Vector3(x,2.15f,-1.795f),new Vector3(1.36f,1.56f,.025f),"DetailedBrass");
                    Box(t,"Stone study artwork",new Vector3(x,2.15f,-1.775f),new Vector3(1.30f,1.5f,.015f),"QuietStone");
                    LocalSpot(t,"Picture wash",new Vector3(x,3.17f,-1.1f),new Vector3(x,2,-1.8f),new Color(1,.87f,.72f),3,55);
                }
                CombineBoxes(root);Save(root,"Decor/CorridorTo"+stage);
            }
        }
        static void QuietPlanter(Transform parent,Vector3 at,float size)
        {
            Shape(parent,"Smooth ceramic planter",PrimitiveType.Cylinder,at+Vector3.up*size*.2f,new Vector3(size*.52f,size*.2f,size*.52f),"DetailedCeramic");
            for(int i=0;i<3;i++)
            {
                var leaf=Shape(parent,"Soft foliage",PrimitiveType.Sphere,at+new Vector3((i-1)*size*.17f,size*(.65f+(i%2)*.12f),0),new Vector3(size*.3f,size*.8f,size*.22f),"SoftGreen");
                leaf.transform.localRotation=Quaternion.Euler(0,i*50,(i-1)*-18);
            }
        }
    }
}
