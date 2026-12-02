using System.IO;
using FruitFlyParenting.Corridor;
using UnityEditor;
using UnityEngine;

namespace FruitFlyParenting.Editor
{
    public static partial class RoomArtSetup
    {
        static void PrepareDistinctMaterials()
        {
            foreach(var p in new[]{("PlasterPBR","plastered_wall_02"),("ConcretePBR","concrete_floor_02"),("ParquetPBR","herringbone_parquet"),("LaminatePBR","laminate_floor_02")})
                DetailedMaterial(p.Item1,DetailedSource+p.Item2+"/","diff.jpg","nor_gl.jpg","metal_smooth.png",null,Color.white);
            foreach(var p in new[]{("TeenFelt","354B62"),("TeenBrick","876C61"),("AdultSage","667E71"),("AdultTerrazzo","DCD8CB"),("MiddleAgeWall","343C36"),("MiddleVelvet","7C4B3A"),("MiddleAgeFloor","695342")})
                MakeMaterial(p.Item1,Hex(p.Item2));
            CopySurface("AdolescenceFloor","ConcretePBR","A9ADB1",new Vector2(8,11));
            CopySurface("YoungAdultFloor","LaminatePBR","E4D8C5",new Vector2(7,9));
            CopySurface("MiddleAgeFloor","ParquetPBR","796451",new Vector2(7,7));
            CopySurface("AdolescenceWall","PlasterPBR","7F8B96",new Vector2(10,2));
            CopySurface("YoungAdultWall","PlasterPBR","E8E1D2",new Vector2(10,2));
            CopySurface("MiddleAgeWall","PlasterPBR","485044",new Vector2(10,2));
            CopySurface("TeenFelt","InteriorLinen","354B62",new Vector2(3,3));
            CopySurface("AdultSage","PlasterPBR","667E71",new Vector2(3,2));
            CopySurface("MiddleVelvet","InteriorLinen","7C4B3A",new Vector2(3,3));
            PrepareRefinedMaterials();
            BuildActivityZones();
        }
        static void CopySurface(string name,string source,string tint,Vector2 tiling)
        {
            var m=Materials[name];m.CopyPropertiesFromMaterial(Materials[source]);
            m.SetColor("_BaseColor",Hex(tint));m.SetTextureScale("_BaseMap",tiling);EditorUtility.SetDirty(m);
        }
        static void BuildActivityZones()
        {
            Directory.CreateDirectory(Root+"Zones");
            foreach(var stage in new[]{LifeStage.Infant,LifeStage.Childhood,LifeStage.Adolescence,LifeStage.YoungAdult})
            foreach(string kind in new[]{"Study","Workshop","Music","Dining","Lounge","Garden"})
            {
                var root=new GameObject(stage+"_"+kind);var t=root.transform;
                bool teen=stage==LifeStage.Adolescence,adult=stage==LifeStage.YoungAdult;
                string backing=kind=="Music" ? "InteriorCharcoal":kind=="Garden" ? "AdultSage":kind=="Lounge" ? "InteriorLinen":teen ? "TeenFelt":adult ? "AdultSage":stage+"Wall";
                string floor=kind=="Garden" || kind=="Dining" ? "QuietStone":kind=="Music" || kind=="Lounge" ? "InteriorLinen":teen ? "ConcretePBR":"ParquetPBR";
                Box(t,"Inset floor finish",new Vector3(0,.014f,0),new Vector3(4.4f,.028f,3.3f),floor);
                Box(t,"Wall finish behind furniture",new Vector3(0,1.65f,1.57f),new Vector3(4.4f,3.3f,.12f),backing);
                Box(t,"Finish edge left",new Vector3(-2.2f,1.65f,1.47f),new Vector3(.055f,3.3f,.10f),teen ? "InteriorCharcoal":"InteriorOak");
                Box(t,"Finish edge right",new Vector3(2.2f,1.65f,1.47f),new Vector3(.055f,3.3f,.10f),teen ? "InteriorCharcoal":"InteriorOak");
                if(kind=="Dining")
                {
                    Box(t,"Honed stone backsplash",new Vector3(0,1.9f,1.48f),new Vector3(4.2f,1.6f,.025f),"QuietStone");
                    Box(t,"Brass backsplash edge",new Vector3(0,1.08f,1.46f),new Vector3(4.2f,.025f,.025f),"DetailedBrass");
                }
                if(kind=="Music" || kind=="Lounge")
                    Box(t,"Woven acoustic panel",new Vector3(0,1.8f,1.46f),new Vector3(4.1f,2.8f,.05f),kind=="Music" ? "TeenFelt":"QuietWallpaper");
                if(kind=="Workshop")
                {
                    Box(t,"Tool wall",new Vector3(0,2.05f,1.45f),new Vector3(3.6f,1.3f,.06f),"InteriorOak");
                    Box(t,"Workshop wall ledge",new Vector3(0,1.55f,1.32f),new Vector3(3.6f,.06f,.2f),"InteriorCharcoal");
                }
                if(kind=="Study")
                {
                    Box(t,"Desk wall shelf",new Vector3(0,2.65f,1.23f),new Vector3(3.2f,.09f,.5f),"InteriorOak");
                    Model("books",t,new Vector3(-1,2.7f,1.2f),.5f);
                    Model("plantSmall1",t,new Vector3(1.15f,2.7f,1.2f),.35f);
                }
                Color lightColor=kind=="Music" ? new Color(.65f,.77f,1):kind=="Lounge" || kind=="Dining" ? new Color(1,.82f,.62f):new Color(.9f,.96f,1);
                var light=LocalSpot(t,"Furniture task light",new Vector3(0,3.7f,.9f),new Vector3(0,.6f,0),lightColor,8,70);
                light.range=5.5f;
                Box(t,"Task light housing",new Vector3(0,3.45f,1.35f),new Vector3(.8f,.07f,.18f),teen ? "InteriorCharcoal":"DetailedBrass");
                Box(t,"Task light diffuser",new Vector3(0,3.41f,1.32f),new Vector3(.7f,.025f,.13f),kind=="Music" ? "CoolGlow":"WarmGlow");
                CombineBoxes(root);Save(root,"Zones/"+root.name);
            }
        }
        static Light LocalSpot(Transform parent,string name,Vector3 at,Vector3 target,Color color,float intensity,float angle)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=at;
            go.transform.localRotation=Quaternion.LookRotation(target-at);
            var light=go.AddComponent<Light>();light.type=LightType.Spot;light.color=color;light.intensity=intensity;
            light.range=9;light.spotAngle=angle;light.innerSpotAngle=angle*.65f;light.shadows=LightShadows.None;return light;
        }
        static void CentralFurniture(Transform t,LifeStage stage)
        {
            // Two actual pieces in the centre; all 47 activity areas sit against walls.
            if(stage==LifeStage.Adolescence)
            {
                PlaceSolid(t,"desk",new Vector3(12,0,17),2.4f);
                PlaceSolid(t,"chairDesk",new Vector3(12,0,15.85f),.65f,180);
                Box(t,"Workshop overhead rail",new Vector3(12,4.45f,17),new Vector3(3.6f,.1f,.12f),"InteriorCharcoal");
                LocalSpot(t,"Central studio task light",new Vector3(12,4.35f,16.5f),new Vector3(12,.8f,17),new Color(.86f,.94f,1),10,60);
            }
            else if(stage==LifeStage.YoungAdult)
            {
                PlaceSolid(t,"loungeSofaLong",new Vector3(12,0,17.6f),3.1f);
                PlaceSolid(t,"tableCoffeeGlass",new Vector3(12,0,15.5f),1.4f);
                Pendant(t,new Vector3(12,4.7f,15.5f));
                LocalSpot(t,"Warm lounge pool",new Vector3(12,4.25f,16),new Vector3(12,.3f,16),new Color(1,.87f,.69f),8,70);
            }
        }
        static void BuildDistinctEndingDecor()
        {
            var root=new GameObject("MiddleAge");var t=root.transform;
            // The narrative table and letterbox are the only substantial central furniture.
            var table=Model("table",t,new Vector3(12,0,13.5f),2.2f);
            AddSolid(table);
            PlaceSolid(t,"loungeSofaLong",new Vector3(5,0,20.8f),3.3f);
            PlaceSolid(t,"chairCushion",new Vector3(19.8f,0,19.9f),1.2f);
            PlaceSolid(t,"bookcaseClosedWide",new Vector3(22.8f,0,5.5f),2.4f,90);
            foreach(float z in new[]{.12f,21.85f})
            {
                Box(t,"Classical wallcovering",new Vector3(12,2.8f,z),new Vector3(24,3.2f,.10f),"MiddleAgeWall");
                Box(t,"Dark walnut wainscot",new Vector3(12,.6f,z),new Vector3(24,1.2f,.13f),"Walnut");
                Box(t,"Brass picture rail",new Vector3(12,1.25f,z),new Vector3(24,.045f,.16f),"DetailedBrass");
                for(float x=1;x<24;x+=2)
                {
                    Box(t,"Raised panel stile",new Vector3(x,.6f,z<11 ? z+.09f:z-.09f),new Vector3(.045f,1.05f,.045f),"InteriorOak");
                    Box(t,"Raised panel top",new Vector3(x+.9f,1.12f,z<11 ? z+.09f:z-.09f),new Vector3(1.75f,.04f,.045f),"InteriorOak");
                }
            }
            foreach(float x in new[]{.12f,23.86f})
                foreach(float z in new[]{4.7f,17.3f})
                    Box(t,"Side vintage wallcovering",new Vector3(x,2.7f,z),new Vector3(.12f,4.4f,9),"MiddleAgeWall");
            Box(t,"Dark coffered ceiling",new Vector3(12,4.65f,11),new Vector3(24,.12f,22),"InteriorCharcoal");
            foreach(float x in new[]{5f,19f})
            {
                Box(t,"Evening window surround",new Vector3(x,2.8f,21.7f),new Vector3(4.8f,2.6f,.2f),"Walnut");
                Box(t,"Evening glass",new Vector3(x,2.8f,21.58f),new Vector3(4.5f,2.3f,.02f),"DuskSky");
                for(int i=0;i<12;i++)Shape(t,"Heavy drapery",PrimitiveType.Cylinder,new Vector3(x-2.45f+(i<6 ? i*.12f:4.3f+(i-6)*.12f),2.7f,21.4f),new Vector3(.15f,1.55f,.13f),"MiddleVelvet");
                var sconce=new GameObject("Dim antique wall sconce");sconce.transform.SetParent(t,false);sconce.transform.localPosition=new Vector3(x,2.7f,20.9f);
                var light=sconce.AddComponent<Light>();light.type=LightType.Point;light.intensity=.5f;light.range=5;light.color=new Color(1,.72f,.45f);
            }
            var picture=new GameObject("Family picture");picture.transform.SetParent(t,false);
            picture.transform.localPosition=new Vector3(12,0,21.6f);picture.transform.localRotation=Quaternion.Euler(0,180,0);
            FramedArt(picture.transform,0,0,"MiddleVelvet");
            CombineBoxes(root);Save(root,"Decor/MiddleAge");
        }
        static void AddSolid(GameObject model)
        {
            var b=Bounds(model);var collider=model.AddComponent<BoxCollider>();
            collider.center=model.transform.InverseTransformPoint(b.center);
            var s=model.transform.lossyScale;collider.size=new Vector3(b.size.x/s.x,b.size.y/s.y,b.size.z/s.z);
            var obstacle=model.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center=collider.center;obstacle.size=collider.size;obstacle.carving=true;
        }
        static void PlaceSolid(Transform parent,string name,Vector3 at,float width,float yaw=0)
        {
            var model=Model(name,parent,at,width);AddSolid(model);model.transform.localRotation=Quaternion.Euler(0,yaw,0);
        }
    }
}
