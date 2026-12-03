using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronPulse.Editor
{
    // Each deck is one render mesh with shared materials and a separate continuous
    // collision shell. Panel seams, light strips and pad markings are real geometry.
    internal sealed class IPGridMesh
    {
        internal const int Floor = 0, FloorAlt = 1, Wall = 2, WallAlt = 3, Seam = 4,
            Graphite = 5, Accent = 6, Signal = 7, MaterialCount = 8;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<int>[] triangles;

        internal IPGridMesh(int materialCount = MaterialCount)
        {
            triangles = new List<int>[materialCount];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, int material)
        {
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; i++) normals.Add(normal);
            var list = triangles[material];
            if (Vector3.Cross(b - a, c - a).sqrMagnitude > .0000001f)
            { list.Add(start); list.Add(start + 1); list.Add(start + 2); }
            if (Vector3.Cross(c - a, d - a).sqrMagnitude > .0000001f)
            { list.Add(start); list.Add(start + 2); list.Add(start + 3); }
        }

        internal void Write(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices); mesh.SetNormals(normals);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateBounds();
        }

        static Vector3 Sample(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v) =>
            Vector3.LerpUnclamped(Vector3.LerpUnclamped(a, d, u), Vector3.LerpUnclamped(b, c, u), v);

        void Panels(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, int material, int checker)
        {
            Quad(a, b, c, d, normal, Seam);
            float width = Mathf.Max((d - a).magnitude, (c - b).magnitude);
            float height = Mathf.Max((b - a).magnitude, (c - d).magnitude);
            int across = Mathf.Max(1, Mathf.RoundToInt(width / 1.25f));
            int up = Mathf.Max(1, Mathf.RoundToInt(height / 1.25f));
            float insetX = .025f / Mathf.Max(width, .1f), insetY = .025f / Mathf.Max(height, .1f);
            Vector3 surface = normal * .009f;
            for (int j = 0; j < up; j++)
            for (int i = 0; i < across; i++)
            {
                float l = (float)i / across + insetX, r = (float)(i + 1) / across - insetX;
                float low = (float)j / up + insetY, high = (float)(j + 1) / up - insetY;
                Quad(Sample(a,b,c,d,l,low) + surface, Sample(a,b,c,d,l,high) + surface,
                     Sample(a,b,c,d,r,high) + surface, Sample(a,b,c,d,r,low) + surface,
                     normal, material + ((i + j + checker) & 1));
            }
        }

        void Strip(Vector3 start, Vector3 end, Vector3 width, Vector3 normal, int material) =>
            Quad(start, start + width, end + width, end, normal, material);

        internal void Deck(IPGridLayout layout, IPGridMesh collision)
        {
            for (int cell = 0; cell < IPGridLayout.CellCount; cell++)
            {
                var sw = layout.Point(cell,0,0); var nw = layout.Point(cell,0,1);
                var ne = layout.Point(cell,1,1); var se = layout.Point(cell,1,0);
                var normal = Vector3.Cross(nw - sw, se - sw).normalized;
                collision.Quad(sw, nw, ne, se, normal, 0);
                Panels(sw, nw, ne, se, normal, Floor, 0);
                Edge(layout, cell, Vector2Int.left,  sw, nw, collision);
                Edge(layout, cell, Vector2Int.up,    nw, ne, collision);
                Edge(layout, cell, Vector2Int.right, ne, se, collision);
                Edge(layout, cell, Vector2Int.down,  se, sw, collision);
                if (layout.IsPad(cell))
                {
                    var centre = layout.Point(cell) + Vector3.up * .02f;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        Quaternion q = Quaternion.Euler(0, corner * 90f, 0);
                        var p = centre + q * new Vector3(-1, 0, -1);
                        Strip(p, p + q * Vector3.right * .60f, q * Vector3.forward * .075f, Vector3.up, Signal);
                        Strip(p, p + q * Vector3.right * .075f, q * Vector3.forward * .60f, Vector3.up, Signal);
                    }
                }
            }
        }

        void Edge(IPGridLayout layout, int cell, Vector2Int direction, Vector3 start, Vector3 end, IPGridMesh collision)
        {
            int neighbor = IPGridLayout.Neighbor(cell, direction);
            var lowStart = start; var lowEnd = end;
            if (neighbor < 0) lowStart.y = lowEnd.y = -4f;
            else
            {
                var origin = layout.Point(neighbor, 0, 0);
                lowStart.y = layout.Height(neighbor, (start.x-origin.x)/IPGridLayout.CellSize, (start.z-origin.z)/IPGridLayout.CellSize);
                lowEnd.y = layout.Height(neighbor, (end.x-origin.x)/IPGridLayout.CellSize, (end.z-origin.z)/IPGridLayout.CellSize);
            }
            float h0 = start.y - lowStart.y, h1 = end.y - lowEnd.y;
            if (Mathf.Max(h0, h1) <= .001f) return;
            if (h0 < 0 || h1 < 0)
            {
                Vector3 crossing = Vector3.Lerp(start, end, h0 / (h0 - h1));
                if (h0 < 0) start = lowStart = crossing; else end = lowEnd = crossing;
            }
            Vector3 normal = new Vector3(direction.x, 0, direction.y);
            collision.Quad(lowEnd, end, start, lowStart, normal, 0);
            Panels(lowEnd, end, start, lowStart, normal, Wall, 0);
            if (Mathf.Min(h0, h1) < .35f) return;
            Vector3 offset = normal * .024f - Vector3.up * .23f;
            int trim = layout.Tile(cell) == 'H' ? Signal : Accent;
            Strip(Vector3.Lerp(end,start,.035f)+offset, Vector3.Lerp(end,start,.965f)+offset,
                  Vector3.up * .14f, normal, trim);
            if (layout.Tile(cell) == 'H')
            {
                var tip = Vector3.Lerp(start, end, .13f) + normal * .028f - Vector3.up * .44f;
                Vector3 along = (start - end).normalized * .09f;
                Strip(tip - Vector3.up * 1.2f, tip - Vector3.up * 1.2f + along, Vector3.up * 1.2f, normal, trim);
            }
        }

        internal void Box(Vector3 center, Vector3 size, int material)
        {
            var a = center-size*.5f; var b = center+size*.5f;
            Vector3 S(float x,float y,float z) => new Vector3(x,y,z);
            Quad(S(a.x,b.y,a.z),S(a.x,b.y,b.z),S(b.x,b.y,b.z),S(b.x,b.y,a.z),Vector3.up,material);
            Quad(S(a.x,a.y,b.z),S(a.x,b.y,b.z),S(a.x,b.y,a.z),S(a.x,a.y,a.z),Vector3.left,material);
            Quad(S(b.x,a.y,a.z),S(b.x,b.y,a.z),S(b.x,b.y,b.z),S(b.x,a.y,b.z),Vector3.right,material);
            Quad(S(a.x,a.y,a.z),S(a.x,b.y,a.z),S(b.x,b.y,a.z),S(b.x,a.y,a.z),Vector3.back,material);
            Quad(S(b.x,a.y,b.z),S(b.x,b.y,b.z),S(a.x,b.y,b.z),S(a.x,a.y,b.z),Vector3.forward,material);
            Quad(S(a.x,a.y,b.z),S(a.x,a.y,a.z),S(b.x,a.y,a.z),S(b.x,a.y,b.z),Vector3.down,material);
        }

        void Arc(Vector3 center, Vector3 right, Vector3 up, float radius, float width, float start, float end, int material)
        {
            int count = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(end-start)/4f));
            Vector3 normal = Vector3.Cross(up,right).normalized;
            Vector3 Axis(float t) => right * Mathf.Cos(t * Mathf.Deg2Rad) + up * Mathf.Sin(t * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                var a = Axis(Mathf.Lerp(start,end,(float)i/count));
                var b = Axis(Mathf.Lerp(start,end,(float)(i+1)/count));
                var p0 = center+a*radius; var p1 = center+b*radius;
                var p2 = center+b*(radius+width); var p3 = center+a*(radius+width);
                Quad(p0,p1,p2,p3,normal,material); Quad(p3,p2,p1,p0,-normal,material);
            }
        }

        internal void SpawnRing() => Arc(Vector3.zero,Vector3.right,Vector3.forward,1.05f,.085f,0,360,0);

        internal void Skyline()
        {
            var rng = new System.Random(5348);
            for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 38; i++)
            {
                float angle = (i + .4f * layer) * 2f * Mathf.PI / 38f;
                float radius = 68 + layer * 31 + rng.Next(0,9);
                var position = new Vector3(Mathf.Sin(angle)*radius, 0, Mathf.Cos(angle)*radius);
                float top = rng.Next(-6,13) + layer*3, width = rng.Next(4,10), depth = rng.Next(4,9);
                position.y = (-30 + top) * .5f;
                Box(position, new Vector3(width,30+top,depth), Graphite);
                if (i % 4 == 0)
                {
                    var upper = new Vector3(position.x,top+1.75f,position.z);
                    Box(upper,new Vector3(width*.67f,3.5f,depth*.72f),Graphite);
                    Box(upper+Vector3.up*2.7f,new Vector3(.16f,2.1f,.16f),Wall);
                }
                if (i % 3 != 1) continue;
                var crown = new Vector3(position.x,top+.08f,position.z);
                Box(crown,new Vector3(width*.98f,.15f,depth*.98f), Wall);
                var dash = new Vector3(position.x-width*.23f,top-1.6f,position.z-depth*.5f-.025f);
                Box(dash,new Vector3(.13f,2.1f,.055f), Accent);
            }
            var halo = new Vector3(-30,20,62);
            var right = new Vector3(.88f,0,.47f).normalized;
            Arc(halo,right,Vector3.up,10.8f,.42f,14,284,Accent);
            Arc(halo,right,Vector3.up,10.8f,.42f,287,353,Signal);
            Arc(halo,right,Vector3.up,11.65f,.10f,40,151,Accent);
            Arc(halo,right,Vector3.up,10.0f,.16f,200,270,Accent);
        }
    }
}
