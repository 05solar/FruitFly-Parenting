using FruitFlyParenting.Fly;
using UnityEngine;

namespace FruitFlyParenting.Tool
{
    [RequireComponent(typeof(Rigidbody),typeof(SphereCollider))]
    public sealed class AppleProjectile : MonoBehaviour
    {
        public const float Radius=.055f;
        Rigidbody body;
        SphereCollider shell;
        Transform owner;
        Vector3 previousPosition;
        bool released,eligible,consumed;
        public bool IsReleased=>released;
        public bool Consumed=>consumed;
        void Awake()
        {
            body=GetComponent<Rigidbody>();body.mass=.16f;body.isKinematic=true;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            shell=GetComponent<SphereCollider>();shell.radius=Radius;shell.enabled=false;
        }
        public void IgnoreOwner(Transform owner)
        {this.owner=owner;foreach(var collider in owner.GetComponentsInChildren<Collider>(true))if(collider!=shell)Physics.IgnoreCollision(shell,collider);}
        public void Release(Vector3 velocity,Vector3 angularVelocity=default)
        {
            if(released)return;
            transform.SetParent(null,true);released=true;eligible=velocity.magnitude>=1f;
            previousPosition=transform.position;shell.enabled=true;body.isKinematic=false;
            if(owner!=null)IgnoreOwner(owner);
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity=Vector3.ClampMagnitude(velocity,22);body.maxAngularVelocity=40;
            body.angularVelocity=Vector3.ClampMagnitude(angularVelocity,40);
            Destroy(gameObject,8);
        }
        public bool TryHit(FlyAgent fly)
        {
            if(!released || !eligible || consumed || fly==null)return false;
            consumed=true;bool rewarded=fly.RewardCurrentActivityWithApple();
            shell.enabled=false;body.isKinematic=true;Destroy(gameObject,.08f);
            return rewarded;
        }
        void OnCollisionEnter(Collision collision)
        {
            if(!released || consumed)return;
            var fly=collision.collider.GetComponentInParent<FlyAgent>();
            if(fly!=null)TryHit(fly);
            // A dropped or rolling apple is not another deliberate throw.
            eligible=false;
        }
        void OnTriggerEnter(Collider other)
        {var fly=other.GetComponentInParent<FlyAgent>();if(fly!=null)TryHit(fly);}
        void FixedUpdate()
        {
            if(!released || !eligible || consumed)return;
            Vector3 delta=body.position-previousPosition;float distance=delta.magnitude;
            if(distance>.0001f)
            {
                var ray=new Ray(previousPosition,delta/distance);float nearest=distance;
                FlyAgent target=null;
                // Walls and furniture occlude the visual hit volumes. Do not change the
                // fly's navigation collider or add extra item-dwell trigger contacts.
                foreach(var hit in Physics.SphereCastAll(ray,Radius,distance,~0,QueryTriggerInteraction.Ignore))
                    if(hit.collider!=shell && hit.collider.GetComponentInParent<FlyAgent>()==null)nearest=Mathf.Min(nearest,hit.distance);
                foreach(var fly in FlyAgent.SceneActors)
                {
                    if(fly==null || !fly.gameObject.activeInHierarchy)continue;
                    var art=fly.GetComponent<FlyCharacterArt>();if(art==null || art.Visual==null)continue;
                    foreach(var renderer in art.Visual.GetComponentsInChildren<Renderer>())
                    {
                        if(!renderer.enabled || !renderer.gameObject.activeInHierarchy)continue;
                        var bounds=renderer.bounds;bounds.Expand(Radius*2);
                        if(bounds.IntersectRay(ray,out float at) && at<=nearest){nearest=at;target=fly;}
                    }
                }
                if(target!=null)TryHit(target);
            }
            previousPosition=body.position;
        }
    }
}
