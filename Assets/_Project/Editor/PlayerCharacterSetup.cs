using System;
using System.IO;
using System.Linq;
using FruitFlyParenting.Wheelchair;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FruitFlyParenting.Editor
{
    public static class PlayerCharacterSetup
    {
        const string Root = "Assets/_Project/Resources/PlayerCharacter/";
        [Serializable] class Data { public Bone[] bones; public Part[] meshes; public Surface[] materials; }
        [Serializable] class Bone { public string name; public int parent; public Vector3 position, up, forward; }
        [Serializable] class Part { public string name; public int material; public Vector3[] vertices, normals; public int[] triangles, joints; public float[] weights; }
        [Serializable] class Surface { public string name; public float[] color; }

        [MenuItem("Fruit Fly Parenting/Art/Prepare Seated Player Character")]
        public static void Build()
        {
            Directory.CreateDirectory(Root+"Meshes"); Directory.CreateDirectory(Root+"Materials"); AssetDatabase.Refresh();
            var data = JsonUtility.FromJson<Data>(File.ReadAllText("Assets/_Project/Art/ThirdParty/PlayerCharacter/character-import.json"));
            var root = new GameObject("Seated Player Character");
            var bones = data.bones.Select(b => new GameObject(b.name).transform).ToArray();
            for (int i=0;i<bones.Length;i++)
            {
                bones[i].SetParent(root.transform, false);
                bones[i].SetPositionAndRotation(data.bones[i].position, Quaternion.LookRotation(data.bones[i].forward,data.bones[i].up));
            }
            for(int i=0;i<bones.Length;i++) if(data.bones[i].parent>=0) bones[i].SetParent(bones[data.bones[i].parent],true);
            Transform Bone(string name) => bones.First(b=>b.name==name);
            // The source foot controls are independent IK controls; attach them to the shins for seated FK.
            foreach(string side in new[]{"L","R"}) Bone("Foot."+side).SetParent(Bone("LowerLeg."+side),true);
            var materials = data.materials.Select(s=>Material(s.name,s.color)).ToArray();
            foreach(var part in data.meshes)
            {
                string path=Root+"Meshes/"+part.name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool create=mesh==null;
                if(create)mesh=new Mesh();else mesh.Clear(false);
                // CopySerialized does not replace a Mesh's native vertex buffer reliably.
                // Write into the persistent mesh so both saved and GPU data match the topology.
                mesh.name=part.name;mesh.vertices=part.vertices;mesh.normals=part.normals;mesh.triangles=part.triangles;
                mesh.uv=part.vertices.Select(v=>new Vector2(Mathf.Atan2(v.z-.025f,v.x)/(2*Mathf.PI),v.y)).ToArray();
                mesh.RecalculateTangents();
                mesh.bindposes = bones.Select(b=>b.worldToLocalMatrix).ToArray();
                var weights=new BoneWeight[part.vertices.Length];
                for(int i=0;i<weights.Length;i++) weights[i]=new BoneWeight {
                    boneIndex0=part.joints[i*4],boneIndex1=part.joints[i*4+1],boneIndex2=part.joints[i*4+2],boneIndex3=part.joints[i*4+3],
                    weight0=part.weights[i*4],weight1=part.weights[i*4+1],weight2=part.weights[i*4+2],weight3=part.weights[i*4+3] };
                mesh.boneWeights=weights; mesh.RecalculateBounds();
                if(create)AssetDatabase.CreateAsset(mesh,path);else EditorUtility.SetDirty(mesh);
                var renderer=new GameObject(part.name).AddComponent<SkinnedMeshRenderer>();renderer.transform.SetParent(root.transform,false);
                renderer.sharedMesh=mesh;renderer.bones=bones;renderer.rootBone=Bone("Root");renderer.sharedMaterial=materials[part.material];
                renderer.updateWhenOffscreen=true;renderer.quality=SkinQuality.Bone4;
            }
            root.transform.localScale=Vector3.one*.86f;
            root.transform.position=new Vector3(0,.585f,-.055f)-Bone("UpperLeg.L").position+new Vector3(Bone("UpperLeg.L").position.x,0,0);
            // A slight lean reaches the console while the pelvis stays planted on the seat.
            Bone("Hips").rotation=Quaternion.AngleAxis(7,Vector3.right)*Bone("Hips").rotation;
            foreach(string side in new[]{"L","R"})
            {
                float x=side=="L" ? -.12f : .12f;
                var upper=Bone("UpperLeg."+side);var knee=Bone("LowerLeg."+side);var foot=Bone("Foot."+side);
                var footRotation=foot.rotation;
                SeatedPlayerCharacter.Aim(upper,knee,new Vector3(x,.565f,.33f));
                SeatedPlayerCharacter.Aim(knee,foot,new Vector3(x,.13f,.41f));
                foot.rotation=footRotation;
            }
            foreach(string side in new[]{"L","R"})
            {
                bool left=side=="L";var upper=Bone("UpperArm."+side);var lower=Bone("LowerArm."+side);var wrist=Bone("Wrist."+side);
                SeatedPlayerCharacter.SolveArm(upper,lower,wrist,left ? new Vector3(-.23f,.93f,.395f)+SeatedPlayerCharacter.ConsoleWristOffset : new Vector3(.28f,.875f,.315f),
                    new Vector3(left ? -.45f : .45f,.75f,.12f));
                if(left)
                {
                    PoseConsoleHand(wrist,Bone);
                    continue;
                }
                var finger=Bone("Middle3."+side);
                SeatedPlayerCharacter.Aim(wrist,finger,wrist.position+(left ? Vector3.forward : Vector3.left)*.12f);
                Vector3 curlAxis=left ? Vector3.right : Vector3.forward;
                foreach(string digit in new[]{"Index","Middle","Ring","Pinky"})
                    foreach(int joint in new[]{2,3})
                    {
                        var knuckle=Bone(digit+joint+"."+side);
                        knuckle.rotation=Quaternion.AngleAxis(joint==2 ? 50 : 60,curlAxis)*knuckle.rotation;
                    }
            }
            // Bake the transform into a container, leaving the runtime root at the chair origin.
            var container=new GameObject("SeatedPlayer");root.transform.SetParent(container.transform,true);
            var seated=container.AddComponent<SeatedPlayerCharacter>();
            seated.LeftUpperArm=Bone("UpperArm.L");seated.LeftForearm=Bone("LowerArm.L");seated.LeftWrist=Bone("Wrist.L");
            seated.RightUpperArm=Bone("UpperArm.R");seated.RightForearm=Bone("LowerArm.R");seated.RightWrist=Bone("Wrist.R");
            seated.LeftFoot=Bone("Foot.L");seated.RightFoot=Bone("Foot.R");
            seated.HeadRenderers=container.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Casual2_Head")).ToArray();
            PrefabUtility.SaveAsPrefabAsset(container,Root+"SeatedPlayer.prefab");Object.DestroyImmediate(container);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("SEATED_PLAYER_READY: refined Quaternius character, "+data.meshes.Sum(m=>m.triangles.Length/3)+" triangles, smooth skinned hands and separate first-person head.");
        }

        static void PoseConsoleHand(Transform wrist,Func<string,Transform> bone)
        {
            // Turn the palm toward the vertical shaft. Index is above pinky, rather than
            // spreading the fingers across the top cap. Only joint rotations are changed.
            Vector3 fingers=(bone("Middle2.L").position-wrist.position).normalized;
            Vector3 indexSide=bone("Index2.L").position-bone("Pinky2.L").position;
            Vector3 back=Vector3.Cross(fingers,indexSide).normalized;
            var sourceFrame=Quaternion.LookRotation(fingers,back);
            var gripFrame=Quaternion.LookRotation(Vector3.forward,Vector3.left);
            wrist.rotation=gripFrame*Quaternion.Inverse(sourceFrame)*wrist.rotation;
            foreach(string digit in new[]{"Index","Middle","Ring","Pinky"})
                foreach(int joint in new[]{2,3,4})
                {
                    var knuckle=bone(digit+joint+".L");
                    float curl=joint==2 ? 60:joint==3 ? 85:35;
                    knuckle.rotation=Quaternion.AngleAxis(curl,Vector3.up)*knuckle.rotation;
                }
            Vector3 pivot=new Vector3(-.23f,.93f,.395f);
            SeatedPlayerCharacter.Aim(bone("Thumb1.L"),bone("Thumb2.L"),pivot+new Vector3(.025f,.13f,-.015f));
            SeatedPlayerCharacter.Aim(bone("Thumb2.L"),bone("Thumb3.L"),pivot+new Vector3(.015f,.095f,.02f));
            var thumb=bone("Thumb3.L");thumb.rotation=Quaternion.AngleAxis(35,Vector3.up)*thumb.rotation;
        }

        static Material Material(string name,float[] rgba)
        {
            string path=Root+"Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null) {mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            Color color=new Color(rgba[0],rgba[1],rgba[2],rgba[3]).gamma;
            if(name=="LightBrown") ColorUtility.TryParseHtmlString("#548E8A",out color);
            if(name=="LightBlue") ColorUtility.TryParseHtmlString("#283D52",out color);
            bool cloth=name=="LightBrown" || name=="LightBlue";
            mat.SetColor("_BaseColor",color);mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",name.StartsWith("Skin") ? .34f : cloth ? .16f : .25f);
            if(cloth)
            {
                var texture=FabricTexture();mat.SetTexture("_BaseMap",texture);mat.SetTextureScale("_BaseMap",new Vector2(12,12));
                mat.SetColor("_SpecColor",new Color(.08f,.08f,.08f));
            }
            EditorUtility.SetDirty(mat);return mat;
        }

        static Texture2D FabricTexture()
        {
            const string path=Root+"Materials/WovenCotton.asset";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture!=null)return texture;
            texture=new Texture2D(64,64,TextureFormat.RGB24,true) { name="Woven cotton",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4 };
            var pixels=new Color[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float thread=((x/2+y/2)%2==0 ? .97f:.91f)+.015f*Mathf.Sin(x*Mathf.PI*.5f);
                pixels[y*64+x]=new Color(thread,thread,thread,1);
            }
            texture.SetPixels(pixels);texture.Apply(true,false);AssetDatabase.CreateAsset(texture,path);return texture;
        }

        public static void BuildAndReview()
        {
            Build();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            ShaderUtil.allowAsyncCompilation=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.68f,.72f);
            var light=new GameObject("Daylight").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;light.transform.rotation=Quaternion.Euler(45,-30,0);
            var chair=Object.Instantiate(Resources.Load<GameObject>("PlayerEquipment/PoweredChair"));
            var player=Object.Instantiate(Resources.Load<GameObject>("PlayerCharacter/SeatedPlayer"));
            var baton=Object.Instantiate(Resources.Load<GameObject>("PlayerEquipment/ElectricBaton"));
            baton.transform.SetPositionAndRotation(new Vector3(.23f,.87f,.28f),Quaternion.Euler(-27,-6,0));
            var seated=player.GetComponent<SeatedPlayerCharacter>();
            seated.Configure(null,chair.transform.Find("Left Console/Joystick Pivot"),baton.transform);seated.UpdatePose();
            var camera=new GameObject("Review camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.20f,.24f);camera.fieldOfView=38;
            camera.transform.position=new Vector3(-1.8f,1.45f,2.35f);camera.transform.LookAt(new Vector3(0,.72f,.08f));
            Capture(camera,"Logs/player-character-exterior.png");
            camera.transform.position=new Vector3(2.3f,1.1f,.7f);camera.transform.LookAt(new Vector3(0,.72f,.08f));
            Capture(camera,"Logs/player-character-side.png");
            camera.fieldOfView=34;
            camera.transform.position=new Vector3(-.62f,1.26f,.72f);camera.transform.LookAt(new Vector3(-.23f,1.015f,.39f));
            Capture(camera,"Logs/player-console-grip-close.png",1200,1000);
            camera.transform.position=new Vector3(-.05f,1.45f,.52f);camera.transform.LookAt(new Vector3(-.23f,1.015f,.39f));
            Capture(camera,"Logs/player-console-grip-top.png",1200,1000);
            var joystick=chair.transform.Find("Left Console/Joystick Pivot");
            joystick.localRotation=Quaternion.Euler(16,0,-16);seated.UpdatePose();
            Capture(camera,"Logs/player-console-grip-tilted.png",1200,1000);
            joystick.localRotation=Quaternion.identity;seated.UpdatePose();
            foreach(var r in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh=new Mesh();r.BakeMesh(mesh);if(mesh.vertexCount==0)throw new Exception("Empty skinned character mesh");
                if(r.sharedMesh.triangles.Any(i=>i<0 || i>=r.sharedMesh.vertexCount))
                    throw new Exception("Invalid saved mesh indices: "+r.name);
                if(mesh.vertices.Any(v=>!float.IsFinite(v.x) || !float.IsFinite(v.y) || !float.IsFinite(v.z)))
                    throw new Exception("Invalid skinned vertex: "+r.name);
                Object.DestroyImmediate(mesh);
            }
            if(player.GetComponentsInChildren<Collider>().Length!=0)throw new Exception("Character must not add physics colliders");
            Debug.Log("SEATED_PLAYER_REVIEWED: exterior, side and console grip captures; no added colliders.");
        }

        public static void Capture(Camera camera,string path,int width=1400,int height=1100)
        {
            var target=new RenderTexture(width,height,24);camera.targetTexture=target;camera.aspect=width/(float)height;
            camera.Render();camera.Render();camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;Object.DestroyImmediate(image);Object.DestroyImmediate(target);
        }
    }
}
