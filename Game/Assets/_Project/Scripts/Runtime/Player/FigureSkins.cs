using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// The colouring of each person you can be (0.12.3). Heads are each their own; a body and feet are shared, and take their
    /// skin from elsewhere on the painted sheet. Hands are shared too, with a picture for each person (0.15.1).
    /// </summary>
    public class FigureSkins : MonoBehaviour
    {
        private static readonly int Place = Shader.PropertyToID("_BaseMap_ST");

        [Tooltip("How far up the painted sheet each person's skin is from the first's.")]
        [SerializeField] private float[] shifts = new float[0];

        [Tooltip("Which of them have a woman's build, with everything they wear cut to fit.")]
        [SerializeField] private bool[] women = new bool[0];

        [Tooltip("How much nearer the middle a woman's arms begin, in metres.")]
        [SerializeField] private float narrower;

        [Tooltip("The skin of each person's hands.")]
        [SerializeField] private Material[] hands = new Material[0];

        [Tooltip("How each weapon is held.")]
        [SerializeField] private GripBook grips;

        [Tooltip("The man's body and the woman's without the skin that no chest piece ever lets you see (0.20.7).")]
        [SerializeField] private Mesh[] covered = new Mesh[0];

        public IReadOnlyList<Material> Hands => hands;

        public GripBook Grips => grips;

        public int Count => shifts.Length;

        public void Configure(float[] skins, bool[] women, float narrower, Material[] hands, GripBook grips, Mesh[] covered)
        {
            shifts = skins;
            this.women = women;
            this.narrower = narrower;
            this.hands = hands;
            this.grips = grips;
            this.covered = covered;
        }

        public bool IsWoman(int person) => person < women.Length && women[person];

        public float Narrower(int person) => IsWoman(person) ? narrower : 0f;

        /// <summary>What is left of someone's body to draw beneath a chest piece, so that no skin comes out through cloth as it bunches.</summary>
        public Mesh Covered(int person) => covered[IsWoman(person) ? 1 : 0];

        /// <summary>Gives a pair of hands to someone. One from a newer version has the first person's.</summary>
        public void ShowHands(int person, GameObject pair)
        {
            var model = pair.GetComponent<Renderer>();
            Material[] worn = model.sharedMaterials;
            worn[worn.Length - 1] = hands[person < hands.Length ? person : 0];
            model.sharedMaterials = worn;
        }

        public void Show(int person, params GameObject[] pieces)
        {
            var block = new MaterialPropertyBlock();
            block.SetVector(Place, new Vector4(1f, 1f, 0f, person < shifts.Length ? shifts[person] : 0f));
            foreach (GameObject piece in pieces)
            {
                piece.GetComponent<Renderer>().SetPropertyBlock(block);
            }
        }
    }
}
