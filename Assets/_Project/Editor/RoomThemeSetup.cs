using System.Linq;
using FruitFlyParenting.Corridor;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;

namespace FruitFlyParenting.Editor
{
    public static partial class RoomArtSetup
    {
        static string Accent(LifeStage s)=>s==LifeStage.Infant ? "Sage":s==LifeStage.Childhood ? "SchoolBlue":s==LifeStage.Adolescence ? "TeenViolet":"Walnut";
        static void PrepareThemeMaterials()
        {
            foreach(var pair in new[]{("InfantWall","F6E6CE"),("ChildhoodWall","D9ECE9"),("AdolescenceWall","30324D"),("YoungAdultWall","D3C6B1"),
                ("SchoolBlue","418EA2"),("TeenViolet","58527D"),("Walnut","6D4938"),("Peach","E7B798"),("Mint","A9CDBB"),
                ("CitySky","E4A985"),("DuskSky","434665"),("Ink","263240"),("Brick","A47763"),("Tile","CEC9B7"),
                ("InfantFloor","F2DDB4"),("ChildhoodFloor","BACFC9"),("AdolescenceFloor","667083"),("YoungAdultFloor","A79076"),
                ("WarmGlow","FFE3A3"),("CoolGlow","92CDE4"),("RoseGlow","C795B5")})
                MakeMaterial(pair.Item1,Hex(pair.Item2));
            foreach(string name in new[]{"WarmGlow","CoolGlow","RoseGlow"})
            {Materials[name].EnableKeyword("_EMISSION");Materials[name].SetColor("_EmissionColor",Materials[name].GetColor("_BaseColor")*.65f);}
            foreach(string stage in new[]{"Infant","YoungAdult"})
            {
                var floor=Materials[stage+"Floor"];
                floor.SetTexture("_BaseMap",Materials["Floor"].GetTexture("_BaseMap"));floor.SetTextureScale("_BaseMap",new Vector2(7,6));
            }
        }

