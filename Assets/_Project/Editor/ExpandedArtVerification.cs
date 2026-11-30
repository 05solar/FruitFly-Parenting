using System.IO;
using System.Linq;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Room;
using FruitFlyParenting.Fly;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace FruitFlyParenting.Editor
{
    public static class ExpandedArtVerification
    {
        public static void Prepare()
        {
            RoomArtSetup.Build();RoomArtVerification.Verify();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/06_MiddleAge.unity");
            var ending=Object.FindAnyObjectByType<FruitFlyParenting.Ending.MiddleAgeRoomController>();
            RoomArt.ApplyEnding(ending.transform);
            foreach(var actor in ending.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Adult Child" || t.name=="Companion Left" || t.name=="Companion Right").ToArray())
                FlyCharacterArt.InstallEnding(actor.gameObject);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.25f,.22f,.24f);
            var endingCamera=new GameObject("Ending room review").AddComponent<Camera>();
            endingCamera.transform.position=ending.transform.TransformPoint(new Vector3(9,2.3f,7.5f));
            endingCamera.transform.LookAt(ending.transform.TransformPoint(new Vector3(12,1.8f,16)));endingCamera.fieldOfView=72;
            PlayerCharacterSetup.Capture(endingCamera,"Logs/RoomArt/06_MiddleAge.png",1600,900);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/01_Infant.unity");
            foreach(var flow in Object.FindObjectsByType<RoomTransitionController>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var corridor=flow.Corridor;corridor.gameObject.SetActive(true);corridor.SetRoute(flow.Route);
                var camera=new GameObject("Corridor review camera").AddComponent<Camera>();
                camera.transform.position=corridor.transform.TransformPoint(new Vector3(.6f,1.5f,0));
                camera.transform.LookAt(corridor.transform.TransformPoint(new Vector3(12,1.65f,0)));
                camera.fieldOfView=72;camera.nearClipPlane=.04f;
                PlayerCharacterSetup.Capture(camera,"Logs/RoomArt/corridor-"+flow.Route.toStage+".png");Object.DestroyImmediate(camera.gameObject);
                foreach(var collider in corridor.transform.Find(CorridorArt.RootName).GetComponentsInChildren<Collider>())
                {
                    var c=corridor.transform.InverseTransformPoint(collider.bounds.center);
                    if(Mathf.Abs(c.z)-collider.bounds.extents.z<1.3f)throw new System.Exception("Corridor decoration obstructs accessible lane");
                }
                corridor.gameObject.SetActive(false);
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
            var sun=new GameObject("Growth review light").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(45,-30,0);
            int index=0;
            foreach(var stage in new[]{LifeStage.Infant,LifeStage.Childhood,LifeStage.Adolescence,LifeStage.YoungAdult,LifeStage.MiddleAge})
            {
                var prefab=Resources.Load<GameObject>("FlyCharacter/"+stage);var model=Object.Instantiate(prefab);
                float original=stage==LifeStage.Infant ? .65f:stage==LifeStage.Childhood ? .75f:stage==LifeStage.Adolescence ? .82f:.9f;
                model.transform.localScale*=FlyCharacterArt.BodyLength(stage,0)/original;
                model.transform.position=new Vector3((4-index++)*2.7f,0,0);model.transform.rotation=Quaternion.Euler(0,-20,0);
            }
            var review=new GameObject("Growth camera").AddComponent<Camera>();review.transform.position=new Vector3(5.4f,5.2f,13);review.transform.LookAt(new Vector3(5.4f,.6f,0));review.fieldOfView=58;
            review.clearFlags=CameraClearFlags.SolidColor;review.backgroundColor=new Color(.16f,.20f,.23f);
            review.orthographic=true;review.orthographicSize=2.5f;
            PlayerCharacterSetup.Capture(review,"Logs/RoomArt/fly-growth.png",1800,600);
            Debug.Log("EXPANDED_ART_VERIFIED: four room themes, four furnished corridors, continuous fly growth.");
        }
    }
}
