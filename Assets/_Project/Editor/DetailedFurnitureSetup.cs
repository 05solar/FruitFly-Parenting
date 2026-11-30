using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FruitFlyParenting.Editor
{
    public static partial class RoomArtSetup
    {
        const string DetailedSource="Assets/_Project/Art/ThirdParty/DetailedFurniture/";
        [Serializable] class DetailedCatalog { public DetailedModelEntry[] models; }
        [Serializable] class DetailedModelEntry { public string id; public int triangles; public DetailedSurface[] materials; }
        [Serializable] class DetailedSurface { public string name,albedo,normal,metalSmooth,occlusion; }

        static void PrepareDetailedFurniture()
        {
            var catalog=JsonUtility.FromJson<DetailedCatalog>(File.ReadAllText(DetailedSource+"catalog.json"));
            foreach(var model in catalog.models)
            {
                string directory=DetailedSource+model.id+"/";
                foreach(var surface in model.materials)
                    DetailedMaterial(surface.name,directory,surface.albedo,surface.normal,surface.metalSmooth,surface.occlusion,Color.white);
                var importer=(ModelImporter)AssetImporter.GetAtPath(directory+model.id+".obj");
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
                importer.importNormals=ModelImporterNormals.Import;
                importer.importTangents=ModelImporterTangents.CalculateMikk;
                importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;
                importer.addCollider=false;importer.isReadable=false;
                importer.SaveAndReimport();
                foreach(var surface in model.materials)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),surface.name),Materials[surface.name]);
                importer.SaveAndReimport();
            }
            var fabric=DetailedMaterial("DetailedWeave",DetailedSource+"fabric_pattern_05/","diff.jpg","nor_gl.jpg","metal_smooth.png",null,Hex("D8D3C4"));
            fabric.SetTextureScale("_BaseMap",new Vector2(4,4));
            fabric.SetFloat("_BumpScale",.55f);
            MakeMaterial("DetailedBrass",Hex("B59457")).SetFloat("_Metallic",.75f);
            Materials["DetailedBrass"].SetFloat("_Smoothness",.55f);
            MakeMaterial("DetailedCeramic",Hex("DCD4C6")).SetFloat("_Smoothness",.38f);
            MakeMaterial("DetailedInk",Hex("34474A"));
        }

        static Texture2D DetailedTexture(string path,bool normal,bool linear)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new InvalidOperationException("Missing PBR texture: "+path);
            importer.textureType=normal ? TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!linear;importer.maxTextureSize=1024;
            importer.mipmapEnabled=true;importer.anisoLevel=4;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material DetailedMaterial(string name,string directory,string albedo,string normal,string metalSmooth,string occlusion,Color tint)
        {
            var mat=MakeMaterial(name,tint);
            mat.enableInstancing=true;
            mat.SetTexture("_BaseMap",DetailedTexture(directory+albedo,false,false));
            mat.SetTexture("_BumpMap",DetailedTexture(directory+normal,true,true));
            mat.SetTexture("_MetallicGlossMap",DetailedTexture(directory+metalSmooth,false,true));
            mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_BumpScale",1);mat.SetFloat("_Smoothness",1);
            mat.SetFloat("_SmoothnessTextureChannel",0);
            if(occlusion!=null)
            {
                mat.SetTexture("_OcclusionMap",DetailedTexture(directory+occlusion,false,true));
                mat.EnableKeyword("_OCCLUSIONMAP");mat.SetFloat("_OcclusionStrength",.8f);
            }
            EditorUtility.SetDirty(mat);return mat;
        }

        static bool IsDetailedRoom(Transform parent)
        {
            var name=parent.root.name;
            return name=="YoungAdult" || name=="MiddleAge" || name.StartsWith("youngadult_") ||
                name=="adolescence_parents" || name=="adolescence_counsel";
        }

        static string DetailedModel(string name,Transform parent)
        {
            if(!IsDetailedRoom(parent))return null;
            string id=null;
            switch(name)
            {
                case "chairCushion":case "chairModernCushion":case "chairRounded":case "loungeChair":
                case "loungeChairRelax":case "loungeDesignChair":case "chair":case "chairDesk":
                    id="modern_arm_chair_01";break;
                case "tableCoffee":case "tableCoffeeGlass":id="modern_coffee_table_01";break;
                case "table":case "desk":case "deskCorner":id="dining_table";break;
                case "cabinetTelevisionDoors":case "bookcaseClosedWide":
                case "bookcaseOpenLow":id="modern_wooden_cabinet";break;
                case "loungeSofaLong":case "loungeDesignSofa":id="sofa_02";break;
            }
            return id==null ? null:DetailedSource+id+"/"+id+".obj";
        }

        static void DetailedTabletop(Transform parent,Vector3 at)
        {
            // Small repeated props use shared materials and are included in the bay bounds.
            var tray=Shape(parent,"Brass tray",PrimitiveType.Cylinder,at+new Vector3(0,.015f,0),new Vector3(.28f,.012f,.2f),"DetailedBrass");
            for(int i=0;i<2;i++)
            {
                var cup=Shape(parent,"Ceramic cup",PrimitiveType.Cylinder,at+new Vector3(-.065f+i*.13f,.065f,0),new Vector3(.07f,.045f,.07f),"DetailedCeramic");
                Shape(parent,"Coffee surface",PrimitiveType.Cylinder,at+new Vector3(-.065f+i*.13f,.111f,0),new Vector3(.055f,.001f,.055f),"Walnut");
            }
        }
    }
}
