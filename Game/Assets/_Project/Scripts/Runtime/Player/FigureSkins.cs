using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// The colouring of each person you can be (0.12.3). Heads are each their own; a body, hands and feet are shared, and
    /// take their skin from elsewhere on the painted sheet.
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

        public int Count => shifts.Length;

        public void Configure(float[] skins, bool[] women, float narrower)
        {
            shifts = skins;
            this.women = women;
            this.narrower = narrower;
        }

        public bool IsWoman(int person) => person < women.Length && women[person];

        public float Narrower(int person) => IsWoman(person) ? narrower : 0f;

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