        static void BuildThemedDecor(LifeStage stage)
        {
            var root=new GameObject(stage.ToString());var t=root.transform;string accent=Accent(stage);
            bool teen=stage==LifeStage.Adolescence,adult=stage==LifeStage.YoungAdult;
            string trim=teen ? "Ink":adult ? "Walnut":"Trim";
            // A lower visual ceiling, broad wall bays and connected floor zones remove the empty hall effect.
            Box(t,"Ceiling",new Vector3(12,4.65f,11),new Vector3(24,.12f,22),stage+"Wall");
            foreach(float z in new[]{.04f,21.96f})
            {
                Box(t,"Wainscot",new Vector3(12,.65f,z),new Vector3(24,1.3f,.08f),accent);
                Box(t,"Skirting",new Vector3(12,.12f,z),new Vector3(24,.24f,.14f),trim);
                Box(t,"Chair rail",new Vector3(12,1.32f,z),new Vector3(24,.10f,.15f),trim);
                Box(t,"Cornice",new Vector3(12,4.47f,z),new Vector3(24,.18f,.2f),trim);
                for(float x=1;x<24;x+=2)Box(t,"Panel joint",new Vector3(x,.67f,z<1 ? .10f:21.90f),new Vector3(.045f,1.1f,.03f),trim);
            }
            foreach(float x in new[]{.05f,23.95f})foreach(float z in new[]{4.7f,17.3f})
            {
                Box(t,"Side wainscot",new Vector3(x,.65f,z),new Vector3(.1f,1.3f,9.4f),accent);
                Box(t,"Side rail",new Vector3(x,1.32f,z),new Vector3(.15f,.1f,9.4f),trim);
            }
            foreach(float x in new[]{.12f,23.88f})
            {
                foreach(float z in new[]{9.4f,12.6f})Box(t,"Door casing",new Vector3(x,1.8f,z),new Vector3(.22f,3.6f,.18f),trim);
                Box(t,"Door transom",new Vector3(x,3.65f,11),new Vector3(.22f,.25f,3.4f),accent);
            }
            foreach(float x in new[]{4f,12f,20f})ThemeWindow(t,x,stage);
            // All rugs are flush with the floor; the 3.5m east-west passage stays free of furniture.
            foreach(float z in new[]{5.2f,16.8f})
            {
                Box(t,"Connected activity zone",new Vector3(12,.018f,z),new Vector3(22,.028f,7.7f),teen ? "Ink":adult ? "Tile":"Rug");
                foreach(float x in new[]{5.5f,12f,18.5f})
                {
                    var rug=Model(stage==LifeStage.Infant ? "rugRounded":"rugRectangle",t,new Vector3(x,.04f,z),5.5f);
                    rug.transform.localScale=new Vector3(1,.4f,1.1f);
                    foreach(var r in rug.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Materials[adult ? "DetailedWeave":accent]).ToArray();
                }
            }
            Box(t,"Centre runner",new Vector3(12,.02f,11),new Vector3(23.5f,.015f,2.7f),teen ? "TeenViolet":adult ? "DetailedWeave":"Trim");
            foreach(float z in new[]{9.62f,12.38f})Box(t,"Runner border",new Vector3(12,.035f,z),new Vector3(23.5f,.01f,.055f),adult ? "Ochre":accent);
            for(float x=4;x<24;x+=8)
            {
                Box(t,"Ceiling beam",new Vector3(x,4.43f,11),new Vector3(.22f,.3f,22),trim);
                foreach(float z in new[]{6f,16f})
                {
                    Model("lampSquareCeiling",t,new Vector3(x,4.12f,z),1.6f);
                    Box(t,"Light diffuser",new Vector3(x,4.10f,z),new Vector3(1.25f,.03f,.6f),teen ? "CoolGlow":"WarmGlow");
                }
            }
            if(stage==LifeStage.Infant)NurseryDetails(t);
            else if(stage==LifeStage.Childhood)SchoolDetails(t);
            else if(teen)TeenDetails(t);
            else ApartmentDetails(t);
            // Substantial wall furniture completes the room edges without occupying the central route.
            WallFurniture(t,stage==LifeStage.Infant ? "bookcaseOpenLow":teen ? "bookcaseClosedDoors":"bookcaseClosedWide",new Vector3(4.1f,0,.55f),3.3f);
            WallFurniture(t,adult ? "cabinetTelevisionDoors":"benchCushionLow",new Vector3(12,0,.5f),3.4f);
            WallFurniture(t,stage==LifeStage.Childhood ? "coatRackStanding":"sideTableDrawers",new Vector3(22.8f,0,5),1.3f);
            foreach(var pos in new[]{new Vector3(.55f,0,5),new Vector3(23.45f,0,17),new Vector3(.55f,0,18)})
                WallFurniture(t,"pottedPlant",pos,1f);
            CombineBoxes(root);Save(root,"Decor/"+stage);
        }

        static void WallFurniture(Transform t,string name,Vector3 position,float width)
        {
            var go=Model(name,t,position,width);
            if(DetailedModel(name,t)!=null && position.z>11)go.transform.localRotation=Quaternion.Euler(0,180,0);
            var b=Bounds(go);
            if(b.size.z>.8f)go.transform.localScale=new Vector3(1,1,.8f/b.size.z);
            b=Bounds(go);
            var collider=go.AddComponent<BoxCollider>();collider.center=go.transform.InverseTransformPoint(b.center);
            collider.size=new Vector3(b.size.x/go.transform.lossyScale.x,b.size.y/go.transform.lossyScale.y,b.size.z/go.transform.lossyScale.z);
            var obstacle=go.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=collider.center;obstacle.size=collider.size;obstacle.carving=true;
        }

