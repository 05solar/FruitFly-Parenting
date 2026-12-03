using FruitFlyParenting.Tool;
using NUnit.Framework;
using UnityEngine;

namespace FruitFlyParenting.Tests.PlayMode
{
    public class ThrowMotionTests
    {
        [TestCase(72)] [TestCase(90)] [TestCase(120)]
        public void PoseFallbackPreservesSwingSpeedAcrossFrameRates(int framesPerSecond)
        {
            var motion=new ThrowMotion();float dt=1f/framesPerSecond;
            var speed=new Vector3(1,2,7);
            for(int i=0;i<framesPerSecond/4;i++)motion.SampleHand(speed*(i*dt),Quaternion.identity,dt);
            motion.Release(out var result,out _);
            Assert.Less(Vector3.Distance(speed,result),.01f);
        }
        [Test] public void NativeVelocityUsesSwingDirectionAndWristAngularVelocity()
        {
            var motion=new ThrowMotion();var rotation=Quaternion.Euler(0,90,0);
            var velocity=new Vector3(-2,1,6);var spin=Vector3.right*12;
            for(int i=0;i<5;i++)motion.SampleHand(Vector3.zero,rotation,.01f,velocity,spin);
            motion.Release(out var result,out var rotationSpeed);
            Assert.Less(Vector3.Distance(result,velocity+Vector3.Cross(spin,rotation*AppleThrower.PalmOffset)),.001f);
            Assert.Less(Vector3.Distance(rotationSpeed,spin),.001f);
        }
        [Test] public void ReleaseFrameDoesNotEraseSwing_ButStoppedHandDrops()
        {
            var motion=new ThrowMotion();var at=Vector3.zero;
            for(int i=0;i<7;i++){at+=Vector3.forward*.12f;motion.SampleHand(at,Quaternion.identity,.02f);}
            motion.SampleHand(at,Quaternion.identity,.02f);motion.Release(out var released,out _);
            Assert.Greater(released.z,3);
            for(int i=0;i<8;i++)motion.SampleHand(at,Quaternion.identity,.02f);
            motion.Release(out var stopped,out _);Assert.Less(stopped.magnitude,.001f);
        }
        [Test] public void ForwardSwingReplacesBackwardsWindup()
        {
            var motion=new ThrowMotion();var at=Vector3.zero;
            for(int i=0;i<10;i++){at-=Vector3.forward*.04f;motion.SampleHand(at,Quaternion.identity,.01f);}
            for(int i=0;i<8;i++){at+=Vector3.forward*.08f;motion.SampleHand(at,Quaternion.identity,.01f);}
            motion.Release(out var velocity,out _);Assert.That(velocity.z,Is.EqualTo(8).Within(.01));
        }
        [Test] public void TeleportAndLongFrameClearTheReleaseHistory()
        {
            var motion=new ThrowMotion();motion.SampleHand(Vector3.zero,Quaternion.identity,.01f);
            motion.SampleHand(Vector3.forward*.1f,Quaternion.identity,.01f);
            Assert.IsFalse(motion.SampleHand(Vector3.forward*2,Quaternion.identity,.01f));
            motion.Release(out var speed,out _);Assert.AreEqual(Vector3.zero,speed);
            Assert.IsFalse(motion.SampleHand(Vector3.zero,Quaternion.identity,.5f));
        }
    }
}
