using FruitFlyParenting.Corridor;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace FruitFlyParenting.Room
{
    [DefaultExecutionOrder(200)]
    public sealed class RoomAtmosphere : MonoBehaviour
    {
        RoomController room;
        bool navigationReady;
        Light[] lights;
        public void Configure(RoomController value)
        {
            room=value;
            if(isActiveAndEnabled) Activate();
        }
        void OnEnable(){if(room!=null)Activate();}
        void Activate()
        {
            lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            // Rebuild only the active room, after furniture has moved. Inactive rooms build on entry.
            if(Application.isPlaying && !navigationReady)
            {
                // Bake static furniture into the floor instead of carving it afterwards: carving
                // cannot discard isolated slivers behind cabinets using the region-size filter.
                foreach(var obstacle in GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>())
                {
                    var modifier=obstacle.GetComponent<NavMeshModifier>() ?? obstacle.gameObject.AddComponent<NavMeshModifier>();
                    modifier.overrideArea=true;modifier.area=1;
                    obstacle.enabled=false;
                }
                Physics.SyncTransforms();
                var surface=GetComponent<NavMeshSurface>();
                if(surface!=null)
                {
                    surface.ignoreNavMeshObstacle=false;surface.minRegionArea=8;
                    surface.overrideTileSize=true;surface.tileSize=512;
                    surface.BuildNavMesh();
                }
                navigationReady=true;
            }
            ApplyLighting(room.Stage,room.GrowthProgress,lights);
        }
        void LateUpdate()
        {
            if(room==null)return;
            var state=FruitFlyParenting.Core.GameState.Current;
            if(state!=null && state.CurrentRoomId!=null && !state.CurrentRoomId.EndsWith(room.Stage.ToString()))return;
            ApplyLighting(room.Stage,room.GrowthProgress,lights);
        }
        public static void ApplyLighting(LifeStage stage,float progress,Light[] lights=null)
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.reflectionIntensity=.35f;
            Color ambient=stage==LifeStage.Infant ? new Color(.62f,.57f,.47f):stage==LifeStage.Childhood ? new Color(.52f,.64f,.68f):
                stage==LifeStage.Adolescence ? new Color(.43f,.46f,.60f):new Color(.54f,.53f,.50f);
            RenderSettings.ambientSkyColor=Color.Lerp(new Color(.78f,.81f,.84f),ambient,.2f);
            RenderSettings.ambientEquatorColor=Color.Lerp(ambient,ambient*.92f,progress);
            RenderSettings.ambientGroundColor=new Color(.29f,.27f,.24f);
            Color sun=stage==LifeStage.Infant ? new Color(1,.96f,.89f):stage==LifeStage.Childhood ? new Color(.95f,.98f,1):
                stage==LifeStage.Adolescence ? new Color(.84f,.87f,1):new Color(1,.96f,.9f);
            if(lights==null)lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach(var light in lights)if(light!=null && light.type==LightType.Directional)
            {light.color=sun;light.intensity=stage==LifeStage.Adolescence ? .8f:1.05f;light.shadows=LightShadows.Soft;}
        }
    }
}
