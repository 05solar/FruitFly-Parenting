using FruitFlyParenting.Comfort;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Wheelchair;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRDevice=UnityEngine.XR.InputDevices;

namespace FruitFlyParenting.Tool
{
    [DefaultExecutionOrder(-230)]
    public sealed class AppleThrower : MonoBehaviour
    {
        public AppleProjectile AvailableApple {get;private set;}
        public bool Holding {get;private set;}
        public static bool BlocksToolInput => current!=null && (current.Holding || current.suppressToolUntilRelease || consumedFrame==Time.frameCount);
        static AppleThrower current;
        static int consumedFrame=-1;
        Transform tray;
        XROrigin origin;
        WheelchairLocomotion chair;
        float replenishAt;
        Vector3 previousHand,handVelocity;
        bool sampled,previousGrip;
        bool suppressToolUntilRelease;
        static Material red,brown,green;
        static Mesh appleMesh;
        UnityEngine.UI.Text hint;
        public Vector3 HeldPosition=>AvailableApple!=null ? AvailableApple.transform.position:transform.position;
        void Start()
        {
            current=this;chair=GetComponent<WheelchairLocomotion>();origin=GetComponentInChildren<XROrigin>();
            tray=new GameObject("Apple holder").transform;tray.SetParent(transform,false);tray.localPosition=new Vector3(-.31f,.86f,.38f);
            Replenish();
        }
        bool Blocked => chair==null || !chair.enabled || chair.ComfortInputBlocked || ComfortController.IsPaused || Time.timeScale<=0 || TransitionView.BlocksGameplayInput;
        void Replenish()
        {
            var root=new GameObject("Apple",typeof(Rigidbody),typeof(SphereCollider),typeof(AppleProjectile));
            AvailableApple=root.GetComponent<AppleProjectile>();root.transform.SetParent(tray,false);
            AddVisual(root.transform);AvailableApple.IgnoreOwner(transform);
        }
        public bool Grab()
        {
            if(Blocked || AvailableApple==null || Holding)return false;
            Holding=true;sampled=false;handVelocity=Vector3.zero;return true;
        }
        public void Throw(Vector3 velocity)
        {
            if(!Holding || AvailableApple==null || Blocked)return;
            consumedFrame=Time.frameCount;suppressToolUntilRelease=true;AvailableApple.Release(velocity);
            AvailableApple=null;Holding=false;sampled=false;replenishAt=Time.time+1;
        }
        void CancelHold()
        {
            Holding=false;sampled=false;handVelocity=Vector3.zero;
            if(AvailableApple!=null)AvailableApple.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        }
        public void SampleTrackedHand(Vector3 position,Quaternion rotation,bool tracked,bool grip,float deltaTime)
        {
            if(Blocked || !tracked){CancelHold();previousGrip=grip;return;}
            if(grip && !previousGrip && AvailableApple!=null && Vector3.Distance(position,AvailableApple.transform.position)<.25f)Grab();
            if(Holding)
            {
                if(sampled && deltaTime>0)handVelocity=Vector3.Lerp(handVelocity,(position-previousHand)/deltaTime,.65f);
                previousHand=position;sampled=true;
                AvailableApple.transform.SetPositionAndRotation(position,rotation);
                if(!grip)Throw(handVelocity);
            }
            previousGrip=grip;
        }
        void Update()
        {
            if(origin==null || origin.Camera==null)return;
            if(Mouse.current==null || !Mouse.current.leftButton.isPressed)suppressToolUntilRelease=false;
            if(hint==null && ComfortController.Current!=null && ComfortController.Current.InterfaceFont!=null)
            {
                var canvas=new GameObject("Apple pickup hint",typeof(Canvas));canvas.transform.SetParent(tray,false);
                canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                canvas.transform.localPosition=new Vector3(0,.15f,0);canvas.transform.localScale=Vector3.one*.001f;
                hint=UI.JournalUI.Text(canvas.transform,"Hint",ComfortController.Current.InterfaceFont,"왼손 그립으로 집고, 놓아서 던지기",new Vector2(390,44),Vector2.zero,22,Color.white,TextAnchor.MiddleCenter);
                UI.JournalUI.OutlineText(hint);
            }
            if(hint!=null)
            {
                hint.transform.parent.gameObject.SetActive(!Blocked && !Holding && (DesktopControls.Current==null || !DesktopControls.Current.IsDesktopMode));
                hint.transform.parent.rotation=origin.Camera.transform.rotation;
            }
            if(Blocked){CancelHold();return;}
            if(AvailableApple==null && Time.time>=replenishAt)Replenish();
            bool desktop=DesktopControls.Current!=null && DesktopControls.Current.IsDesktopMode;
            if(desktop)
            {
                if(!Application.isFocused && !Application.isBatchMode){CancelHold();return;}
                var key=Keyboard.current;var mouse=Mouse.current;
                if(key!=null && key.eKey.wasPressedThisFrame){if(Holding)CancelHold();else Grab();}
                if(Holding)
                {
                    var camera=origin.Camera;var ray=DesktopControls.InteractionRay(camera);
                    AvailableApple.transform.position=camera.transform.TransformPoint(new Vector3(-.23f,-.06f,.55f));
                    if(mouse!=null && mouse.leftButton.wasPressedThisFrame && GazeAction.PointerTarget(ray)==null)
                        Throw((ray.GetPoint(8)-AvailableApple.transform.position).normalized*9+Vector3.up*1.5f);
                }
            }
            else
            {
                var hand=XRDevice.GetDeviceAtXRNode(XRNode.LeftHand);
                bool tracked=hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool tracking) && tracking;
                hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition,out Vector3 position);
                hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation,out Quaternion rotation);
                hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton,out bool grip);
                var space=origin.CameraFloorOffsetObject.transform;
                SampleTrackedHand(space.TransformPoint(position),space.rotation*rotation,tracked,grip,Time.unscaledDeltaTime);
            }
        }
        void OnDisable(){CancelHold();if(current==this)current=null;}
        void OnEnable(){if(tray!=null)current=this;}
        void OnDestroy(){if(AvailableApple!=null)Destroy(AvailableApple.gameObject);}
        static Material Material(Color color,float smoothness)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",smoothness);return m;
        }
        static void AddVisual(Transform parent)
        {
            if(red==null)red=Material(new Color(.66f,.035f,.025f),.48f);
            if(brown==null)brown=Material(new Color(.19f,.085f,.03f),.15f);
            if(green==null)green=Material(new Color(.15f,.32f,.045f),.25f);
            if(appleMesh==null)
            {
                var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.SetActive(false);appleMesh=Instantiate(sphere.GetComponent<MeshFilter>().sharedMesh);Destroy(sphere);
                var vertices=appleMesh.vertices;
                for(int i=0;i<vertices.Length;i++)
                {
                    var v=vertices[i]*2;float angle=Mathf.Atan2(v.z,v.x);
                    float width=1+.045f*Mathf.Cos(angle*5)*(1-v.y*v.y)+.09f*v.y;
                    v.x*=width;v.z*=width;
                    v.y*=.9f;v.y-=.14f*Mathf.Exp(-(v.x*v.x+v.z*v.z)*20)*Mathf.Sign(v.y);
                    vertices[i]=v*.07f;
                }
                appleMesh.vertices=vertices;appleMesh.RecalculateNormals();appleMesh.RecalculateBounds();
            }
            var fruit=new GameObject("Red apple",typeof(MeshFilter),typeof(MeshRenderer));fruit.transform.SetParent(parent,false);
            fruit.GetComponent<MeshFilter>().sharedMesh=appleMesh;fruit.GetComponent<MeshRenderer>().sharedMaterial=red;
            VisualPart(parent,"Stem",PrimitiveType.Cylinder,new Vector3(0,.068f,0),new Vector3(.008f,.016f,.008f),brown);
            VisualPart(parent,"Leaf",PrimitiveType.Sphere,new Vector3(.018f,.077f,0),new Vector3(.04f,.006f,.019f),green);
        }
        static void VisualPart(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
            var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);go.GetComponent<Renderer>().sharedMaterial=material;
        }
    }
}
