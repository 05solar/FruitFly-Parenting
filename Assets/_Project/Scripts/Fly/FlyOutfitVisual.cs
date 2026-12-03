using System.Linq;
using FruitFlyParenting.Corridor;
using UnityEngine;

namespace FruitFlyParenting.Fly
{
    // Shared by the actor and the collection's real 3D preview.
    public static class FlyOutfitVisual
    {
        static Mesh starMesh;
        static Material Material(string name)=>Resources.Load<Material>("FlyCharacter/Materials/"+name);
        static Transform Group(Transform parent,string name)
        { var t=new GameObject(name).transform;t.SetParent(parent,false);return t; }
        static void Shape(Transform parent,string name,PrimitiveType type,Vector3 at,Vector3 size,string material,Vector3 rotation=default)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=at;go.transform.localScale=size;go.transform.localRotation=Quaternion.Euler(rotation);
            Object.Destroy(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=Material(material);
        }
        public static void Prepare(Transform visual,LifeStage stage)
        {
            if(visual.Find("Outfit details")!=null)return;
            Group(visual,"Outfit details");
            foreach(var t in visual.GetComponentsInChildren<Transform>(true))
            {
                if(t.name=="Fitted sleeveless vest")t.localScale*=1.1f;
                if(t.name=="Asset Cap")t.localScale*=1.25f;
                if(t.name=="Asset Backpack")t.localScale*=1.8f;
            }
            var clothes=visual.Find(stage<LifeStage.Adolescence ? "Clothes":"Uniform");
            if(clothes==null)return;
            // The head sits towards +Z; accessories remain clear of the articulated wings.
            if(stage==LifeStage.Infant)
                Shape(clothes,"Coral bib",PrimitiveType.Sphere,new Vector3(0,.22f,.34f),new Vector3(.25f,.17f,.035f),"ClothCoral");
            if(stage==LifeStage.Adolescence)
            {
                Shape(clothes,"Left collar",PrimitiveType.Cube,new Vector3(-.065f,.38f,-.12f),new Vector3(.11f,.025f,.13f),"ClothCream",new Vector3(0,-28,0));
                Shape(clothes,"Right collar",PrimitiveType.Cube,new Vector3(.065f,.38f,-.12f),new Vector3(.11f,.025f,.13f),"ClothCream",new Vector3(0,28,0));
                Shape(clothes,"Gold tie",PrimitiveType.Cube,new Vector3(0,.393f,-.23f),new Vector3(.055f,.025f,.2f),"ClothGold");
            }
            if(stage==LifeStage.YoungAdult)
            {
                Shape(clothes,"Scarf collar",PrimitiveType.Sphere,new Vector3(0,.4f,-.1f),new Vector3(.36f,.055f,.13f),"ClothGold");
                Shape(clothes,"Scarf tail",PrimitiveType.Cube,new Vector3(-.19f,.32f,-.22f),new Vector3(.09f,.035f,.35f),"ClothGold",new Vector3(0,-18,28));
            }
            if(stage==LifeStage.MiddleAge)
            {
                var model=visual.Find("Downloaded Fly");
                var eyes=model.GetComponentsInChildren<Renderer>().Where(r=>r.sharedMaterials.Any(m=>m!=null && m.name=="Eyes")).ToArray();
                if(eyes.Length>0)
                {
                    var bounds=eyes[0].bounds;foreach(var eye in eyes)bounds.Encapsulate(eye.bounds);
                    var at=visual.InverseTransformPoint(bounds.center);float span=bounds.size.x/visual.lossyScale.x;
                    for(int side=-1;side<=1;side+=2)
                    {
                        var ring=Group(clothes,"Round glasses");ring.localPosition=at+new Vector3(side*span*.26f,0,bounds.extents.z/visual.lossyScale.z+.008f);
                        for(int i=0;i<16;i++)
                        {
                            float a=i*Mathf.PI/8;float radius=span*.24f;
                            Shape(ring,"Frame",PrimitiveType.Cube,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0),new Vector3(.012f,radius*.42f,.015f),"ClothNavy",new Vector3(0,0,i*22.5f));
                        }
                    }
                    Shape(clothes,"Glasses bridge",PrimitiveType.Cube,at+Vector3.forward*(bounds.extents.z/visual.lossyScale.z+.008f),new Vector3(span*.12f,.012f,.015f),"ClothNavy");
                }
                var star=Group(visual,"Alternative");
                var garment=Object.Instantiate(clothes.Find("Fitted sleeveless vest").gameObject,star,false);
                foreach(var r in garment.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Material("ClothNavy")).ToArray();
                Shape(star,"Golden headband",PrimitiveType.Sphere,new Vector3(0,.4f,.35f),new Vector3(.28f,.035f,.13f),"ClothGold");
                var badge=Group(star,"Golden star");badge.localPosition=new Vector3(0,.46f,.41f);badge.localScale=Vector3.one*.1f;
                badge.gameObject.AddComponent<MeshFilter>().sharedMesh=Star();badge.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Material("ClothGold");
                Shape(star,"Star cloak",PrimitiveType.Sphere,new Vector3(0,.25f,-.3f),new Vector3(.54f,.045f,.5f),"ClothCoral");
                star.gameObject.SetActive(false);
            }
        }
        static Mesh Star()
        {
            if(starMesh!=null)return starMesh;
            var vertices=new Vector3[11];var triangles=new int[30];
            for(int i=0;i<10;i++)
            {
                float angle=i*Mathf.PI/5, radius=i%2==0 ? 1:.43f;
                vertices[i+1]=new Vector3(Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius,0);
                triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=(i+1)%10+1;
            }
            starMesh=new Mesh { name="Five point costume star",vertices=vertices,triangles=triangles };starMesh.RecalculateNormals();starMesh.RecalculateBounds();return starMesh;
        }
        public static void Select(Transform visual,OutfitEntry entry)
        {
            Prepare(visual,entry.Stage);
            var normal=visual.Find("Uniform");var alternate=visual.Find("Alternative");
            if(normal!=null)normal.gameObject.SetActive(!entry.Alternative);
            if(alternate!=null)alternate.gameObject.SetActive(entry.Alternative);
        }
    }
}
