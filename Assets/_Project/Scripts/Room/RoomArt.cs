using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using FruitFlyParenting.Corridor;

namespace FruitFlyParenting.Room
{
    // Match enlarged furniture to collision, approach distance and carved navigation.
    public static class RoomArt
    {
        public const string RootName = "Room Art";
        public const float FurnitureScale = 2.5f;
        public const float FurnitureInteractionRadius = 1.65f;
        static readonly HashSet<string> OldProps = new HashSet<string>
        {
            "Low Cushion", "Play Ball", "Sensory Block", "Cushion", "Pillow", "Picture Book",
            "Screen", "Bright Page", "Crawling Arch", "Snack Box", "Playground Floor",
            "Bookshelf Mural", "Painted Book", "Sky Mural", "Painted Cloud", "Sports Ground",
            "Painted School Locker", "Locker Handle", "Night Window", "Track Line",
            "Apartment Rug", "Office Flooring", "Gym Mat", "Office Window", "Painted City Building",
            "Apartment Picture", "Pinned Personal Note"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var room in root.GetComponentsInChildren<RoomController>(true)) Apply(room);
        }

        public static void Apply(RoomController room)
        {
            if (room.Stage < LifeStage.Infant || room.Stage > LifeStage.YoungAdult ||
                room.transform.Find(RootName) != null) return;
            var shell = Resources.Load<GameObject>("RoomArt/Decor/" + room.Stage);
            if (shell == null) return;
            var art = Object.Instantiate(shell, room.transform, false);
            art.name = RootName;
            foreach (Transform child in room.transform)
            {
                if (child.name == "Floor") child.GetComponent<Renderer>().sharedMaterial = Mat(room.Stage+"Floor");
                if (child.name.StartsWith("Wall_"))
                {
                    var wall = child.GetComponent<Renderer>();
                    wall.sharedMaterial = Mat(room.Stage+"Wall");
                    wall.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (OldProps.Contains(child.name)) Hide(child);
            }
            room.RefreshItemSlots();
            foreach (var slot in room.ItemSlots)
            {
                var preset = Resources.Load<GameObject>("RoomArt/Items/" + slot.ItemId);
                if (preset == null) continue;
                var prop = Object.Instantiate(preset, art.transform, false);
                var local = room.transform.InverseTransformPoint(slot.transform.position);
                var original=local;
                local=LayoutPoint(local);
                slot.transform.position=room.transform.TransformPoint(new Vector3(local.x,original.y,local.z));
                // Fit the whole furnished corner to its allocated bay, preserving object proportions.
                var initial=Bounds(prop);
                float fit=Mathf.Min(FurnitureScale,3.8f/initial.size.x,3.4f/initial.size.z,3.45f/initial.size.y);
                prop.transform.localScale *= fit;
                prop.transform.localPosition = new Vector3(local.x, 0, local.z);
                // Face the centre aisle using quarter turns, keeping each corner's footprint compact.
                prop.transform.localRotation=Quaternion.Euler(0,local.z>11 ? 0:180,0);
                slot.SetInteractionRadius(FurnitureInteractionRadius);
                var renderers=prop.GetComponentsInChildren<Renderer>();
                var artBounds=renderers[0].bounds;
                foreach(var renderer in renderers)artBounds.Encapsulate(renderer.bounds);
                // Furniture names in the infant scene use the original grid IDs.
                var furnitureRoot = room.transform.Find("ItemSlots");
                if (furnitureRoot == null) continue;
                foreach (Transform furniture in furnitureRoot)
                    if (furniture.name.StartsWith("Furniture_") &&
                        Vector2.Distance(new Vector2(furniture.localPosition.x, furniture.localPosition.z),
                            new Vector2(original.x, original.z)) < .1f)
                    {
                        furniture.localPosition=new Vector3(local.x,furniture.localPosition.y,local.z);
                        Hide(furniture);
                        var collider = furniture.GetComponent<BoxCollider>();
                        if (collider == null) continue;
                        // Fit the downloaded composition, including its backdrop and trees.
                        var worldSize=Vector3.Max(artBounds.size,new Vector3(1.3f,2.7f,1.3f));
                        var lossy=furniture.lossyScale;
                        collider.size=new Vector3(worldSize.x/Mathf.Abs(lossy.x),worldSize.y/Mathf.Abs(lossy.y),worldSize.z/Mathf.Abs(lossy.z));
                        var centre=artBounds.center;centre.y=room.transform.position.y+worldSize.y*.5f;
                        collider.center=furniture.InverseTransformPoint(centre);
                        slot.SetInteractionRadius(Mathf.Max(FurnitureInteractionRadius,(Mathf.Max(worldSize.x,worldSize.z)*.5f+.45f)/.8f));
                        var obstacle = furniture.GetComponent<NavMeshObstacle>();
                        if (obstacle == null) obstacle = furniture.gameObject.AddComponent<NavMeshObstacle>();
                        obstacle.shape = NavMeshObstacleShape.Box;
                        obstacle.center = collider.center;
                        obstacle.size = collider.size;
                        obstacle.carving = true;
                        obstacle.carveOnlyStationary = false;
                    }
            }
            var atmosphere=room.GetComponent<RoomAtmosphere>() ?? room.gameObject.AddComponent<RoomAtmosphere>();
            atmosphere.Configure(room);
        }

        public static Vector3 LayoutPoint(Vector3 original)
        {
            Vector2[] before={new Vector2(5,17),new Vector2(12,18),new Vector2(19,17),new Vector2(5,5),new Vector2(12,4),new Vector2(19,5),new Vector2(3,14),new Vector2(21,14),new Vector2(8,20),new Vector2(16,20),new Vector2(8,2),new Vector2(16,2),new Vector2(3,20)};
            Vector2[] after={new Vector2(5.5f,14.2f),new Vector2(12,14.2f),new Vector2(18.5f,14.2f),new Vector2(6.2f,7.2f),new Vector2(9.1f,3),new Vector2(17.8f,7.2f),new Vector2(3.3f,18.7f),new Vector2(20.7f,18.7f),new Vector2(9.1f,18.7f),new Vector2(14.9f,18.7f),new Vector2(3.3f,3),new Vector2(20.7f,3),new Vector2(14.9f,3)};
            int closest=0;float distance=float.PositiveInfinity;
            for(int i=0;i<before.Length;i++){float d=Vector2.Distance(new Vector2(original.x,original.z),before[i]);if(d<distance){distance=d;closest=i;}}
            return new Vector3(after[closest].x,original.y,after[closest].y);
        }
        static Bounds Bounds(GameObject root)
        {var rs=root.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}

        static Material Mat(string name) => Resources.Load<Material>("RoomArt/Materials/" + name);
        public static void ApplyEnding(Transform room)
        {
            if(room.Find(RootName)!=null)return;
            var prefab=Resources.Load<GameObject>("RoomArt/Decor/MiddleAge");if(prefab==null)return;
            Object.Instantiate(prefab,room,false).name=RootName;
            foreach(Transform child in room)
            {
                if(child.name=="Living Room Rug" || child.name=="Small Table" || child.name=="Empty Parent Seat")Hide(child);
                var renderer=child.GetComponent<Renderer>();if(renderer==null)continue;
                if(child.name=="Floor")renderer.sharedMaterial=Mat("YoungAdultFloor");
                else if(child.name.Contains("Wall") || child.name.StartsWith("West"))renderer.sharedMaterial=Mat("YoungAdultWall");
            }
        }
        static void Hide(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        }
    }
}
