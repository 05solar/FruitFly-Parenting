using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FruitFlyParenting.Editor
{
    public static partial class RoomArtSetup
    {
        static GameObject SoftFurniture(string name,Transform parent,Vector3 at,float width)
        {
            bool bed=name=="bedSingle" || name=="bedBunk";
            if(!bed && name!="pillow" && name!="pillowBlue")return null;
            var root=new GameObject(name);root.transform.SetParent(parent,false);
            var body=new GameObject(bed ? "Upholstered oak bed" : "Woven cushion");body.transform.SetParent(root.transform,false);
            var t=body.transform;
            if(bed)
            {
                foreach(float x in new[]{-.45f,.45f})foreach(float z in new[]{-.85f,.85f})
                    Rounded(t,"Turned oak foot",new Vector3(x,.14f,z),new Vector3(.09f,.28f,.09f),.035f,"InteriorOak");
                Rounded(t,"Oak frame",new Vector3(0,.3f,0),new Vector3(1.12f,.19f,2.12f),.045f,"InteriorOak");
                Rounded(t,"Upholstered headboard",new Vector3(0,.62f,.99f),new Vector3(1.13f,1.03f,.13f),.055f,"DetailedWeave");
                Rounded(t,"Mattress piping",new Vector3(0,.405f,-.03f),new Vector3(1.05f,.075f,1.99f),.035f,"InteriorIvory");
                Rounded(t,"Linen mattress",new Vector3(0,.48f,-.03f),new Vector3(1.04f,.17f,1.98f),.07f,"DetailedWeave");
                Rounded(t,"Folded duvet",new Vector3(0,.575f,-.32f),new Vector3(1.055f,.085f,1.29f),.038f,"InteriorLinen");
                Rounded(t,"Duvet fold",new Vector3(0,.62f,.2f),new Vector3(1.05f,.065f,.25f),.03f,"DetailedWeave");
                var pillow=Rounded(t,"Soft pillow",new Vector3(0,.63f,.66f),new Vector3(.76f,.17f,.41f),.08f,"DetailedWeave");
                pillow.transform.localRotation=Quaternion.Euler(-8,0,0);
            }
            else
            {
                Rounded(t,"Stitched cushion",new Vector3(0,.085f,0),new Vector3(.52f,.17f,.46f),.083f,"DetailedWeave");
                Rounded(t,"Cushion piping",new Vector3(0,.08f,0),new Vector3(.527f,.018f,.467f),.008f,"InteriorLinen");
            }
            var bounds=Bounds(root);float scale=width/Mathf.Max(bounds.size.x,bounds.size.z);
            t.localScale=Vector3.one*scale;root.transform.localPosition=at;return root;
        }
        static GameObject Rounded(Transform parent,string name,Vector3 at,Vector3 size,float radius,string material)
        {
            Directory.CreateDirectory(Root+"Meshes");
            string key=string.Format(System.Globalization.CultureInfo.InvariantCulture,"Rounded_{0:F3}_{1:F3}_{2:F3}_{3:F3}",size.x,size.y,size.z,radius);
            string path=Root+"Meshes/"+key+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null)
            {
                var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
                var half=size*.5f;var inner=half-Vector3.one*radius;
                // Extra samples are concentrated at the bevel, with shared analytic
                // normals across face seams. Flat faces stay flat instead of ballooning.
                float[] Knots(float h)=>new[]{-h,-h+radius*.13f,-h+radius*.5f,-h+radius,0,h-radius,h-radius*.5f,h-radius*.13f,h};
                Vector3[] axes={Vector3.right,Vector3.up,Vector3.forward};
                for(int face=0;face<6;face++)
                {
                    int axis=face/2;float sign=face%2==0 ? 1:-1;
                    int u=(axis+1)%3,v=(axis+2)%3;var us=Knots(half[u]);var vs=Knots(half[v]);int offset=vertices.Count;
                    for(int y=0;y<9;y++)for(int x=0;x<9;x++)
                    {
                        var p=axes[axis]*half[axis]*sign+axes[u]*us[x]+axes[v]*vs[y];
                        var core=new Vector3(Mathf.Clamp(p.x,-inner.x,inner.x),Mathf.Clamp(p.y,-inner.y,inner.y),Mathf.Clamp(p.z,-inner.z,inner.z));
                        var n=(p-core).normalized;vertices.Add(core+n*radius);normals.Add(n);
                        uv.Add(new Vector2(us[x]/size[u]+.5f,vs[y]/size[v]+.5f));
                    }
                    for(int y=0;y<8;y++)for(int x=0;x<8;x++)
                    {
                        int a=offset+y*9+x,b=a+1,c=a+9,d=c+1;
                        if(sign>0)triangles.AddRange(new[]{a,b,c,b,d,c});else triangles.AddRange(new[]{a,c,b,b,c,d});
                    }
                }
                mesh=new Mesh{name=key};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);
            }
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.transform.localPosition=at;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=Materials[material];return go;
        }
    }
}