        static void ThemeWindow(Transform t,float x,LifeStage stage)
        {
            bool night=stage==LifeStage.Adolescence,city=stage==LifeStage.YoungAdult;
            string sky=night ? "DuskSky":city ? "CitySky":"Sky";
            Box(t,"Window surround",new Vector3(x,2.94f,21.86f),new Vector3(6.1f,2.65f,.15f),city ? "Walnut":"Trim");
            Box(t,"Window sky",new Vector3(x,2.94f,21.75f),new Vector3(5.8f,2.4f,.03f),sky);
            if(city)
            {
                for(int i=0;i<7;i++)
                {
                    float h=.55f+(i%3)*.35f;float bx=x-2.4f+i*.8f;
                    Box(t,"City building",new Vector3(bx,1.76f+h/2,21.70f),new Vector3(.6f,h,.025f),i%2==0 ? "Ink":"Slate");
                    for(int j=0;j<3;j++)Box(t,"Lit city window",new Vector3(bx,1.9f+j*.24f,21.67f),new Vector3(.12f,.1f,.01f),"WarmGlow");
                }
            }
            else if(night)
            {
                for(int i=0;i<18;i++)Shape(t,"Night star",PrimitiveType.Sphere,new Vector3(x-2.5f+(i*1.19f)%5,2+(i*.67f)%1.9f,21.68f),new Vector3(.045f,.045f,.02f),"CoolGlow");
                Shape(t,"Moon",PrimitiveType.Sphere,new Vector3(x+1.5f,3.55f,21.66f),new Vector3(.45f,.45f,.025f),"WarmGlow");
            }
            else
            {
                for(int i=0;i<3;i++)Shape(t,"Garden tree canopy",PrimitiveType.Sphere,new Vector3(x-1.8f+i*1.8f,2.05f,21.68f),new Vector3(2.2f,1.2f,.025f),i%2==0 ? "Sage":"plant");
                Shape(t,"Cloud",PrimitiveType.Sphere,new Vector3(x-.5f,3.6f,21.68f),new Vector3(1.8f,.4f,.025f),"Cloud");
            }
            foreach(float dx in new[]{-1.45f,1.45f})Box(t,"Window mullion",new Vector3(x+dx,2.94f,21.6f),new Vector3(.075f,2.4f,.08f),"Trim");
            Box(t,"Window sill",new Vector3(x,1.65f,21.65f),new Vector3(6.3f,.12f,.35f),"wood");
            if(!city)foreach(float dx in new[]{-3.2f,3.2f})for(int i=0;i<3;i++)
                Shape(t,"Curtain fold",PrimitiveType.Cylinder,new Vector3(x+dx+(i-1)*.12f,2.9f,21.53f),new Vector3(.2f,1.36f,.16f),Accent(stage));
        }

