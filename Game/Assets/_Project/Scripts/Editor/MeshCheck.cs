using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Looks through every model made for the game for points a light can't be worked out at: they draw as black or blinding white (0.14.8).</summary>
    public static class MeshCheck
    {
        private static bool Bad(float f) => float.IsNaN(f) || float.IsInfinity(f);

        /// <summary>How many points have no way they face, or nowhere on the picture.</summary>
        public static int Faults(Mesh mesh, out string what)
        {
            int normals = 0, tangents = 0, places = 0, points = 0;
            foreach (Vector3 n in mesh.normals) { if (Bad(n.sqrMagnitude) || n.sqrMagnitude < 0.25f) { normals++; } }
            foreach (Vector4 t in mesh.tangents) { if (Bad(t.sqrMagnitude) || ((Vector3)t).sqrMagnitude < 0.25f) { tangents++; } }
            foreach (Vector2 u in mesh.uv) { if (Bad(u.sqrMagnitude)) { places++; } }
            foreach (Vector3 v in mesh.vertices) { if (Bad(v.sqrMagnitude)) { points++; } }
            bool none = mesh.vertexCount > 0 && mesh.normals.Length == 0;
            what = $"normals {normals}{(none ? " (none at all)" : "")}, tangents {tangents} of {mesh.tangents.Length}, places {places}, points {points} of {mesh.vertexCount}";
            return normals + tangents + places + points + (none ? 1 : 0);
        }

        public static void Report()
        {
            int all = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (part is Mesh mesh)
                    {
                        all++;
                        if (Faults(mesh, out string what) > 0)
                        {
                            Debug.Log($"MESHCHECK {path} [{mesh.name}]: {what}");
                        }
                    }
                }
            }

            Debug.Log($"MESHCHECK {all} looked at.");
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Materials/Painted" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                Debug.Log($"MESHCHECK material {m.name} {m.shader.name} smooth {m.GetFloat("_Smoothness")} metal {m.GetFloat("_Metallic")} bump {m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null} keys {string.Join(",", m.shaderKeywords)}");
            }
        }
    }
}
