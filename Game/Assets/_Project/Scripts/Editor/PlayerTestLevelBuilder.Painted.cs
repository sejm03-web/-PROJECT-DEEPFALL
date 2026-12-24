using System.Collections.Generic;
using Deepfall.Combat;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Puts painted models in the hand (0.12.1).</summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>Gives a shape in the hand the models of every weapon of its kind.</summary>
        private static Transform PaintHeld(Transform hand, string name, WeaponVisual kind)
        {
            Transform visual = new GameObject(name).transform;
            visual.SetParent(hand, false);
            Dictionary<string, Mesh> meshes = PaintedWeapons.Make();
            var grades = new List<Material>(PaintedSurfaces.Materials()) { PaintedSurfaces.Mastered() }.ToArray();
            Mesh[] looks = System.Array.ConvertAll(PaintedWeapons.Looks[kind], look => meshes[look]);
            GameObject part = ViewPart("Model", visual, Vector3.zero, Vector3.one, grades[0]);
            part.GetComponent<MeshFilter>().sharedMesh = looks[0];
            visual.gameObject.AddComponent<PaintedModel>().Configure(part.GetComponent<Renderer>(), grades, looks);
            return visual;
        }

        /// <summary>A painted shape as part of an enemy. One that glows as a warning needs a material of its own.</summary>
        internal static GameObject AddPainted(string name, Transform parent, string shape, bool warns = false)
        {
            AddShape(name, parent, PaintedWeapons.Make()[shape], warns ? PaintedSurfaces.Warning() : PaintedSurfaces.Materials()[0]);
            return parent.Find(name).gameObject;
        }
    }
}
