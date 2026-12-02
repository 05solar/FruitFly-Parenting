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
        public const float InteriorDepth = 32f;
        public const float InteriorWidth = 18f;
        public const float WestWallX = 3f, EastWallX = 21f;
        public const float SouthWallZ = -5f, NorthWallZ = 27f;
        static readonly HashSet<string> OldProps = new HashSet<string>
        {
            "Low Cushion", "Play Ball", "Sensory Block", "Cushion", "Pillow", "Picture Book",
            "Screen", "Bright Page", "Crawling Arch", "Snack Box", "Playground Floor",
            "Bookshelf Mural", "Painted Book", "Sky Mural", "Painted Cloud", "Sports Ground",
            "Painted School Locker", "Locker Handle", "Night Window", "Track Line",
            "Apartment Rug", "Office Flooring", "Gym Mat", "Office Window", "Painted City Building",
            "Apartment Picture", "Pinned Personal Note", "Ceiling Mobile"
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
            ExpandShell(room.transform);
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
                    // The physical north wall stays solid; the new window surrounds
                    // render its opaque areas and reveal the garden through openings.
                    if(child.name=="Wall_North") wall.enabled=false;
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
                float fit=Mathf.Min(FurnitureScale,3.8f/initial.size.x,2.8f/initial.size.z,2.35f/initial.size.y);
                // Table groups use human dimensions, not an arbitrary miniature multiplier.
                Transform table=null;
                foreach(Transform piece in prop.transform)
                    if(piece.name=="table" || piece.name=="tableCloth" || piece.name=="desk" || piece.name=="deskCorner") {table=piece;break;}
                if(table!=null)
                {
                    float tableHeight=room.Stage==LifeStage.Infant ? .62f:room.Stage==LifeStage.Childhood ? .68f:.78f;
                    fit=Mathf.Min(tableHeight/Bounds(table.gameObject).size.y,3.8f/initial.size.x,2.8f/initial.size.z,2.35f/initial.size.y);
                }
                prop.transform.localScale *= fit;
                // The authored back is +Z. Keep it just in front of the wall panel,
                // rather than leaving shallow cabinets floating in the middle of a bay.
                float backOffset=1.39f-art.transform.InverseTransformPoint(Bounds(prop).max).z;
                // Face the centre aisle using quarter turns, keeping each corner's footprint compact.
                prop.transform.localRotation=Quaternion.Euler(0,FurnitureYaw(local),0);
                prop.transform.localPosition=new Vector3(local.x,0,local.z)+prop.transform.localRotation*new Vector3(0,0,backOffset);
                var zone=Resources.Load<GameObject>("RoomArt/Zones/"+room.Stage+"_"+ZoneKind(slot.ItemId));
                if(zone!=null)
                {
                    var setting=Object.Instantiate(zone,art.transform,false);
                    setting.transform.localPosition=new Vector3(local.x,0,local.z);
                    setting.transform.localRotation=prop.transform.localRotation;
                }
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
            Debug.Log($"ROOM_INTERIOR_READY: {room.Stage}; {InteriorWidth}x{InteriorDepth}m; {room.ItemSlots.Count} activity areas.");
        }

        public static Vector3 LayoutPoint(Vector3 original)
        {
            Vector2[] before={new Vector2(5,17),new Vector2(12,18),new Vector2(19,17),new Vector2(5,5),new Vector2(12,4),new Vector2(19,5),new Vector2(3,14),new Vector2(21,14),new Vector2(8,20),new Vector2(16,20),new Vector2(8,2),new Vector2(16,2),new Vector2(3,20)};
            Vector2[] after={new Vector2(5.3f,25.2f),new Vector2(9.8f,25.2f),new Vector2(14.2f,25.2f),new Vector2(6,-3.2f),new Vector2(12,-3.2f),new Vector2(18,-3.2f),new Vector2(WestWallX+1.65f,20),new Vector2(EastWallX-1.65f,20),new Vector2(18.7f,25.2f),new Vector2(WestWallX+1.65f,7),new Vector2(WestWallX+1.65f,2),new Vector2(EastWallX-1.65f,2),new Vector2(EastWallX-1.65f,7)};
            int closest=0;float distance=float.PositiveInfinity;
            for(int i=0;i<before.Length;i++){float d=Vector2.Distance(new Vector2(original.x,original.z),before[i]);if(d<distance){distance=d;closest=i;}}
            return new Vector3(after[closest].x,original.y,after[closest].y);
        }
        public static float FurnitureYaw(Vector3 at) => at.z>23 ? 0 : at.z<0 ? 180 : at.x<5 ? 270 : 90;
        public static string ZoneKind(string id)
        {
            string key=id.Substring(id.IndexOf('_')+1);
            if(new HashSet<string>{"walk","park","stars","dayoff","quit","soccer","stadium","training","selection","ball","crawl"}.Contains(key))return "Garden";
            if(new HashSet<string>{"dinner","family","birthday","snack","job"}.Contains(key))return "Dining";
            if(new HashSet<string>{"bed","hug","parents","counsel","independence","camp"}.Contains(key))return "Lounge";
            if(new HashSet<string>{"performance","nightgame","gambling","arcade","star"}.Contains(key))return "Music";
            if(new HashSet<string>{"club","workshop","craft","theft"}.Contains(key))return "Workshop";
            return "Study";
        }
        static void ExpandShell(Transform room)
        {
            // Narrow the living area without scaling furniture or changing the corridor
            // endpoints. Short entrance recesses connect the inset walls to the doors.
            foreach (Transform child in room)
            {
                var p=child.localPosition; var s=child.localScale;
                if(child.name=="Floor") { s.x=InteriorWidth; s.z=InteriorDepth; p.z=11; }
                else if(child.name=="Wall_South") { p.z-=5; s.x=InteriorWidth+.6f; }
                else if(child.name=="Wall_North") { p.z+=5; s.x=InteriorWidth+.6f; }
                else if(child.name.StartsWith("Wall_") && child.name.EndsWith("_South")) { p.z-=2.5f; s.z+=5; }
                else if(child.name.StartsWith("Wall_") && child.name.EndsWith("_North")) { p.z+=2.5f; s.z+=5; }
                if(child.name.StartsWith("Wall_West_"))p.x+=WestWallX;
                if(child.name.StartsWith("Wall_East_"))p.x-=WestWallX;
                child.localPosition=p; child.localScale=s;
            }
            foreach(float x in new[]{WestWallX*.5f,24-WestWallX*.5f})
            {
                EntranceBox(room,"Entrance floor",new Vector3(x,-.1f,11),new Vector3(WestWallX,.2f,3),"Floor");
                EntranceBox(room,"Entrance ceiling",new Vector3(x,4.85f,11),new Vector3(WestWallX,.14f,3.3f),"Wall_South");
                foreach(float z in new[]{9.35f,12.65f})
                    EntranceBox(room,"Entrance wall",new Vector3(x,2.4f,z),new Vector3(WestWallX,4.8f,.3f),"Wall_South");
            }
        }
        static void EntranceBox(Transform room,string name,Vector3 at,Vector3 size,string materialSource)
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;
            box.transform.SetParent(room,false);box.transform.localPosition=at;box.transform.localScale=size;
            var controller=room.GetComponent<RoomController>();
            box.GetComponent<Renderer>().sharedMaterial=Mat(controller.Stage+(materialSource=="Floor" ? "Floor":"Wall"));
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
                if(child.name=="House Key" || child.name=="Travel Tickets" || child.name=="Birthday Candle" || child.name=="Debt Documents Board")
                    child.localPosition+=Vector3.down*.65f;
                if(child.name=="Calendar Board")child.localPosition=new Vector3(18,2.5f,21.5f);
                if(child.name=="Living Room Rug" || child.name=="Small Table" || child.name=="Empty Parent Seat")
                { Hide(child);foreach(var collider in child.GetComponentsInChildren<Collider>())collider.enabled=false; }
                var renderer=child.GetComponent<Renderer>();if(renderer==null)continue;
                if(child.name=="Floor")renderer.sharedMaterial=Mat("MiddleAgeFloor");
                else if(child.name.Contains("Wall") || child.name.StartsWith("West"))renderer.sharedMaterial=Mat("MiddleAgeWall");
            }
        }
        static void Hide(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        }
    }
}
