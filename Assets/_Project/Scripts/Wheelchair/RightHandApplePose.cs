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
        public RightHandApplePose(Transform wrist)
        {
            foreach(var bone in wrist.GetComponentsInChildren<Transform>())
                if(bone!=wrist) { bones[bone.name]=bone;rest[bone]=previous[bone]=bone.localRotation; }
        }
        public Quaternion GripRotation(Transform wrist,Transform reference)
        {
            var forward=bones["Middle2.R"].position-wrist.position;
            var indexSide=bones["Index2.R"].position-bones["Pinky2.R"].position;
            var source=Quaternion.LookRotation(forward,indexSide);
            var desired=Quaternion.LookRotation(-reference.right,reference.up);
            return Quaternion.Inverse(reference.rotation)*desired*Quaternion.Inverse(source)*wrist.rotation;
        }
        void Aim(string name,string child,Vector3 at)
        { if(bones.TryGetValue(name+".R",out var a) && bones.TryGetValue(child+".R",out var b))SeatedPlayerCharacter.Aim(a,b,at); }
        public void Apply(Transform grip,bool holding,float blend)
        {
            foreach(var pair in rest)pair.Key.localRotation=pair.Value;
            if(blend>0)
            {
                var center=grip.TransformPoint(Tool.AppleThrower.PalmOffset);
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
                                center+grip.rotation*new Vector3(-ring,side,0),
                                center+grip.rotation*new Vector3(-ring-.04f,side,-.035f));
                            tip.rotation=Quaternion.FromToRotation(tip.up,grip.TransformDirection(new Vector3(.25f,0,1)).normalized)*tip.rotation;
                        }
                    }
                    else
                    {
                        if(bones.TryGetValue(digits[i]+"2.R",out var baseJoint))
                        {
                            Aim(digits[i]+"2",digits[i]+"3",baseJoint.position-grip.right*.12f);
                            Aim(digits[i]+"3",digits[i]+"4",baseJoint.position-grip.right*.2f);
                        }
                    }
                }
                if(holding)
                {
                    Aim("Thumb1","Thumb2",center+grip.rotation*new Vector3(.038f,.047f,-.014f));
                    Aim("Thumb2","Thumb3",center+grip.rotation*new Vector3(.012f,.05f,.035f));
                    if(bones.TryGetValue("Thumb3.R",out var thumb))
                        thumb.rotation=Quaternion.FromToRotation(thumb.up,grip.TransformDirection(new Vector3(-.6f,0,.8f)))*thumb.rotation;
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
