using UnityEngine;

namespace FruitFlyParenting.Tool
{
    // A short, time-based release window: preserves a fast swing through the button
    // release frame, but never reuses an old wind-up or a stopped hand's velocity.
    public sealed class ThrowMotion
    {
        struct Sample { public Vector3 velocity, spin; public float time, duration; }
        readonly Sample[] samples=new Sample[32];
        int next,count;
        float clock;
        Vector3 previousPosition;
        Quaternion previousRotation;
        bool initialized;
        public void Reset(){next=count=0;clock=0;initialized=false;}
        public bool SampleHand(Vector3 position,Quaternion rotation,float dt,Vector3? velocity=null,Vector3? angularVelocity=null)
        {
            var center=position+rotation*AppleThrower.PalmOffset;
            if(dt<=0 || dt>.12f || (initialized && Vector3.Distance(center,previousPosition)>.7f))
            {Reset();return false;}
            clock+=dt;
            if(initialized)
            {
                var delta=rotation*Quaternion.Inverse(previousRotation);
                delta.ToAngleAxis(out float angle,out Vector3 axis);
                if(angle>180)angle-=360;
                var spin=angularVelocity ?? (Mathf.Abs(angle)>.001f ? axis*angle*Mathf.Deg2Rad/dt:Vector3.zero);
                var speed=velocity.HasValue ? velocity.Value+Vector3.Cross(spin,rotation*AppleThrower.PalmOffset):(center-previousPosition)/dt;
                samples[next]=new Sample {velocity=Vector3.ClampMagnitude(speed,22),spin=Vector3.ClampMagnitude(spin,40),time=clock,duration=dt};
                next=(next+1)%samples.Length;count=Mathf.Min(count+1,samples.Length);
            }
            previousPosition=center;previousRotation=rotation;initialized=true;return true;
        }
        public void Release(out Vector3 velocity,out Vector3 spin)
        {
            velocity=spin=Vector3.zero;float sum=0;
            for(int i=0;i<count;i++)
            {
                var sample=samples[(next-1-i+samples.Length)%samples.Length];
                float age=clock-sample.time;
                if(age>=.07f)break;
                float weight=Mathf.Min(sample.duration,.07f-age)*(1-age/.07f);
                velocity+=sample.velocity*weight;spin+=sample.spin*weight;sum+=weight;
            }
            if(sum>0){velocity/=sum;spin/=sum;}
        }
    }
}