        static void NurseryDetails(Transform t)
        {
            for(int i=0;i<12;i++)
            {
                float x=1.2f+i*1.95f;
                Shape(t,"Wall colour disc",PrimitiveType.Cylinder,new Vector3(x,2.5f+(i%2)*.65f,.12f),new Vector3(.85f,.025f,.85f),i%3==0 ? "Peach":i%3==1 ? "Mint":"Ochre").transform.localRotation=Quaternion.Euler(90,0,0);
                Box(t,"Ceiling ribbon",new Vector3(x,4.18f,11),new Vector3(.5f,.5f,.035f),i%2==0 ? "Peach":"Mint");
            }
            WallFurniture(t,"loungeSofaLong",new Vector3(20,0,.65f),3.2f);
            // Above-wall toys and books give the nursery a populated backdrop.
            Model("bear",t,new Vector3(4.1f,1.2f,.5f),.6f);
            Model("plantSmall3",t,new Vector3(12,1,.45f),.55f);
        }
        static void SchoolDetails(Transform t)
        {
            Box(t,"Chalkboard frame",new Vector3(12,2.95f,.12f),new Vector3(8.5f,2.4f,.15f),"wood");
            Box(t,"Chalkboard",new Vector3(12,2.95f,.23f),new Vector3(8.1f,2.05f,.035f),"Slate");
            for(int i=0;i<6;i++)Box(t,"Chalk exercises",new Vector3(9+i*1.15f,3.2f,.26f),new Vector3(.7f,.04f,.015f),"Paper");
            for(int i=0;i<5;i++)
            {
                Box(t,"Locker door",new Vector3(18.5f+i*.9f,2.2f,.12f),new Vector3(.82f,2.8f,.1f),i%2==0 ? "SchoolBlue":"Ochre");
                Box(t,"Locker handle",new Vector3(18.75f+i*.9f,2.25f,.2f),new Vector3(.055f,.3f,.05f),"metal");
            }
            for(int i=0;i<8;i++)Box(t,"Play floor square",new Vector3(2+i*2.8f,.05f,10.8f),new Vector3(.65f,.012f,.65f),i%2==0 ? "Peach":"SchoolBlue");
        }
        static void TeenDetails(Transform t)
        {
            for(int i=0;i<18;i++)Box(t,"Acoustic wall slat",new Vector3(1+i*1.28f,2.8f,.13f),new Vector3(.22f,2.8f,.18f),i%3==0 ? "TeenViolet":"Ink");
            foreach(float z in new[]{.3f,21.7f})Box(t,"Wall light strip",new Vector3(12,4.2f,z),new Vector3(23,.035f,.035f),z<1 ? "RoseGlow":"CoolGlow");
            for(int i=0;i<4;i++)
            {
                float x=4+i*5.4f;
                Box(t,"Poster frame",new Vector3(x,2.8f,.28f),new Vector3(2.1f,2.3f,.1f),"metalDark");
                Box(t,"Poster colour",new Vector3(x,2.8f,.35f),new Vector3(1.9f,2.1f,.02f),i%2==0 ? "RoseGlow":"SchoolBlue");
                for(int j=0;j<4;j++)Box(t,"Poster graphic",new Vector3(x-.6f+j*.4f,2.8f,.38f),new Vector3(.16f,.5f+j*.2f,.01f),"Ink");
            }
        }
        static void ApartmentDetails(Transform t)
        {
            for(int row=0;row<6;row++)for(int col=0;col<17;col++)
                Box(t,"Brick facing",new Vector3(.6f+col*1.4f+(row%2)*.35f,1.55f+row*.43f,.12f),new Vector3(1.33f,.39f,.08f),"Brick");
            foreach(var p in new[]{new Vector3(18,0,.5f),new Vector3(19.7f,0,.5f),new Vector3(21.4f,0,.5f)})
                WallFurniture(t,p.x<19 ? "kitchenSink":p.x<21 ? "kitchenCabinetDrawer":"kitchenFridgeSmall",p,1.6f);
            Model("kitchenMicrowave",t,new Vector3(19.7f,1.15f,.48f),.8f);
            Model("kitchenCabinetUpperDouble",t,new Vector3(19.7f,2.65f,.40f),2.8f);
            Model("televisionModern",t,new Vector3(12,1.15f,.5f),2.2f);
        }

