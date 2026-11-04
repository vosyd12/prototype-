using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public sealed class ArenaEnvironment : MonoBehaviour
    {
        private Mesh mesh;
        private Material material;

        public void Build(Rect bounds)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int y = -8; y <= 8; y++)
                for (int x = -5; x <= 5; x++)
                    Quad(vertices, colors, triangles, new Rect(x - .485f, y - .485f, .97f, .97f),
                        (x + y) % 2 == 0 ? new Color(.82f, .91f, .87f) : new Color(.85f, .93f, .89f));
            Color border = new Color(.38f, .64f, .52f);
            Quad(vertices, colors, triangles, new Rect(bounds.xMin - .03f, bounds.yMin, .06f, bounds.height), border);
            Quad(vertices, colors, triangles, new Rect(bounds.xMax - .03f, bounds.yMin, .06f, bounds.height), border);
            Quad(vertices, colors, triangles, new Rect(bounds.xMin, bounds.yMin - .03f, bounds.width, .06f), border);
            Quad(vertices, colors, triangles, new Rect(bounds.xMin, bounds.yMax - .03f, bounds.width, .06f), border);
            mesh = new Mesh { name = "ArenaGround" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            material = new Material(Shader.Find("Sprites/Default"));
            material.mainTexture = Texture2D.whiteTexture;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -10;
        }

        private static void Quad(List<Vector3> vertices, List<Color> colors, List<int> triangles, Rect rect, Color color)
        {
            int first = vertices.Count;
            vertices.Add(new Vector3(rect.xMin, rect.yMin));
            vertices.Add(new Vector3(rect.xMin, rect.yMax));
            vertices.Add(new Vector3(rect.xMax, rect.yMax));
            vertices.Add(new Vector3(rect.xMax, rect.yMin));
            for (int i = 0; i < 4; i++) colors.Add(color);
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
