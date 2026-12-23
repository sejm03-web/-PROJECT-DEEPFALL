using Deepfall.World;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Swaps an enemy's greybox body for a rigged monster from the art packs (0.6.0), when the pack is in the project:
    /// the model is taken from the dressing catalogue by name, the greybox shapes are hidden, the glowing eyes move
    /// onto its skull, and <see cref="EnemyRig"/> animates it. Without the pack the greybox body stays, as before.
    /// </summary>
    public sealed class EnemyBody : MonoBehaviour
    {
        [Tooltip("The catalogue name of the rigged model, such as Monster/Skeleton.")]
        [SerializeField] private string model = "Monster/Skeleton";
        [SerializeField] private EnemyController controller;
        [SerializeField] private EnemyVisuals visuals;
        [Tooltip("The body root the model goes under; it tilts as the enemy reels and falls.")]
        [SerializeField] private Transform bodyRoot;
        [Tooltip("Where the weapon is held: the weapon arm reaches for it.")]
        [SerializeField, Deepfall.Core.Optional] private Transform grip;
        [Tooltip("Greybox shapes hidden when the model is used.")]
        [SerializeField] private Renderer[] greybox = new Renderer[0];
        [Tooltip("Glowing eyes moved onto the model's head.")]
        [SerializeField] private Renderer[] eyes = new Renderer[0];
        [Tooltip("Tint over the model's texture, also used when it flashes from a hit.")]
        [SerializeField] private Color tint = new Color(0.78f, 0.8f, 0.72f);
        [Tooltip("How far the chest hangs forward at rest, in degrees.")]
        [SerializeField] private float slump = 10f;
        [Tooltip("How tall the model is made to stand, in metres; 0 keeps its own size.")]
        [SerializeField] private float height;
        [Tooltip("Moves on all fours, the arms as front legs (a beast such as a hound).")]
        [SerializeField] private bool prowl;
        [Tooltip("When prowling, how far back the model sits so its head is where the bite is traced, in metres.")]
        [SerializeField] private float prowlShift;

        /// <summary>The rigged model in use, or null while the greybox body shows.</summary>
        public Transform Model { get; private set; }

        private void Awake()
        {
            GameObject prefab = DressingCatalogue.Active != null ? DressingCatalogue.Active.Find(model) : null;
            if (prefab == null)
            {
                return;
            }

            Transform body = Instantiate(prefab, bodyRoot, false).transform;
            body.name = "Model";
            var measured = body.GetComponent<MonsterEyes>();
            if (height > 0f && measured != null && measured.Height > 0.1f)
            {
                body.localScale *= height / measured.Height;
            }

            EnemyRig rig = EnemyRig.Attach(controller, bodyRoot, grip, body);
            if (rig == null)
            {
                Debug.LogWarning($"DEEPFALL: {model} has no rig this game can animate; keeping the greybox body.");
                Destroy(body.gameObject);
                return;
            }

            Model = body;
            rig.Slump = slump;
            rig.HoldsPistol = controller.Definition.hasFirearm;
            rig.SupportHand = controller.Definition.idlePose.supportHand;
            rig.Prowl = prowl;
            rig.ProwlShift = prowlShift;
            rig.Visuals = visuals;
            visuals.Rigged = true;
            foreach (Renderer shape in greybox)
            {
                if (shape != null)
                {
                    shape.enabled = false;
                }
            }

            // The glowing eyes go into the skull's sockets, measured when the monster was built.
            var sockets = body.GetComponent<MonsterEyes>();
            for (int i = 0; i < eyes.Length; i++)
            {
                Renderer eye = eyes[i];
                if (eye == null)
                {
                    continue;
                }

                if (sockets == null || sockets.Head == null)
                {
                    eye.enabled = false;
                    continue;
                }

                Transform socket = eye.transform;
                socket.SetParent(sockets.Head, false);
                socket.localPosition = i % 2 == 0 ? sockets.Left : sockets.Right;
                socket.rotation = bodyRoot.rotation;
                Vector3 lossy = sockets.Head.lossyScale;
                float across = sockets.Size * body.localScale.x;
                socket.localScale = new Vector3(across / lossy.x, across * 0.7f / lossy.y, across * 0.4f / lossy.z);
            }

            visuals.UseFlesh(body.GetComponentsInChildren<Renderer>(), tint);
        }

    }
}