        static void BuildCorridorDecor()
        {
            BuildRefinedCorridorDecor();
        }
        static void BuildLegacyCorridorDecor()
        {
            foreach(var stage in new[]{LifeStage.Childhood,LifeStage.Adolescence,LifeStage.YoungAdult,LifeStage.MiddleAge})
            {
                var root=new GameObject("CorridorTo"+stage);var t=root.transform;
                string accent=stage==LifeStage.MiddleAge ? "Walnut":Accent(stage),glow=stage==LifeStage.Adolescence ? "CoolGlow":"WarmGlow";
                Box(t,"Runner",new Vector3(6.5f,.018f,0),new Vector3(14,.025f,2.1f),accent);
                foreach(float z in new[]{-1.08f,1.08f})Box(t,"Runner binding",new Vector3(6.5f,.038f,z),new Vector3(14,.012f,.045f),"Ochre");
                foreach(float side in new[]{-1f,1f})
                {
                    Box(t,"Wall panel",new Vector3(6.5f,.45f,side*1.94f),new Vector3(14,.9f,.08f),accent);
                    Box(t,"Gallery rail",new Vector3(6.5f,.94f,side*1.89f),new Vector3(14,.065f,.1f),"wood");
                    Box(t,"Skirting",new Vector3(6.5f,.1f,side*1.89f),new Vector3(14,.2f,.1f),"Walnut");
                    Box(t,"Indirect ceiling light",new Vector3(6.5f,3.32f,side*1.86f),new Vector3(14,.045f,.07f),glow);
                }
                foreach(float x in new[]{.1f,4.3f,8.6f,13.8f})
                {
                    foreach(float z in new[]{-1.86f,1.86f})Box(t,"Arch pillar",new Vector3(x,1.75f,z),new Vector3(.18f,3.5f,.16f),"wood");
                    Box(t,"Arch lintel",new Vector3(x,3.36f,0),new Vector3(.2f,.25f,3.8f),"wood");
                    Box(t,"Ceiling fixture",new Vector3(x,3.28f,0),new Vector3(.75f,.08f,.65f),glow);
                }
                foreach(float x in new[]{5.6f,10.9f})
                {
                    Box(t,"Gallery window frame",new Vector3(x,2.1f,-1.93f),new Vector3(2.7f,1.9f,.12f),"wood");
                    Box(t,"Gallery window",new Vector3(x,2.1f,-1.85f),new Vector3(2.5f,1.7f,.025f),stage==LifeStage.Adolescence ? "DuskSky":stage==LifeStage.Childhood ? "Sky":"CitySky");
                    if(stage==LifeStage.Childhood)
                    {
                        foreach(float dx in new[]{-.65f,.65f})Shape(t,"Garden through window",PrimitiveType.Sphere,new Vector3(x+dx,1.65f,-1.81f),new Vector3(1.25f,.9f,.025f),"plant");
                        Shape(t,"Cloud through window",PrimitiveType.Sphere,new Vector3(x+.4f,2.6f,-1.81f),new Vector3(.8f,.2f,.02f),"Cloud");
                    }
                    else if(stage==LifeStage.Adolescence)
                    {
                        Shape(t,"Moon through window",PrimitiveType.Sphere,new Vector3(x+.65f,2.5f,-1.81f),new Vector3(.3f,.3f,.02f),"WarmGlow");
                        for(int i=0;i<8;i++)Shape(t,"Window star",PrimitiveType.Sphere,new Vector3(x-1+(i*.6f)%2,1.55f+(i*.37f)%1.15f,-1.81f),Vector3.one*.025f,"CoolGlow");
                    }
                    else for(int i=0;i<6;i++)Box(t,"City through window",new Vector3(x-1+i*.4f,1.45f+(i%3)*.1f,-1.81f),new Vector3(.3f,.45f+(i%3)*.2f,.025f),"Slate");
                    Box(t,"Window mullion",new Vector3(x,2.1f,-1.8f),new Vector3(.06f,1.7f,.05f),"Trim");
                    var plant=Model("plantSmall3",t,new Vector3(x,.98f,-1.75f),.45f);
                    Box(t,"Window shelf",new Vector3(x,.94f,-1.77f),new Vector3(2.7f,.08f,.32f),"wood");
                    var bench=Model("benchCushionLow",t,new Vector3(x,0,-1.70f),1.5f);
                    bench.transform.localScale=new Vector3(1,1,.65f);
                    var bounds=Bounds(bench);var solid=bench.AddComponent<BoxCollider>();solid.center=bench.transform.InverseTransformPoint(bounds.center);
                    solid.size=new Vector3(bounds.size.x,bounds.size.y,bounds.size.z/.65f);
                }
                foreach(float x in new[]{.5f,4.7f,9.2f,13.3f})
                {
                    Model("lampWall",t,new Vector3(x,2.8f,1.81f),.35f);
                    Shape(t,"Sconce glow",PrimitiveType.Sphere,new Vector3(x,2.83f,1.77f),new Vector3(.22f,.3f,.08f),glow);
                }
                // The existing recap frames and narration remain readable above the lower panels.
                foreach(float x in new[]{4.7f,9.2f})WallFurniture(t,"pottedPlant",new Vector3(x,0,1.70f),.45f);
                CombineBoxes(root);Save(root,"Decor/CorridorTo"+stage);
            }
        }

