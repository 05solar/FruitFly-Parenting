using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FruitFlyParenting.Editor
{
    public static class FurnitureFacingReview
    {
        public static void PrepareAndCapture() { RoomArtSetup.Build();Capture(); }
        public static void Capture()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            ShaderUtil.allowAsyncCompilation=false;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=Color.white*.7f;
            var light=new GameObject("Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;
            light.transform.rotation=Quaternion.Euler(45,-30,0);
            var camera=new GameObject("Camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.3f,.33f,.36f);
            Directory.CreateDirectory("Logs/FurnitureFacing");
            foreach(string id in new[]{"SchoolChair_01","mid_century_lounge_chair","metal_office_desk","modern_wooden_cabinet","vintage_day_bed","sofa_02","drawer_cabinet","painted_wooden_bench","laptop","computerScreen","Arcade","Goal","Sofa_01","Rockingchair_01","vintage_cabinet_01"})
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/ThirdParty/DetailedFurniture/"+id+"/"+id+".obj") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/ThirdParty/KenneyFurniture/"+id+".fbx") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/ThirdParty/ActivityProps/"+id+".obj");
                if(asset==null)continue;
                var model=Object.Instantiate(asset);var rs=model.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;
                foreach(var r in rs)b.Encapsulate(r.bounds);
                float extent=Mathf.Max(b.size.x,b.size.y,b.size.z);
                foreach(int side in new[]{-1,1})
                {
                    camera.transform.position=b.center+new Vector3(extent*.7f,extent*.45f,side*extent*1.7f);
                    if(id=="Arcade")camera.transform.position=b.center+new Vector3(side*extent*1.7f,extent*.45f,extent*.7f);
                    camera.transform.LookAt(b.center);camera.fieldOfView=48;
                    PlayerCharacterSetup.Capture(camera,"Logs/FurnitureFacing/"+id+(side<0 ? "-minus":"-plus")+(id=="Arcade" ? "X":"Z")+".png",480,400);
                }
                Object.DestroyImmediate(model);
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }
    }
}
