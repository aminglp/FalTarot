using UnityEngine;
using System.Collections.Generic;

namespace Tarot.Game
{
    // Surface of revolution. Each change of radius forms a distinct lip or inlay.
    internal static class CrystalStand
    {
        public static Mesh Create(Vector2[] profile, int segments)
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            for (int j = 0; j < profile.Length; j++)
            {
                float y = profile[j].y, r = profile[j].x;
                for (int k = 0; k <= segments; k++)
                {
                    float f = k / (float)segments;
                    float a = f * Mathf.PI * 2;
                    points.Add(new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a)));
                    uv.Add(new Vector2(f, j / (profile.Length - 1f)));
                    if (j == 0 || k == 0) continue;
                    int d = points.Count - 1, b = d - segments - 1;
                    indices.AddRange(new[] { b - 1, b, d, d, d - 1, b - 1 });
                }
            }
            var mesh = new Mesh { name = "Turned brass pedestal" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