        static void BuildEndingDecor()
        {
            BuildDistinctEndingDecor();
        }
        static void BuildLegacyEndingDecor()
        {
            var root=new GameObject("MiddleAge");var t=root.transform;
            var rug=Model("rugRounded",t,new Vector3(12,.02f,13),10);
            foreach(var r in rug.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Materials["DetailedWeave"]).ToArray();
            var table=Model("table",t,new Vector3(12,0,13.5f),2.8f);var b=Bounds(table);
            table.transform.localScale=new Vector3(1,1.4f/b.size.y,1.3f/b.size.z);
            Model("chairCushion",t,new Vector3(10,0,11.5f),1f);
            var sofa=Model("loungeSofaLong",t,new Vector3(7,0,15.4f),3.5f);
            var sofaBounds=Bounds(sofa);var sofaCollider=sofa.AddComponent<BoxCollider>();
            sofaCollider.center=sofa.transform.InverseTransformPoint(sofaBounds.center);sofaCollider.size=sofaBounds.size;
            var coffee=Model("tableCoffee",t,new Vector3(7,0,13.25f),2.1f);
            DetailedTabletop(t,new Vector3(7,Top(coffee),13.25f));
            var coffeeBounds=Bounds(coffee);var coffeeCollider=coffee.AddComponent<BoxCollider>();
            coffeeCollider.center=coffee.transform.InverseTransformPoint(coffeeBounds.center);coffeeCollider.size=coffeeBounds.size;
            WallFurniture(t,"bookcaseClosedWide",new Vector3(5,0,20.7f),3.5f);
            WallFurniture(t,"sideTableDrawers",new Vector3(17,0,14.5f),1.4f);
            Model("lampRoundTable",t,new Vector3(17,1.15f,14.5f),.65f);
            foreach(float x in new[]{5f,19f})WallFurniture(t,"pottedPlant",new Vector3(x,0,17.8f),1.15f);
            foreach(float z in new[]{.1f,21.85f})
            {
                Box(t,"Living room wall panels",new Vector3(12,.7f,z),new Vector3(24,1.4f,.12f),"Walnut");
                Box(t,"Living room wall rail",new Vector3(12,1.45f,z),new Vector3(24,.09f,.18f),"wood");
                Box(t,"Living room cornice",new Vector3(12,4.35f,z),new Vector3(24,.18f,.2f),"Walnut");
            }
            Box(t,"Living room ceiling",new Vector3(12,4.6f,11),new Vector3(24,.12f,22),"YoungAdultWall");
            foreach(float x in new[]{5f,19f})
            {
                Box(t,"Evening window surround",new Vector3(x,2.85f,21.73f),new Vector3(5.1f,2.3f,.15f),"wood");
                Box(t,"Evening window",new Vector3(x,2.85f,21.62f),new Vector3(4.8f,2,.025f),"DuskSky");
                for(int i=0;i<5;i++)Box(t,"Distant building",new Vector3(x-1.8f+i*.9f,2.15f+(i%2)*.2f,21.57f),new Vector3(.65f,.65f+(i%2)*.4f,.02f),"Ink");
                Box(t,"Window divider",new Vector3(x,2.85f,21.52f),new Vector3(.08f,2,.07f),"wood");
            }
            for(int i=0;i<3;i++)
            {
                float x=10+i*2;
                Box(t,"Family picture frame",new Vector3(x,3.3f,21.75f),new Vector3(1.5f,1.2f,.12f),"wood");
                Box(t,"Family picture",new Vector3(x,3.3f,21.66f),new Vector3(1.3f,1,.025f),"Peach");
                Shape(t,"Picture silhouette",PrimitiveType.Sphere,new Vector3(x,3.3f,21.62f),new Vector3(.45f,.6f,.02f),"Walnut");
            }
            Model("lampSquareCeiling",t,new Vector3(12,4.15f,12),1.7f);
            CombineBoxes(root);Save(root,"Decor/MiddleAge");
        }
    }
}
