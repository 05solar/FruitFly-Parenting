using System;
using System.IO;
using System.Linq;
using FruitFlyParenting.Room;
using FruitFlyParenting.Ending;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FruitFlyParenting.Editor
{
    public static class DetailedFurnitureVerification
    {
        [MenuItem("Fruit Fly Parenting/Art/Prepare Detailed Furniture")]
        public static void Prepare()
        {
            RoomArtSetup.Build();
            RoomArtVerification.Verify();
            Capture();
        }

        public static void PrepareAndBuild()
        {
            Prepare();
            DesktopBuildSetup.BuildDetailedFurniture();
        }

        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;
            Directory.CreateDirectory("Logs/DetailedFurniture");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/05_YoungAdult.unity");
            var room=Object.FindObjectsByType<RoomController>(FindObjectsSortMode.None).First(r=>r.gameObject.activeInHierarchy);
            RoomArt.Apply(room);RoomAtmosphere.ApplyLighting(room.Stage,0);
            Review(room.transform,new Vector3(2.7f,2.3f,10.5f),new Vector3(12,1.4f,17),"youngadult-room",75);
            foreach(var id in new[]{"youngadult_dinner","youngadult_letter","youngadult_interview"})
            {
                var prop=room.transform.Find(RoomArt.RootName).Find(id+"(Clone)");
                Review(room.transform,room.transform.InverseTransformPoint(prop.position+prop.rotation*new Vector3(1.8f,3.4f,-3.0f)),
                    room.transform.InverseTransformPoint(prop.position+Vector3.up*.8f),id,48);
            }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/06_MiddleAge.unity");
            var ending=Object.FindAnyObjectByType<MiddleAgeRoomController>();
            RoomArt.ApplyEnding(ending.transform);
            // Capture the authored room without changing the ending's runtime light transitions.
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.36f,.32f,.28f);
            Review(ending.transform,new Vector3(10,2.7f,7.5f),new Vector3(10,1.4f,16),"middleage-room",72);
            Review(ending.transform,new Vector3(4.7f,2.2f,10.3f),new Vector3(7,1,15),"middleage-seating",52);
            var art=ending.transform.Find(RoomArt.RootName);
            int textured=0;
            foreach(var renderer in art.GetComponentsInChildren<Renderer>())
                foreach(var material in renderer.sharedMaterials)
                {
                    if(material==null || material.shader.name!="Universal Render Pipeline/Lit")throw new Exception("Invalid detailed furniture material");
                    if(material.name.StartsWith("modern_") || material.name.StartsWith("sofa_") || material.name.StartsWith("dining_table"))
                    {
                        foreach(string map in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_OcclusionMap"})
                            if(material.GetTexture(map)==null)throw new Exception("Missing PBR map: "+material.name+" / "+map);
                        textured++;
                    }
                }
            if(textured<5)throw new Exception("Detailed ending furniture missing");
            File.WriteAllText("Logs/DetailedFurniture/verification.txt","47 activity bays: bounds, collisions, navigation obstacles, idempotence and URP materials checked.\nEnding PBR surfaces: "+textured+"\nSix screenshot views captured; actual HMD performance not measured.\n");
            Debug.Log("DETAILED_FURNITURE_VERIFIED: "+textured+" ending PBR surfaces");
        }

        static void Review(Transform room,Vector3 eye,Vector3 look,string name,float fov)
        {
            foreach(var old in Object.FindObjectsByType<Camera>())old.enabled=false;
            var camera=new GameObject("Furniture review camera").AddComponent<Camera>();
            camera.transform.position=room.TransformPoint(eye);camera.transform.LookAt(room.TransformPoint(look));
            camera.fieldOfView=fov;camera.nearClipPlane=.04f;
            PlayerCharacterSetup.Capture(camera,"Logs/DetailedFurniture/"+name+".png",1600,900);
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
