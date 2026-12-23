using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A model with painted surfaces (0.12.1). Every such model shares one sheet of surfaces, which has a version for each
    /// grade: rusty and scratched when plain, polished when Exquisite.
    /// </summary>
    public sealed class PaintedModel : MonoBehaviour
    {
        [SerializeField] private Renderer model;
        [SerializeField] private Material[] grades = new Material[0];
        [Tooltip("One for each weapon of this kind (0.12.2).")]
        [SerializeField] private Mesh[] looks = new Mesh[0];

        public int Grade { get; private set; }

        public int Look { get; private set; }

        public IReadOnlyList<Mesh> Looks => looks;

        public void Configure(Renderer shown, Material[] byGrade, params Mesh[] byLook)
        {
            model = shown;
            grades = byGrade;
            looks = byLook;
        }

        /// <summary>Shows one weapon of this kind. One from a newer version shows as the plainest.</summary>
        public void ShowLook(int look)
        {
            Look = look >= 0 && look < looks.Length ? look : 0;
            if (looks.Length > 0)
            {
                model.GetComponent<MeshFilter>().sharedMesh = looks[Look];
            }
        }

        /// <summary>Shows how well made it is: 0 plain, 1 Fine, 2 Superior, 3 Exquisite.</summary>
        public void ShowGrade(int grade)
        {
            Grade = Mathf.Clamp(grade, 0, grades.Length - 1);
            // The painted part comes first; a lit fuse, say, keeps its own.
            Material[] worn = model.sharedMaterials;
            worn[0] = grades[Grade];
            model.sharedMaterials = worn;
        }
    }
}
