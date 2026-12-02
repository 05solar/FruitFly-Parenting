using FruitFlyParenting.Room;
using UnityEngine;

namespace FruitFlyParenting.Corridor
{
    public sealed class CorridorArt : MonoBehaviour
    {
        public const string RootName="Corridor Art";
        public LifeStage DestinationStage { get; private set; }
        Light[] lights;
        public static void Apply(CorridorShell corridor,LifeStage stage)
        {
            var view=corridor.GetComponent<CorridorArt>() ?? corridor.gameObject.AddComponent<CorridorArt>();
            view.DestinationStage=stage;
            if(corridor.transform.Find(RootName)==null)
            {
                var prefab=Resources.Load<GameObject>("RoomArt/Decor/CorridorTo"+stage);
                if(prefab==null)return;
                var decor=Instantiate(prefab,corridor.transform,false);decor.name=RootName;
                decor.transform.localScale=new Vector3(corridor.Length/14f,1,corridor.Width/4f);
            }
            var floor=Resources.Load<Material>("RoomArt/Materials/CorridorFloor");
            var wall=Resources.Load<Material>("RoomArt/Materials/CorridorWall");
            foreach(Transform child in corridor.transform)
            {
                var renderer=child.GetComponent<Renderer>();if(renderer==null)continue;
                if(child.name=="Floor")renderer.sharedMaterial=floor;
                else if(child.name.Contains("Wall") || child.name=="Ceiling")renderer.sharedMaterial=wall;
            }
            view.lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach(var light in corridor.GetComponentsInChildren<Light>())if(light.name.StartsWith("Section Light")){light.intensity=.6f;light.color=new Color(1,.86f,.72f);}
            view.LateUpdate();
        }
        void LateUpdate()
        {
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.4f,.36f,.3f);RenderSettings.reflectionIntensity=.2f;
            if(lights!=null)foreach(var light in lights)if(light!=null && light.type==LightType.Directional)light.intensity=.1f;
        }
    }
}
