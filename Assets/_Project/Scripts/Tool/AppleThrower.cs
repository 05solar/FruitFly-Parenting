using FruitFlyParenting.Comfort;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Wheelchair;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using XRDevice=UnityEngine.XR.InputDevices;

namespace FruitFlyParenting.Tool
{
    [DefaultExecutionOrder(-230)]
    public sealed class AppleThrower : MonoBehaviour
    {
        public AppleProjectile AvailableApple {get;private set;}
        public bool Holding {get;private set;}
        public bool AppleEquipped {get;private set;}
        public float LastThrowTime {get;private set;}=-100;
        public static bool BlocksToolInput => current!=null && (current.AppleEquipped || current.suppressToolUntilRelease || consumedFrame==Time.frameCount);
        public static readonly Vector3 PalmOffset=new Vector3(0,.035f,.10f);
        public static readonly Vector3 WristOffset=PalmOffset-new Vector3(0,.04f,.09f);
        static AppleThrower current;
        static int consumedFrame=-1;
        Transform tray,rightHand;
        GameObject baton;
        XROrigin origin;
        WheelchairLocomotion chair;
        InputAction switchInput;
        float replenishAt;
        readonly ThrowMotion motion=new ThrowMotion();
        bool previousGrip,releaseArmed,trackedHand;
        bool windingUp,desktopPitch,lastDesktop;
        float windup,pitchTime,pitchStartWindup,pitchPower;
        Vector3 pitchTarget;
        public float DesktopWindup=>windup;
        public float DesktopPitchProgress=>desktopPitch ? pitchTime/.38f:-1;
        public float PitchStartWindup=>pitchStartWindup;
        bool suppressToolUntilRelease;
        static Material red,brown,green;
        static Mesh appleMesh;
        UnityEngine.UI.Text hint;
        public Vector3 HeldPosition=>AvailableApple!=null ? AvailableApple.transform.position:transform.position;
        public Transform RightHand=>rightHand;
        void Start()
        {
            current=this;chair=GetComponent<WheelchairLocomotion>();origin=GetComponentInChildren<XROrigin>();
            var tool=GetComponentInChildren<LoveStickTool>(true);
            if(tool!=null)
            {
                baton=tool.transform.parent.gameObject;
                rightHand=tool.GetComponentInParent<TrackedPoseDriver>()?.transform;
            }
            tray=new GameObject("Equipment reserve").transform;tray.SetParent(transform,false);tray.localPosition=new Vector3(.31f,.86f,.38f);
            switchInput=new InputAction("Switch right hand equipment",InputActionType.Button,"<XRController>{RightHand}/secondaryButton");switchInput.Enable();
            Replenish();
        }
        bool Blocked => chair==null || !chair.enabled || chair.ComfortInputBlocked || ComfortController.IsPaused || Time.timeScale<=0 || TransitionView.BlocksGameplayInput;
        void Replenish()
        {
            var root=new GameObject("Apple",typeof(Rigidbody),typeof(SphereCollider),typeof(AppleProjectile));
            AvailableApple=root.GetComponent<AppleProjectile>();root.transform.SetParent(tray,false);
            AddVisual(root.transform);AvailableApple.IgnoreOwner(transform);root.SetActive(false);
        }
        public bool SetAppleEquipped(bool value)
        {
            if(Blocked || rightHand==null)return false;
            if(AppleEquipped==value)return true;
            CancelHold();AppleEquipped=value;
            if(baton!=null)baton.SetActive(!value);
            consumedFrame=Time.frameCount;suppressToolUntilRelease=true;
            if(value)Grab();
            return true;
        }
        public bool Grab()
        {
            if(Blocked || !AppleEquipped || AvailableApple==null || Holding)return false;
            Holding=true;motion.Reset();releaseArmed=false;
            AvailableApple.transform.SetParent(rightHand,false);
            AvailableApple.transform.SetLocalPositionAndRotation(PalmOffset,Quaternion.identity);
            AvailableApple.gameObject.SetActive(true);return true;
        }
        public void Throw(Vector3 velocity,Vector3 spin=default)
        {
            if(!Holding || AvailableApple==null || Blocked)return;
            consumedFrame=Time.frameCount;suppressToolUntilRelease=true;AvailableApple.Release(velocity,spin);
            LastThrowTime=Time.unscaledTime;
            AvailableApple=null;Holding=false;motion.Reset();releaseArmed=false;replenishAt=Time.time+1;
        }
        void CancelHold()
        {
            Holding=false;motion.Reset();releaseArmed=false;CancelPitch();
            if(AvailableApple!=null)
            {
                AvailableApple.transform.SetParent(tray,false);
                AvailableApple.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                AvailableApple.gameObject.SetActive(false);
            }
        }
        void CancelPitch(){windingUp=desktopPitch=false;windup=pitchTime=0;}
        public void SampleTrackedHand(Vector3 position,Quaternion rotation,bool tracked,bool grip,float deltaTime,Vector3? velocity=null,Vector3? angularVelocity=null)
        {
            trackedHand=tracked;
            if(Blocked || !tracked)
            {
                motion.Reset();releaseArmed=false;previousGrip=grip;
                if(AvailableApple!=null && Holding)AvailableApple.gameObject.SetActive(tracked);
                return;
            }
            if(AppleEquipped && AvailableApple!=null && !Holding)Grab();
            if(Holding)
            {
                var center=position+rotation*PalmOffset;
                bool continuous=motion.SampleHand(position,rotation,deltaTime,velocity,angularVelocity);
                if(!continuous)releaseArmed=false;
                AvailableApple.gameObject.SetActive(true);AvailableApple.transform.SetPositionAndRotation(center,rotation);
                if(continuous && grip && !previousGrip)releaseArmed=true;
                if(!grip && previousGrip && releaseArmed)
                {
                    motion.Release(out var speed,out var spin);
                    // A modest gain makes a seated overarm swing useful without turning
                    // a stationary release into a shot or changing the player's aim.
                    Throw(speed*(speed.magnitude>1 ? 1.25f:1),spin);
                }
            }
            previousGrip=grip;
        }
        void Update()
        {
            if(origin==null || origin.Camera==null)return;
            bool desktop=DesktopControls.Current!=null && DesktopControls.Current.IsDesktopMode;
            if(desktop!=lastDesktop){CancelPitch();motion.Reset();releaseArmed=false;previousGrip=false;lastDesktop=desktop;}
            if(Mouse.current==null || !Mouse.current.leftButton.isPressed)suppressToolUntilRelease=false;
            if(!Blocked && ((desktop && (Application.isFocused || Application.isBatchMode) && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame) || (!desktop && switchInput.WasPressedThisFrame())))
                SetAppleEquipped(!AppleEquipped);
            if(!Blocked && AppleEquipped && AvailableApple==null && Time.time>=replenishAt)Replenish();
            if(hint==null && ComfortController.Current?.InterfaceFont!=null)
            {
                var canvas=new GameObject("Equipment hint",typeof(Canvas));canvas.transform.SetParent(tray,false);
                canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                canvas.transform.localPosition=new Vector3(0,.15f,0);canvas.transform.localScale=Vector3.one*.001f;
                hint=UI.JournalUI.Text(canvas.transform,"Hint",ComfortController.Current.InterfaceFont,"",new Vector2(440,60),Vector2.zero,22,Color.white,TextAnchor.MiddleCenter);
                UI.JournalUI.OutlineText(hint);
            }
            if(hint!=null)
            {
                hint.transform.parent.gameObject.SetActive(!Blocked && !desktop && (ComfortController.Current?.Presentation?.showControlHints??true));
                hint.transform.parent.rotation=origin.Camera.transform.rotation;
                hint.text=AppleEquipped ? "사과 · 그립을 쥐고 팔을 휘두르며 놓기\nB · 전기봉으로 전환":"전기봉 · B를 눌러 사과로 전환";
            }
            if(desktop)
            {
                if(Blocked || (!Application.isFocused && !Application.isBatchMode)){motion.Reset();releaseArmed=false;CancelPitch();return;}
                if(desktopPitch){pitchTime+=Time.unscaledDeltaTime;if(DesktopPitchProgress>=1.6f)CancelPitch();}
                if(AppleEquipped && AvailableApple!=null && !Holding)Grab();
                if(Holding)
                {
                    AvailableApple.gameObject.SetActive(true);
                    var ray=DesktopControls.InteractionRay(origin.Camera);
                    var mouse=Mouse.current;
                    if(mouse!=null && !desktopPitch)
                    {
                        if(mouse.leftButton.wasPressedThisFrame && consumedFrame!=Time.frameCount && GazeAction.PointerTarget(ray)==null)windingUp=true;
                        if(windingUp)
                        {
                            windup=Mathf.MoveTowards(windup,1,Time.unscaledDeltaTime/.45f);
                            if(mouse.leftButton.wasReleasedThisFrame)
                            {
                                if(GazeAction.PointerTarget(ray)!=null){CancelPitch();return;}
                                windingUp=false;desktopPitch=true;pitchTime=0;pitchStartWindup=windup;pitchPower=windup;
                                pitchTarget=ray.GetPoint(8);
                                float nearest=8;
                                foreach(var hit in Physics.RaycastAll(ray,8,~0,QueryTriggerInteraction.Ignore))
                                    if(hit.distance<nearest && !hit.transform.IsChildOf(transform) && hit.collider.GetComponent<AppleProjectile>()==null)
                                    {nearest=hit.distance;pitchTarget=hit.point;}
                            }
                        }
                    }
                }
            }
            else
            {
                var hand=XRDevice.GetDeviceAtXRNode(XRNode.RightHand);
                bool tracked=hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool tracking) && tracking;
                tracked&=hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition,out Vector3 position);
                tracked&=hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation,out Quaternion rotation);
                hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton,out bool grip);
                var space=origin.CameraFloorOffsetObject.transform;
                Vector3? speed=hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceVelocity,out var v) ? space.TransformDirection(v):null;
                Vector3? spin=hand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceAngularVelocity,out var w) ? space.TransformDirection(w):null;
                SampleTrackedHand(space.TransformPoint(position),space.rotation*rotation,tracked,grip,Time.unscaledDeltaTime,speed,spin);
            }
        }
        void LateUpdate()
        {
            // Parent to the tracked right controller so late XR pose updates carry the fruit with the palm.
            if(Holding && AvailableApple!=null && rightHand!=null && (DesktopControls.Current?.IsDesktopMode==true || trackedHand))
                AvailableApple.transform.SetLocalPositionAndRotation(PalmOffset,Quaternion.identity);
            // DesktopControls has now placed the hand at the forward release point.
            // Detach here, not on mouse-down before the throwing arm has moved.
            if(desktopPitch && Holding && DesktopPitchProgress>=.62f && !Blocked)
            {
                var delta=pitchTarget-HeldPosition;
                float flightTime=Mathf.Max(.12f,delta.magnitude/Mathf.Lerp(9,16,pitchPower));
                Throw(delta/flightTime-Physics.gravity*(flightTime*.5f),-origin.Camera.transform.right*18);
            }
        }
        void OnDisable(){CancelHold();AppleEquipped=false;if(baton!=null)baton.SetActive(true);switchInput?.Disable();if(current==this)current=null;}
        void OnEnable(){if(tray!=null)current=this;switchInput?.Enable();}
        void OnDestroy(){switchInput?.Dispose();if(AvailableApple!=null)Destroy(AvailableApple.gameObject);}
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
                    vertices[i]=v*AppleProjectile.Radius;
                }
                appleMesh.vertices=vertices;appleMesh.RecalculateNormals();appleMesh.RecalculateBounds();
            }
            var fruit=new GameObject("Red apple",typeof(MeshFilter),typeof(MeshRenderer));fruit.transform.SetParent(parent,false);
            fruit.GetComponent<MeshFilter>().sharedMesh=appleMesh;fruit.GetComponent<MeshRenderer>().sharedMaterial=red;
            float size=AppleProjectile.Radius/.07f;
            VisualPart(parent,"Stem",PrimitiveType.Cylinder,new Vector3(0,.068f,0)*size,new Vector3(.008f,.016f,.008f)*size,brown);
            VisualPart(parent,"Leaf",PrimitiveType.Sphere,new Vector3(.018f,.077f,0)*size,new Vector3(.04f,.006f,.019f)*size,green);
        }
        static void VisualPart(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
            var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);go.GetComponent<Renderer>().sharedMaterial=material;
        }
    }
}
