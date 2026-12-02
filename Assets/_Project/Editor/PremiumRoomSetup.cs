using System.Linq;
using FruitFlyParenting.Corridor;
using UnityEditor;
using UnityEngine;

namespace FruitFlyParenting.Editor
{
    public static partial class RoomArtSetup
    {
        public static void RefreshRoomFootprintAndBuild()
        {
            Materials.Clear();
            foreach(string path in System.IO.Directory.GetFiles(Root+"Materials","*.mat"))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));
                Materials[material.name]=material;
            }
            foreach(var stage in new[]{LifeStage.Infant,LifeStage.Childhood,LifeStage.Adolescence,LifeStage.YoungAdult})BuildPremiumDecor(stage);
            AssetDatabase.SaveAssets();PremiumInteriorVerification.Review();DesktopBuildSetup.BuildConsoleGrip();
        }
        public static void RefreshActivityFurnitureAndBuild()
        {
            Materials.Clear();
            foreach(string path in System.IO.Directory.GetFiles(Root+"Materials","*.mat"))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));
                Materials[material.name]=material;
            }
            foreach(var guid in AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/_Project/ScriptableObjects/Items"}))
            {
                var item=AssetDatabase.LoadAssetAtPath<FruitFlyParenting.Data.ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if(item!=null && !string.IsNullOrEmpty(item.itemId))BuildItem(item.itemId);
            }
            AssetDatabase.SaveAssets();PremiumInteriorVerification.Review();DesktopBuildSetup.BuildConsoleGrip();
        }
        public static void RefreshPremiumInteriors()
        {
            Materials.Clear();
            foreach(string path in System.IO.Directory.GetFiles(Root+"Materials","*.mat"))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));
                Materials[material.name]=material;
            }
            PrepareDetailedFurniture();
            PrepareInteriorMaterials();
            foreach(var stage in new[]{LifeStage.Infant,LifeStage.Childhood,LifeStage.Adolescence,LifeStage.YoungAdult})BuildPremiumDecor(stage);
            BuildEndingDecor();
            BuildCorridorDecor();
            foreach(var guid in AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/_Project/ScriptableObjects/Items"}))
            {
                var item=AssetDatabase.LoadAssetAtPath<FruitFlyParenting.Data.ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if(item!=null && !string.IsNullOrEmpty(item.itemId))BuildItem(item.itemId);
            }
            AssetDatabase.SaveAssets();
            PremiumInteriorVerification.Review();
        }
        public static void RefreshRoleFurnitureAndReview()
        {
            Materials.Clear();
            foreach(string path in System.IO.Directory.GetFiles(Root+"Materials","*.mat"))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\','/'));
                Materials[material.name]=material;
            }
            PrepareDetailedFurniture();
            foreach(var guid in AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/_Project/ScriptableObjects/Items"}))
            {
                var item=AssetDatabase.LoadAssetAtPath<FruitFlyParenting.Data.ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if(item!=null && !string.IsNullOrEmpty(item.itemId))BuildItem(item.itemId);
            }
            AssetDatabase.SaveAssets();PremiumInteriorVerification.Review();
        }
        static void PrepareInteriorMaterials()
        {
            var plaster=InteriorTexture("Plaster",false);
            var linen=InteriorTexture("Linen",true);
            var shade=MakeMaterial("InteriorLinen",Hex("EFE8DB"));
            shade.SetTexture("_BaseMap",linen);shade.SetTextureScale("_BaseMap",new Vector2(4,4));
            var oak=MakeMaterial("InteriorOak",Hex("D8C5A7"));
            oak.SetTexture("_BaseMap",Materials["Floor"].GetTexture("_BaseMap"));
            oak.SetTexture("_BumpMap",Materials["Floor"].GetTexture("_BumpMap"));
            oak.EnableKeyword("_NORMALMAP");oak.SetFloat("_BumpScale",.2f);
            oak.SetTextureScale("_BaseMap",new Vector2(1,1));oak.SetFloat("_Smoothness",.3f);
            MakeMaterial("InteriorIvory",Hex("F4F0E7"));
            MakeMaterial("InteriorCharcoal",Hex("353C3C"));
            MakeMaterial("ExteriorHaze",Hex("D9E6E6"));
            foreach(var pair in new[]{("Infant","EAE6D8"),("Childhood","DDE8E4"),("Adolescence","D9DAE4"),("YoungAdult","E7E0D5")})
            {
                var wall=Materials[pair.Item1+"Wall"];
                wall.shader=Shader.Find("Universal Render Pipeline/Lit");
                wall.SetTexture("_BaseMap",plaster);wall.SetTexture("_BumpMap",null);
                wall.SetTexture("_MetallicGlossMap",null);wall.SetTexture("_OcclusionMap",null);
                wall.DisableKeyword("_NORMALMAP");wall.DisableKeyword("_METALLICSPECGLOSSMAP");wall.DisableKeyword("_OCCLUSIONMAP");
                wall.SetColor("_BaseColor",Hex(pair.Item2));
                wall.SetTextureScale("_BaseMap",new Vector2(12,2));
                wall.SetFloat("_BumpScale",.12f);wall.SetFloat("_Smoothness",.08f);
                EditorUtility.SetDirty(wall);
                var floor=Materials[pair.Item1+"Floor"];
                floor.CopyPropertiesFromMaterial(Materials["Floor"]);
                floor.SetColor("_BaseColor",Hex("D6C3A6"));
                floor.SetTextureScale("_BaseMap",new Vector2(8,11));
                floor.SetFloat("_Smoothness",.3f);EditorUtility.SetDirty(floor);
            }
            // The remaining specialist toys and shelves share real wood grain too.
            foreach(string name in new[]{"wood","woodDark","Walnut"})
            {
                var mat=Materials[name];var tint=mat.GetColor("_BaseColor");
                mat.CopyPropertiesFromMaterial(oak);mat.SetColor("_BaseColor",tint);
                EditorUtility.SetDirty(mat);
            }
            PrepareDistinctMaterials();
        }
        static Texture2D InteriorTexture(string name,bool woven)
        {
            const int size=256;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,false);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float grain=Mathf.PerlinNoise(x*.24f,y*.24f)*.025f+Mathf.PerlinNoise(x*.035f,y*.035f)*.035f;
                float thread=woven ? ((x%4==0 || y%4==0) ? .025f:0):0;
                float v=.94f+grain-thread;pixels[y*size+x]=new Color(v,v,v);
            }
            texture.SetPixels(pixels);texture.Apply();
            System.IO.Directory.CreateDirectory(Root+"Textures");
            string path=Root+"Textures/Interior"+name+".png";
            System.IO.File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.wrapMode=TextureWrapMode.Repeat;
            importer.mipmapEnabled=true;importer.anisoLevel=4;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void BuildPremiumDecor(LifeStage stage)
        {
            var root=new GameObject(stage.ToString());var t=root.transform;
            const float south=-4.94f,north=26.94f;
            string accent=Accent(stage),wall=stage+"Wall";
            Box(t,"Coffered ceiling",new Vector3(12,4.85f,11),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,.14f,32),stage==LifeStage.Adolescence ? "InteriorCharcoal":"InteriorIvory");
            // Linen wallcovering above oak panelling, with narrow brass shadow lines.
            Box(t,"South linen wall",new Vector3(12,2.98f,south),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,3.65f,.05f),wall);
            foreach(float x in new[]{3.04f,20.96f})
                foreach(float z in new[]{2.24f,19.76f})
                {
                    Box(t,"Side linen wall",new Vector3(x,2.98f,z),new Vector3(.05f,3.65f,14.3f),wall);
                    Box(t,"Side oak dado",new Vector3(x,.57f,z),new Vector3(.09f,1.14f,14.3f),"InteriorOak");
                    Box(t,"Side brass rail",new Vector3(x,1.17f,z),new Vector3(.12f,.035f,14.3f),"DetailedBrass");
                    Box(t,"Side skirting",new Vector3(x,.08f,z),new Vector3(.14f,.16f,14.3f),"InteriorOak");
                }
            foreach(float z in new[]{south,north})
            {
                Box(t,"Oak dado",new Vector3(12,.57f,z),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,1.14f,.10f),"InteriorOak");
                Box(t,"Brass rail",new Vector3(12,1.17f,z-.02f),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,.035f,.13f),"DetailedBrass");
                Box(t,"Skirting",new Vector3(12,.08f,z),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,.16f,.16f),"InteriorOak");
                Box(t,"Cove edge",new Vector3(12,4.66f,z),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,.16f,.28f),"InteriorIvory");
                Box(t,"Indirect cove light",new Vector3(12,4.71f,z>11 ? z-.2f:z+.2f),new Vector3(17.6f,.035f,.06f),"WarmGlow");
                for(float x=3.75f;x<21;x+=1.5f)
                    Box(t,"Dado shadow seam",new Vector3(x,.58f,z>11 ? z-.06f:z+.06f),new Vector3(.018f,1.05f,.015f),"InteriorCharcoal");
            }
            // Three generous recessed windows replace the old flat scenery stickers.
            foreach(float x in new[]{6f,12f,18f}) PremiumWindow(t,x,accent);
            Box(t,"Solid wall beneath clerestory",new Vector3(12,1.68f,north),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,3.36f,.12f),wall);
            foreach(float x in new[]{3.4f,9,15,20.6f})
                Box(t,"Window wall pier",new Vector3(x,4,north),new Vector3(x==9 || x==15 ? 1.3f:.8f,1.5f,.12f),wall);
            Box(t,"Window wall header",new Vector3(12,4.68f,north),new Vector3(FruitFlyParenting.Room.RoomArt.InteriorWidth,.25f,.12f),wall);
            foreach(float x in new[]{3.1f,20.9f})
            {
                foreach(float z in new[]{9.4f,12.6f})Box(t,"Oak door jamb",new Vector3(x,1.8f,z),new Vector3(.22f,3.6f,.18f),"InteriorOak");
                Box(t,"Oak door header",new Vector3(x,3.65f,11),new Vector3(.22f,.24f,3.4f),"InteriorOak");
            }
            // Wall zones provide their own floor finish and task lighting.
            if(stage==LifeStage.Infant || stage==LifeStage.Childhood)
                foreach(float x in new[]{7.5f,16.5f})Pendant(t,new Vector3(x,4.7f,17));
            foreach(float z in new[]{3f,19f})foreach(float x in new[]{7.5f,16.5f})
            {
                var fixture=new GameObject("Soft interior fill");fixture.transform.SetParent(t,false);
                fixture.transform.localPosition=new Vector3(x,3.7f,z);
                var light=fixture.AddComponent<Light>();light.type=LightType.Point;light.range=19;
                light.intensity=stage==LifeStage.Adolescence ? .65f:1.25f;
                light.color=stage==LifeStage.Adolescence ? new Color(.72f,.83f,1):new Color(1,.94f,.83f);light.shadows=LightShadows.None;
            }
            foreach(float x in new[]{3.5f,20.5f})
                Box(t,"Ceiling perimeter",new Vector3(x,4.73f,11),new Vector3(.06f,.045f,31.4f),"WarmGlow");
            CentralFurniture(t,stage);
            foreach(var p in new[]{new Vector3(3.7f,0,-3.7f),new Vector3(20.25f,0,-3.7f),new Vector3(3.7f,0,25.5f),new Vector3(20.25f,0,25.5f)})
                WallFurniture(t,"pottedPlant",p,1.05f);
            ExteriorGarden(t,stage);
            CombineBoxes(root);Save(root,"Decor/"+stage);
        }

        static void Pendant(Transform parent,Vector3 at)
        {
            Shape(parent,"Pendant rose",PrimitiveType.Cylinder,at,new Vector3(.3f,.045f,.3f),"DetailedBrass");
            Shape(parent,"Pendant cord",PrimitiveType.Cylinder,at+Vector3.down*.45f,new Vector3(.025f,.4f,.025f),"InteriorCharcoal");
            Shape(parent,"Linen pendant shade",PrimitiveType.Cylinder,at+Vector3.down*.88f,new Vector3(1.15f,.19f,1.15f),"InteriorLinen");
            Shape(parent,"Pendant diffuser",PrimitiveType.Cylinder,at+Vector3.down*1.075f,new Vector3(1.05f,.012f,1.05f),"WarmGlow");
        }
        static void PremiumWindow(Transform t,float x,string accent)
        {
            foreach(float dx in new[]{-2.3f,2.3f})Box(t,"Deep window reveal",new Vector3(x+dx,4,26.82f),new Vector3(.18f,1.35f,.4f),"InteriorIvory");
            Box(t,"High window ledge",new Vector3(x,3.38f,26.7f),new Vector3(4.8f,.10f,.4f),"InteriorIvory");
            foreach(float dx in new[]{-2.13f,0,2.13f})Box(t,"Bronze window frame",new Vector3(x+dx,4,26.98f),new Vector3(.065f,1.25f,.08f),"DetailedBrass");
            foreach(float y in new[]{3.4f,4.6f})Box(t,"Bronze window frame",new Vector3(x,y,26.98f),new Vector3(4.3f,.07f,.08f),"DetailedBrass");
            Box(t,"Rolled linen blind",new Vector3(x,4.53f,26.6f),new Vector3(4.25f,.14f,.15f),"InteriorLinen");
        }
        static void FramedArt(Transform t,float x,float z,string accent)
        {
            Box(t,"Gallery oak frame",new Vector3(x,2.65f,z),new Vector3(2.35f,1.65f,.085f),"InteriorOak");
            Box(t,"Gallery linen mount",new Vector3(x,2.65f,z+.05f),new Vector3(2.18f,1.48f,.018f),"InteriorIvory");
            Box(t,"Abstract landscape",new Vector3(x,2.45f,z+.065f),new Vector3(1.8f,.5f,.012f),accent);
            Shape(t,"Abstract sun",PrimitiveType.Sphere,new Vector3(x+.4f,2.93f,z+.08f),new Vector3(.43f,.43f,.015f),"Ochre");
        }
        static void ExteriorGarden(Transform t,LifeStage stage)
        {
            Box(t,"Garden ground",new Vector3(12,-.09f,36),new Vector3(40,.1f,18),"Grass");
            Box(t,"Distant landscape",new Vector3(12,6,45),new Vector3(55,20,.15f),"ExteriorHaze");
            Box(t,"Terrace paving",new Vector3(12,-.025f,29.1f),new Vector3(28,.045f,4.2f),"Tile");
            for(int i=0;i<8;i++)
            {
                Shape(t,"Soft distant canopy",PrimitiveType.Sphere,new Vector3(-3+i*4.5f,2.3f,36+(i%3)*2.3f),new Vector3(5,3.5f,4),"SoftGreen");
            }
            for(int i=0;i<5;i++)Box(t,"Garden stepping stone",new Vector3(3+i*4.5f,.01f,30.5f),new Vector3(1.6f,.04f,1.2f),"InteriorIvory");
        }
    }
}
