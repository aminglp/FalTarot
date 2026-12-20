using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tarot.Game
{
    // A clockwise rounded perimeter faces the camera on local -Z.
    public sealed class TableGeometry : System.IDisposable
    {
        public readonly Mesh Ink, Edge, Plane;
        public TableGeometry(TableStyle style)
        {
            float a = style.aspect, r = style.corner;
            var pts = new List<Vector3>();
            for (int k = 0; k < 4; k++)
            {
                var center =
                    new Vector3((k == 0 || k == 3 ? 1 : -1) * (a * .5f - r), (k < 2 ? 1 : -1) * (.5f - r));
                for (int j = 0; j <= 6; j++)
                {
                    float t = (k + j / 6f) * Mathf.PI * .5f;
                    pts.Add(center + new Vector3(Mathf.Cos(t), Mathf.Sin(t)) * r);
                }
            }
            int n = pts.Count;
            var cap = new List<int>();
            var wall = new List<int>();
            var ring = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int j = 0; j < n; j++)
            {
                var p = pts[j];
                uv.Add(new Vector2(.5f + p.x / a, .5f + p.y));
                if (j > 0 && j < n - 1) cap.AddRange(new[] { 0, j + 1, j });
                ring.Add(p + Vector3.forward * style.thickness * .5f);
                ring.Add(p - Vector3.forward * style.thickness * .5f);
                int l = j * 2, m = (j + 1) % n * 2;
                wall.AddRange(new[] { l, l + 1, m, m, l + 1, m + 1 });
            }
            Ink = Make("Printed surface", pts.ToArray(), cap.ToArray(), uv.ToArray());
            Edge = Make("Gilt edge", ring.ToArray(), wall.ToArray(), null);
            Plane = Make("Table plane",
                         new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f),
                                 new Vector3(.5f, -.5f) },
                         new[] { 0, 1, 2, 2, 3, 0 },
                         new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
        }
        static Mesh Make(string name, Vector3[] vertices, int[] triangles, Vector2[] uv)
        {
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            if (uv != null) mesh.uv = uv;
            mesh.RecalculateNormals();
            return mesh;
        }
        public MeshRenderer Part(Transform parent, Mesh mesh, Material mat, string name)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }
        public void Dispose()
        {
            Object.Destroy(Ink);
            Object.Destroy(Edge);
            Object.Destroy(Plane);
        }
    }
}
