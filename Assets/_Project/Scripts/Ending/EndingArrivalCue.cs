using FruitFlyParenting.Corridor;
using UnityEngine;

namespace FruitFlyParenting.Ending
{
    public sealed class EndingArrivalCue : MonoBehaviour
    {
        public static readonly Vector3 TargetLocal = new Vector3(12,0,10.5f);
        public const float Radius = 1.1f;
        public Vector3 TargetWorld => transform.TransformPoint(TargetLocal);
        public bool Reached { get; private set; }
        GameObject marker;
        Canvas label;
        Material glow;
        Light spotlight;

        public void Initialize(Font font)
        {
            marker=new GameObject("Ending start position");marker.transform.SetParent(transform,false);
            marker.transform.localPosition=TargetLocal+Vector3.up*.035f;
            glow=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            glow.SetColor("_BaseColor",new Color(1,.76f,.28f));glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor",new Color(1,.67f,.18f)*2);
            var ring=marker.AddComponent<LineRenderer>();ring.useWorldSpace=false;ring.loop=true;
            ring.positionCount=96;ring.widthMultiplier=.045f;ring.sharedMaterial=glow;
            ring.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int i=0;i<96;i++) {float a=i*Mathf.PI*2/96;ring.SetPosition(i,new Vector3(Mathf.Cos(a)*Radius,0,Mathf.Sin(a)*Radius));}
            var lamp=new GameObject("Arrival spotlight");lamp.transform.SetParent(transform,false);
            lamp.transform.localPosition=TargetLocal+Vector3.up*4.1f;lamp.transform.localRotation=Quaternion.Euler(90,0,0);
            spotlight=lamp.AddComponent<Light>();spotlight.type=LightType.Spot;spotlight.range=6;
            spotlight.spotAngle=31;spotlight.innerSpotAngle=24;spotlight.intensity=80;
            spotlight.color=new Color(1,.87f,.65f);spotlight.shadows=LightShadows.None;
            label=CorridorUI.Canvas("Stand in the light",transform,TargetLocal+Vector3.up*1.3f,new Vector2(280,58),.0015f,80);
            UI.InterfaceSkin.Label(label.transform,"Arrival instruction",font,"감상 위치",new Vector2(280,58),Vector2.zero,26,UI.InterfaceSkin.Foreground,TextAnchor.MiddleCenter);
        }
        public bool Contains(Vector3 world)
        {
            var local=transform.InverseTransformPoint(world);local.y=0;
            return Vector3.Distance(local,TargetLocal)<=Radius;
        }
        public void Complete()
        {
            Reached=true;marker.SetActive(false);label.gameObject.SetActive(false);spotlight.enabled=false;
        }
        void LateUpdate()
        {
            if(!Reached && label!=null && Camera.main!=null)
                label.transform.rotation=Quaternion.LookRotation(label.transform.position-Camera.main.transform.position,Vector3.up);
        }
        void OnDestroy() { if(glow!=null) { if(Application.isPlaying)Destroy(glow);else DestroyImmediate(glow); } }
    }
}
