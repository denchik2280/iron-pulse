using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronPulse
{
    /// <summary>Mesh batches for the authored city. Decoration has no gameplay colliders.</summary>
    public sealed class IPCityArt
    {
        sealed class Geometry
        {
            public readonly List<Vector3> vertices=new List<Vector3>();
            public readonly List<int> triangles=new List<int>();
        }
        readonly Dictionary<Material,Geometry> batches=new Dictionary<Material,Geometry>();
        readonly Transform parent;
        readonly string label;
        public IPCityArt(Transform parent,string label){this.parent=parent;this.label=label;}
        Geometry G(Material material)
        {
            if(!batches.TryGetValue(material,out var g)){g=new Geometry();batches.Add(material,g);}return g;
        }
        static void Face(Geometry g,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int k=g.vertices.Count;g.vertices.Add(a);g.vertices.Add(b);g.vertices.Add(c);g.vertices.Add(d);
            g.triangles.Add(k);g.triangles.Add(k+1);g.triangles.Add(k+2);g.triangles.Add(k);g.triangles.Add(k+2);g.triangles.Add(k+3);
        }
        public void Box(Vector3 centre,Vector3 size,Material material,Vector3 euler=default)
        {
            var g=G(material);Quaternion q=Quaternion.Euler(euler);Vector3 h=size*.5f;
            Vector3 a=centre+q*new Vector3(-h.x,-h.y,-h.z),b=centre+q*new Vector3(-h.x,h.y,-h.z),c=centre+q*new Vector3(h.x,h.y,-h.z),d=centre+q*new Vector3(h.x,-h.y,-h.z);
            Vector3 e=centre+q*new Vector3(-h.x,-h.y,h.z),f=centre+q*new Vector3(-h.x,h.y,h.z),j=centre+q*new Vector3(h.x,h.y,h.z),k=centre+q*new Vector3(h.x,-h.y,h.z);
            Face(g,a,b,c,d);Face(g,k,j,f,e);Face(g,e,f,b,a);Face(g,d,c,j,k);Face(g,b,f,j,c);Face(g,e,a,d,k);
        }
        public void Lobe(Vector3 centre,Vector3 radii,Material material,float seed=0f,int segments=16,int rings=10,Vector3 euler=default)
        {
            var g=G(material);int start=g.vertices.Count;Quaternion q=Quaternion.Euler(euler);
            for(int i=0;i<=rings;i++)
            {
                float p=-Mathf.PI*.5f+Mathf.PI*i/rings;
                for(int j=0;j<=segments;j++)
                {
                    float a=j*Mathf.PI*2f/segments;
                    float crease=1f+.055f*Mathf.Sin(a*5f+seed+p*3f)+.037f*Mathf.Cos(p*11f+a*2f+seed);
                    Vector3 v=new Vector3(Mathf.Cos(p)*Mathf.Cos(a),Mathf.Sin(p),Mathf.Cos(p)*Mathf.Sin(a));
                    g.vertices.Add(centre+q*Vector3.Scale(v,radii)*crease);
                }
            }
            for(int i=0;i<rings;i++)for(int j=0;j<segments;j++)
            {
                int a=start+i*(segments+1)+j,b=a+segments+1;
                g.triangles.Add(a);g.triangles.Add(b);g.triangles.Add(a+1);g.triangles.Add(a+1);g.triangles.Add(b);g.triangles.Add(b+1);
            }
        }
        public void Tube(Vector3[] points,float[] radii,Material material,int sides=9,bool ribbed=false)
        {
            var g=G(material);int start=g.vertices.Count;
            for(int i=0;i<points.Length;i++)
            {
                Vector3 direction=i==0?points[1]-points[0]:i==points.Length-1?points[i]-points[i-1]:points[i+1]-points[i-1];direction.Normalize();
                Vector3 up=Mathf.Abs(Vector3.Dot(direction,Vector3.up))>.92f?Vector3.right:Vector3.up;
                Vector3 x=Vector3.Cross(direction,up).normalized,y=Vector3.Cross(direction,x).normalized;
                for(int j=0;j<=sides;j++)
                {
                    float a=j*Mathf.PI*2f/sides;
                    float ring=ribbed?1f+.13f*Mathf.Sin(i*2.7f):1f;
                    g.vertices.Add(points[i]+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*radii[Mathf.Min(i,radii.Length-1)]*ring);
                }
            }
            for(int i=0;i<points.Length-1;i++)for(int j=0;j<sides;j++)
            {
                int a=start+i*(sides+1)+j,b=a+sides+1;
                g.triangles.Add(a);g.triangles.Add(a+1);g.triangles.Add(b);g.triangles.Add(a+1);g.triangles.Add(b+1);g.triangles.Add(b);
            }
        }
        public void Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float startRadius,float endRadius,Material mat,int sections=12,int sides=9,bool ribbed=false)
        {
            var p=new Vector3[sections+1];var r=new float[sections+1];
            for(int i=0;i<=sections;i++)
            {
                float t=(float)i/sections,u=1f-t;p[i]=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;r[i]=Mathf.Lerp(startRadius,endRadius,t);
            }
            Tube(p,r,mat,sides,ribbed);
        }
        public void Disc(Vector3 centre,float width,float height,Material mat,int segments=32)
        {
            var g=G(mat);int k=g.vertices.Count;g.vertices.Add(centre);
            for(int i=0;i<segments;i++){float a=i*Mathf.PI*2f/segments;g.vertices.Add(centre+new Vector3(Mathf.Cos(a)*width,Mathf.Sin(a)*height,0));}
            for(int i=0;i<segments;i++){g.triangles.Add(k);g.triangles.Add(k+1+(i+1)%segments);g.triangles.Add(k+1+i);}
        }
        public void Finish()
        {
            foreach(var pair in batches)
            {
                if(pair.Value.vertices.Count==0)continue;
                var mesh=new Mesh{name=label+" | "+pair.Key.name,indexFormat=pair.Value.vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(pair.Value.vertices);mesh.SetTriangles(pair.Value.triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                var obj=new GameObject(mesh.name);obj.transform.SetParent(parent,false);obj.isStatic=true;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=pair.Key;
                renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
            }
            batches.Clear();
        }
    }
}
