using System;
using System.IO;
using System.Linq;
using FruitFlyParenting.Room;
using FruitFlyParenting.Corridor;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace FruitFlyParenting.Editor
{
    public static class PremiumInteriorVerification
    {
        public static void RefreshAndBuild()
        {
            RoomArtSetup.RefreshPremiumInteriors();
            DesktopBuildSetup.BuildConsoleGrip();
        }
        public static void ReviewAndBuild()
        {
            Review();
            DesktopBuildSetup.BuildConsoleGrip();
        }
        public static void PrepareAndReview()
        {
            RoomArtSetup.Build();
            Review();
        }
        public static void Review()
        {
            ShaderUtil.allowAsyncCompilation=false;
            Directory.CreateDirectory("Logs/PremiumInterior");
            var report=new System.Collections.Generic.List<string>();
            var stageModels=new System.Collections.Generic.Dictionary<LifeStage,System.Collections.Generic.HashSet<string>>();
            var compositions=new System.Collections.Generic.Dictionary<string,string>();
            Directory.CreateDirectory("Logs/RoleFurniture");
            foreach(string scene in new[]{"01_Infant","03_Childhood","04_Adolescence","05_YoungAdult"})
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+scene+".unity");
                var room=Object.FindObjectsByType<RoomController>().First(r=>r.gameObject.activeInHierarchy);
                RoomArt.Apply(room);
                Physics.SyncTransforms();
                var floor=room.transform.Find("Floor").GetComponent<BoxCollider>().bounds;
                if(Mathf.Abs(floor.size.z-RoomArt.InteriorDepth)>.01f || Mathf.Abs(floor.size.x-RoomArt.InteriorWidth)>.01f)throw new Exception("Wrong room footprint: "+scene+" "+floor.size);
                var art=room.transform.Find(RoomArt.RootName);
                foreach(var table in art.GetComponentsInChildren<Transform>().Where(t=>(t.name=="table" || t.name=="tableCloth" || t.name=="desk" || t.name=="deskCorner") && t.parent.name.Contains("_")))
                {
                    var tb=RenderedBounds(table);float height=tb.size.y;
                    foreach(Transform seat in table.parent)
                    {
                        if(!new[]{"chair","chairCushion","chairDesk","stoolBar","chairModernCushion"}.Contains(seat.name))continue;
                        string id=seat.GetChild(0).name;float fraction=RoomArtSetup.RoleSeatFraction(id);
                        float seatHeight=RenderedBounds(seat).size.y*fraction;
                        if(seatHeight/height<.55f || seatHeight/height>.65f)throw new Exception("Wrong seat/table proportion: "+table.parent.name+" "+seatHeight/height);
                        report.Add(table.parent.name+": table "+height.ToString("F2")+"m / seat "+seatHeight.ToString("F2")+"m");
                    }
                }
                var modelIds=new System.Collections.Generic.HashSet<string>(art.GetComponentsInChildren<MeshFilter>()
                    .Select(f=>AssetDatabase.GetAssetPath(f.sharedMesh))
                    .Where(p=>p.Contains("/DetailedFurniture/")).Select(Path.GetFileNameWithoutExtension));
                stageModels[room.Stage]=modelIds;
                report.Add(room.Stage+" models: "+string.Join(", ",modelIds.OrderBy(x=>x)));
                foreach(var model in art.GetComponentsInChildren<Transform>().Where(t=>t.name=="desk" || t.name=="deskCorner" || t.name.StartsWith("bookcase") || t.name=="cabinetBedDrawer"))
                {
                    // Source furniture fronts were visually verified as +Z. Cabinet
                    // doors and desk knee space must agree with the bay's aisle direction.
                    if(model.childCount==0)continue;
                    var mesh=model.GetComponentInChildren<MeshFilter>();
                    if(mesh==null || !AssetDatabase.GetAssetPath(mesh.sharedMesh).Contains("/DetailedFurniture/"))continue;
                    Vector3 sourceFront=model.GetChild(0).name.Contains("wooden_display_shelves_01") ? Vector3.left:Vector3.forward;
                    if(Vector3.Dot(model.GetChild(0).TransformDirection(sourceFront),model.TransformDirection(Vector3.back))<.99f)
                        throw new Exception("Furniture usable front faces its wall: "+model.name+" in "+scene);
                }
                if(modelIds.Count<3)
                    throw new Exception("Detailed furniture missing in "+scene);
                foreach(var slot in room.ItemSlots)
                {
                    var at=room.transform.InverseTransformPoint(slot.transform.position);
                    if(at.x>RoomArt.WestWallX+3 && at.x<RoomArt.EastWallX-3 && at.z>0 && at.z<23)throw new Exception("Activity furniture remains in the centre: "+slot.ItemId);
                    var piece=art.Find(slot.ItemId+"(Clone)");
                    var bounds=RenderedBounds(piece);
                    var min=room.transform.InverseTransformPoint(bounds.min);
                    var max=room.transform.InverseTransformPoint(bounds.max);
                    if(min.x<RoomArt.WestWallX || max.x>RoomArt.EastWallX || min.z<RoomArt.SouthWallZ || max.z>RoomArt.NorthWallZ)
                        throw new Exception("Furniture crosses the narrowed walls: "+slot.ItemId);
                    string signature=string.Join("|",piece.GetComponentsInChildren<MeshFilter>().Select(f=>
                        AssetDatabase.GetAssetPath(f.sharedMesh)+":"+f.sharedMesh.name+":"+
                        (piece.worldToLocalMatrix*f.transform.localToWorldMatrix).ToString("F2")).OrderBy(s=>s));
                    if(compositions.TryGetValue(signature,out var duplicate))throw new Exception("Duplicate activity composition: "+duplicate+" / "+slot.ItemId);
                    compositions.Add(signature,slot.ItemId);
                }
                // Bake the same physical shapes used at runtime, then check every interaction.
                foreach(var obstacle in room.GetComponentsInChildren<NavMeshObstacle>())
                {
                    var mod=obstacle.GetComponent<NavMeshModifier>() ?? obstacle.gameObject.AddComponent<NavMeshModifier>();
                    mod.overrideArea=true;mod.area=1;obstacle.enabled=false;
                }
                var surface=room.GetComponent<NavMeshSurface>();surface.ignoreNavMeshObstacle=false;
                surface.minRegionArea=8;surface.overrideTileSize=true;surface.tileSize=512;
                Physics.SyncTransforms();surface.BuildNavMesh();
                Vector3 start=room.transform.TransformPoint(new Vector3(12,0,9));
                if(!NavMesh.SamplePosition(start,out var startHit,2,NavMesh.AllAreas))throw new Exception("Start is off NavMesh: "+scene);
                foreach(var slot in room.ItemSlots)
                {
                    if(!slot.TryGetNavigationPoint(startHit.position,surface.agentTypeID,out var goal))throw new Exception("Unreachable furniture: "+slot.ItemId);
                    var path=new NavMeshPath();
                    if(!NavMesh.CalculatePath(startHit.position,goal,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
                        throw new Exception("Disconnected furniture: "+slot.ItemId);
                }
                foreach(float x in new[]{.6f,23.4f})
                {
                    var path=new NavMeshPath();
                    if(!NavMesh.CalculatePath(startHit.position,room.transform.TransformPoint(new Vector3(x,0,11)),NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
                        throw new Exception("Door inaccessible: "+scene);
                }
                RoomAtmosphere.ApplyLighting(room.Stage,0);
                foreach(var c in Object.FindObjectsByType<Camera>())c.enabled=false;
                var camera=new GameObject("Interior review").AddComponent<Camera>();
                camera.transform.position=room.transform.TransformPoint(new Vector3(5.4f,2.2f,10));
                camera.transform.LookAt(room.transform.TransformPoint(new Vector3(14,1.8f,21)));
                camera.fieldOfView=75;camera.nearClipPlane=.05f;camera.farClipPlane=100;
                PlayerCharacterSetup.Capture(camera,"Logs/PremiumInterior/"+scene+"-wide.png",1600,1000);
                camera.transform.position=room.transform.TransformPoint(new Vector3(12,1.2f,9));
                camera.transform.LookAt(room.transform.TransformPoint(new Vector3(12,1.2f,23)));
                camera.fieldOfView=75;
                PlayerCharacterSetup.Capture(camera,"Logs/PremiumInterior/"+scene+"-seated.png",1600,1000);
                if(room.Stage==LifeStage.Adolescence || room.Stage==LifeStage.YoungAdult)
                {
                    Vector3[] views={new Vector3(9.8f,1.6f,20),new Vector3(12,1.6f,2),new Vector3(9,1.6f,7),new Vector3(15,1.6f,7)};
                    Vector3[] targets={new Vector3(9.8f,1.3f,26),new Vector3(12,1.3f,-4),new Vector3(4,1.3f,7),new Vector3(20,1.3f,7)};
                    for(int i=0;i<views.Length;i++)
                    {
                        camera.transform.position=room.transform.TransformPoint(views[i]);camera.transform.LookAt(room.transform.TransformPoint(targets[i]));
                        PlayerCharacterSetup.Capture(camera,"Logs/PremiumInterior/"+scene+"-wall-"+i+".png",1200,800);
                    }
                }
                string detailId=room.Stage==LifeStage.Infant ? "infant_bed":room.Stage==LifeStage.YoungAdult ? "youngadult_dinner":null;
                if(detailId!=null)
                {
                    var piece=art.Find(detailId+"(Clone)");
                    camera.transform.position=piece.position+piece.rotation*new Vector3(1.9f,1.6f,-2.8f);
                    camera.transform.LookAt(RenderedBounds(piece).center);camera.fieldOfView=55;
                    PlayerCharacterSetup.Capture(camera,"Logs/PremiumInterior/furniture-"+detailId+".png",1400,900);
                }
                foreach(var slot in room.ItemSlots)
                {
                    var piece=art.Find(slot.ItemId+"(Clone)");var bounds=RenderedBounds(piece);
                    float distance=Mathf.Max(bounds.size.x,bounds.size.z,bounds.size.y)*1.25f;
                    camera.transform.position=bounds.center+piece.rotation*new Vector3(distance*.45f,distance*.42f,-distance);
                    camera.transform.LookAt(bounds.center);camera.fieldOfView=50;
                    PlayerCharacterSetup.Capture(camera,"Logs/RoleFurniture/"+slot.ItemId+".png",900,720);
                    report.Add(slot.ItemId+": distinct role composition; sources="+string.Join(",",piece.GetComponentsInChildren<MeshFilter>().Select(f=>AssetDatabase.GetAssetPath(f.sharedMesh)).Where(p=>p.Contains("/DetailedFurniture/")).Select(Path.GetFileNameWithoutExtension).Distinct()));
                }
                Object.DestroyImmediate(camera.gameObject);
                report.Add(scene+": "+RoomArt.InteriorWidth+"x"+RoomArt.InteriorDepth+"m; furniture inside walls; "+room.ItemSlots.Count+" reachable items; both entrance recesses and doors reachable.");
            }
            if(compositions.Count!=47)throw new Exception("Missing activity furniture profiles: "+compositions.Count);
            report.Add("47 distinct activity compositions; shared accessories and matching dining seats are allowed.");
            ReviewEnding();
            ReviewCorridor(report);
            File.WriteAllLines("Logs/PremiumInterior/validation.txt",report);
            // Reviews use temporary scene changes. Do not save the expanded shell back into scenes.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            Debug.Log("PREMIUM_INTERIORS_VERIFIED\n"+string.Join("\n",report));
        }
        static Bounds RenderedBounds(Transform model)
        {var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);return bounds;}
        static void ReviewCorridor(System.Collections.Generic.List<string> report)
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/05_YoungAdult.unity");
            var corridor=Object.FindObjectsByType<CorridorShell>(FindObjectsInactive.Include).First();
            corridor.transform.SetParent(null,true);corridor.gameObject.SetActive(true);
            foreach(var light in Object.FindObjectsByType<Light>())light.enabled=false;
            CorridorArt.Apply(corridor,LifeStage.MiddleAge);
            foreach(var camera in Object.FindObjectsByType<Camera>())camera.enabled=false;
            var view=new GameObject("Corridor review").AddComponent<Camera>();view.fieldOfView=72;view.nearClipPlane=.05f;
            view.transform.position=corridor.transform.TransformPoint(new Vector3(.6f,1.25f,0));
            view.transform.LookAt(corridor.transform.TransformPoint(new Vector3(12,1.45f,0)));
            PlayerCharacterSetup.Capture(view,"Logs/PremiumInterior/corridor-refined.png",1600,1000);
            var decor=corridor.transform.Find(CorridorArt.RootName);long triangles=0;
            foreach(var filter in decor.GetComponentsInChildren<MeshFilter>())for(int i=0;i<filter.sharedMesh.subMeshCount;i++)triangles+=filter.sharedMesh.GetIndexCount(i)/3;
            report.Add("Refined corridor decorative mesh triangles: "+triangles);
            Object.DestroyImmediate(view.gameObject);
        }
        static void ReviewEnding()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/06_MiddleAge.unity");
            var ending=Object.FindAnyObjectByType<FruitFlyParenting.Ending.MiddleAgeRoomController>();
            RoomArt.ApplyEnding(ending.transform);
            foreach(var light in Object.FindObjectsByType<Light>())
            {
                if(!light.transform.IsChildOf(ending.transform))light.enabled=false;
                else if(light.name=="Living Room Light") {light.intensity=.6f;light.transform.localPosition=new Vector3(12,3.8f,15);}
            }
            var cue=ending.gameObject.AddComponent<FruitFlyParenting.Ending.EndingArrivalCue>();
            cue.Initialize(AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/NotoSansCJKkr-Regular.otf"));
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.012f,.015f,.02f);
            RenderSettings.reflectionIntensity=.08f;
            foreach(var c in Object.FindObjectsByType<Camera>())c.enabled=false;
            var camera=new GameObject("Ending lighting review").AddComponent<Camera>();
            camera.transform.position=ending.transform.TransformPoint(new Vector3(6,1.6f,7));
            camera.transform.LookAt(ending.transform.TransformPoint(new Vector3(12,.7f,12)));
            camera.fieldOfView=72;camera.nearClipPlane=.05f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var label=ending.GetComponentsInChildren<Canvas>().First(c=>c.name=="Stand in the light");
            label.transform.rotation=Quaternion.LookRotation(label.transform.position-camera.transform.position);
            PlayerCharacterSetup.Capture(camera,"Logs/PremiumInterior/06_MiddleAge-arrival.png",1600,1000);
            camera.transform.position=ending.transform.TransformPoint(new Vector3(12,2,12));
            camera.transform.LookAt(ending.transform.TransformPoint(new Vector3(10,1.5f,21)));
            foreach(var light in ending.GetComponentsInChildren<Light>())if(light.name=="Living Room Light")light.intensity=5;
            cue.Complete();
            PlayerCharacterSetup.Capture(camera,"Logs/PremiumInterior/06_MiddleAge-furniture.png",1600,1000);
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
