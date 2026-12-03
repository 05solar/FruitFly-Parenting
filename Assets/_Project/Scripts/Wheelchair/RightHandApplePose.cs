using System.Collections.Generic;
using UnityEngine;

namespace FruitFlyParenting.Wheelchair
{
    // Only rotates visual finger bones. Original baton grip is restored when unequipped.
    public sealed class RightHandApplePose
    {
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();
        readonly Dictionary<Transform,Quaternion> previous=new Dictionary<Transform,Quaternion>();
        readonly Quaternion handFrame;
        public Vector3 Forward(Transform wrist) => wrist.rotation * handFrame * Vector3.forward;
        public RightHandApplePose(Transform wrist)
        {
            foreach(var bone in wrist.GetComponentsInChildren<Transform>())
                if(bone!=wrist) { bones[bone.name]=bone;rest[bone]=previous[bone]=bone.localRotation; }
            handFrame=Quaternion.Inverse(wrist.rotation)*Quaternion.LookRotation(
                bones["Middle2.R"].position-wrist.position,
                bones["Index2.R"].position-bones["Pinky2.R"].position);
        }
        public Quaternion GripRotation(Vector3 forward,Vector3 thumbSide) => Quaternion.LookRotation(forward,thumbSide)*Quaternion.Inverse(handFrame);
        void Aim(string name,string child,Vector3 at)
        { if(bones.TryGetValue(name+".R",out var a) && bones.TryGetValue(child+".R",out var b))SeatedPlayerCharacter.Aim(a,b,at); }
        public void Apply(Vector3 center,Quaternion frame,bool holding,float blend)
        {
            foreach(var pair in rest)pair.Key.localRotation=pair.Value;
            if(blend>0)
            {
                string[] digits={"Index","Middle","Ring","Pinky"};
                for(int i=0;i<digits.Length;i++)
                {
                    float side=(1.5f-i)*.022f;
                    if(holding)
                    {
                        // Stack the four fingers around the side, with fingertip pads on
                        // the surface. Solve both knuckles instead of pointing a straight finger.
                        float radius=Tool.AppleProjectile.Radius+.006f;
                        float ring=Mathf.Sqrt(radius*radius-side*side);
                        if(bones.TryGetValue(digits[i]+"2.R",out var a) && bones.TryGetValue(digits[i]+"3.R",out var b) && bones.TryGetValue(digits[i]+"4.R",out var tip))
                        {
                            SeatedPlayerCharacter.SolveArm(a,b,tip,
                                center+frame*new Vector3(side,0,ring),
                                center+frame*new Vector3(side,-.045f,ring+.035f));
                            tip.rotation=Quaternion.FromToRotation(tip.up,frame*new Vector3(0,1,-.25f).normalized)*tip.rotation;
                        }
                    }
                    else
                    {
                        if(bones.TryGetValue(digits[i]+"2.R",out var baseJoint))
                        {
                            Aim(digits[i]+"2",digits[i]+"3",baseJoint.position+frame*Vector3.forward*.12f);
                            Aim(digits[i]+"3",digits[i]+"4",baseJoint.position+frame*Vector3.forward*.2f);
                        }
                    }
                }
                if(holding)
                {
                    Aim("Thumb1","Thumb2",center+frame*new Vector3(.052f,-.018f,-.025f));
                    Aim("Thumb2","Thumb3",center+frame*new Vector3(.045f,.025f,-.028f));
                    if(bones.TryGetValue("Thumb3.R",out var thumb))
                        thumb.rotation=Quaternion.FromToRotation(thumb.up,frame*new Vector3(-.4f,.85f,.2f).normalized)*thumb.rotation;
                }
            }
            float smoothing=1-Mathf.Exp(-22*Time.unscaledDeltaTime);
            foreach(var pair in rest)
            {
                var target=Quaternion.Slerp(pair.Value,pair.Key.localRotation,blend);
                pair.Key.localRotation=Quaternion.Slerp(previous[pair.Key],target,smoothing);
                previous[pair.Key]=pair.Key.localRotation;
            }
        }
    }
}
