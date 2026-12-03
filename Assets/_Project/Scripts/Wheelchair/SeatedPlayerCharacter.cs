using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;

namespace FruitFlyParenting.Wheelchair
{
    // Visual bones only: never writes to the HMD, controllers, chair or tool physics.
    [DefaultExecutionOrder(100)]
    public sealed class SeatedPlayerCharacter : MonoBehaviour
    {
        public Transform LeftUpperArm, LeftForearm, LeftWrist;
        public Transform RightUpperArm, RightForearm, RightWrist;
        public Transform LeftFoot, RightFoot;
        public Renderer[] HeadRenderers;
        public static readonly Vector3 ConsoleWristOffset = new Vector3(-.035f, .082f, -.115f);
        public Camera OwnerCamera { get; private set; }
        Transform joystick, rightGrip;
        Quaternion leftHandRest, rightHandRest, appleHandRest;
        bool initialized;
        RightHandApplePose applePose;
        float appleBlend;
        Vector3 rightWristLocal;

        public void Configure(Camera viewer, Transform control, Transform toolGrip)
        {
            OwnerCamera = viewer; joystick = control; rightGrip = toolGrip;
            if (!initialized)
            {
                leftHandRest = Quaternion.Inverse(control != null ? control.rotation : transform.rotation) * LeftWrist.rotation;
                rightHandRest = Quaternion.Inverse(transform.rotation) * RightWrist.rotation;
                initialized = true;
                applePose=new RightHandApplePose(RightWrist);
                appleHandRest=applePose.GripRotation(RightWrist,transform);
                rightWristLocal=RightWrist.localPosition;
            }
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            ShowHead(true);
        }
        void BeginCamera(ScriptableRenderContext context, Camera camera) => ShowHead(camera != OwnerCamera);
        void EndCamera(ScriptableRenderContext context, Camera camera) => ShowHead(true);
        void ShowHead(bool visible)
        {
            if (HeadRenderers == null) return;
            foreach (var renderer in HeadRenderers)
                if (renderer != null) renderer.shadowCastingMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }

        void LateUpdate() => UpdatePose();
        public void UpdatePose()
        {
            if (!initialized) return;
            if (joystick != null)
            {
                Vector3 target = joystick.TransformPoint(ConsoleWristOffset);
                Quaternion handRotation = joystick.rotation * leftHandRest;
                // Tracked VR hands may leave the console; use their actual pose when available.
                var device = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                var desktop = GetComponentInParent<DesktopControls>();
                if ((desktop == null || !desktop.IsDesktopMode) && device.isValid &&
                    device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked &&
                    device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
                {
                    var origin = GetComponentInParent<WheelchairLocomotion>().GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>();
                    target = origin.CameraFloorOffsetObject.transform.TransformPoint(position);
                    if(device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rotation))
                        handRotation=origin.CameraFloorOffsetObject.transform.rotation*rotation*leftHandRest;
                }
                SolveArm(LeftUpperArm, LeftForearm, LeftWrist, target,
                    transform.TransformPoint(new Vector3(-.48f, .72f, .12f)));
                LeftWrist.rotation = handRotation;
            }
            if (rightGrip != null)
            {
                var apples=GetComponentInParent<Tool.AppleThrower>();
                appleBlend=Mathf.MoveTowards(appleBlend,apples!=null && apples.AppleEquipped ? 1:0,Time.unscaledDeltaTime*6);
                var offset=Vector3.Lerp(new Vector3(.055f,.015f,.045f),Tool.AppleThrower.WristOffset,Mathf.SmoothStep(0,1,appleBlend));
                RightWrist.localPosition=rightWristLocal;
                var wristTarget=rightGrip.TransformPoint(offset);
                SolveArm(RightUpperArm, RightForearm, RightWrist,
                    wristTarget,
                    transform.TransformPoint(new Vector3(.45f, .73f, .1f)));
                // The stylized avatar has shorter arms than the player. Keep the palm on the
                // tracked fruit with visual forearm reach; never move the controller or camera.
                RightWrist.position=Vector3.Lerp(RightWrist.position,wristTarget,appleBlend);
                RightWrist.rotation = rightGrip.rotation * Quaternion.Slerp(rightHandRest,appleHandRest,appleBlend);
                applePose?.Apply(rightGrip,apples!=null && apples.Holding,appleBlend);
            }
        }

        public static void Aim(Transform bone, Transform child, Vector3 destination)
        {
            Vector3 from = child.position - bone.position, to = destination - bone.position;
            if (from.sqrMagnitude > 1e-8f && to.sqrMagnitude > 1e-8f)
                bone.rotation = Quaternion.FromToRotation(from, to) * bone.rotation;
        }

        public static void SolveArm(Transform upper, Transform lower, Transform wrist, Vector3 target, Vector3 elbowHint)
        {
            Vector3 start = upper.position;
            float a = Vector3.Distance(start, lower.position), b = Vector3.Distance(lower.position, wrist.position);
            Vector3 delta = target - start;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b)+.001f, a+b-.001f);
            Vector3 direction = delta.sqrMagnitude > 1e-8f ? delta.normalized : Vector3.forward;
            Vector3 bend = Vector3.ProjectOnPlane(elbowHint-start, direction).normalized;
            if (bend.sqrMagnitude < .01f) bend = Vector3.Cross(direction, Vector3.right).normalized;
            float along = (a*a-b*b+distance*distance)/(2*distance);
            Vector3 elbow = start + direction*along + bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Aim(upper, lower, elbow);
            Aim(lower, wrist, start + direction*distance);
        }
    }
}
