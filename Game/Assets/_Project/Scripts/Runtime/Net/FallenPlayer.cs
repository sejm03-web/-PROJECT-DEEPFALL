using System.Collections.Generic;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// A fallen player lying where they fell, in what they were wearing (0.7.2), to be searched by the others. It is
    /// a figure of its own, so it stays if they leave; their usual figure is hidden while it lies here.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FallenPlayer : MonoBehaviour
    {
        private static readonly HashSet<ulong> Lying = new HashSet<ulong>();

        private ulong _owner;
        private PlayerFigure _figure;
        private BoxCollider _box;
        private PlayerPresence _letThrough;

        public PlayerFigure Figure => _figure;

        /// <summary>Whether this player's body lies on the floor here.</summary>
        public static bool Lies(ulong player) => Lying.Contains(player);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Lying.Clear();

        /// <summary>Lays a player's body down. <paramref name="source"/> is an unused figure to copy.</summary>
        public static FallenPlayer Create(PlayerFigure source, ulong owner, Vector3 position, float yaw, in FigureGear gear, byte cape, Color colour, DressingCatalogue catalogue)
        {
            var root = new GameObject($"FallenPlayer_{owner}");
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var fallen = root.AddComponent<FallenPlayer>();
            fallen._owner = owner;
            fallen._box = root.AddComponent<BoxCollider>();
            fallen._box.size = new Vector3(1.4f, 0.55f, 1.4f);
            fallen._box.center = new Vector3(0f, 0.28f, 0f);

            PlayerFigure figure = Instantiate(source, root.transform, false);
            figure.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            figure.gameObject.SetActive(true);
            figure.Shown = true;
            figure.Bind(catalogue);
            figure.Wear(gear);
            figure.Colour(colour, (int)(owner % 5));
            figure.Cape.Show(CapeRules.FromNumber(cape));
            fallen._figure = figure;

            // Onto their back, so you can see who it is. They were already down, so there is no fall to watch.
            Physics.SyncTransforms();
            fallen._box.enabled = false;
            figure.Step(0.05f);
            figure.LieDead(-root.transform.forward * 2.4f);
            fallen._box.enabled = true;
            Vector3 middle = root.transform.InverseTransformPoint(figure.Hips);
            fallen._box.center = new Vector3(middle.x, 0.28f, middle.z);
            Lying.Add(owner);
            return fallen;
        }

        private void OnDestroy() => Lying.Remove(_owner);

        private void LateUpdate()
        {
            // Like any corpse, it never blocks the way.
            PlayerPresence local = Players.Local;
            if (local != null && local != _letThrough)
            {
                _letThrough = local;
                foreach (Collider part in local.GetComponentsInChildren<Collider>())
                {
                    Physics.IgnoreCollision(_box, part);
                }
            }
        }
    }
}
