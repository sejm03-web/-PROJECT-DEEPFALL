using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Blood on your own weapon (0.17.3): a little after the first blow that draws any, and more as a run goes on. Each weapon
    /// keeps its own, and all are cleaned back at the hub.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BladeStain
    {
        private sealed class Soiled
        {
            public int Blows;
            public BloodKind Kind;
        }

        /// <summary>Where stains go: how far down from the tip, as a part of the striking end, and which mark.</summary>
        private static readonly (float down, BloodMark mark)[] Spots =
        {
            (0.18f, BloodMark.Soak), (0.42f, BloodMark.Spatter), (0.05f, BloodMark.Bruise), (0.60f, BloodMark.Soak), (0.80f, BloodMark.Spatter), (0.33f, BloodMark.Soak),
        };

        private static readonly Dictionary<string, Soiled> Weapons = new Dictionary<string, Soiled>();

        private GameObject _drawn;
        private Mesh _mesh;
        private Mesh _on;
        private int _level = -1;
        private BloodKind _kind;

        /// <summary>A blow with this weapon drew blood.</summary>
        public static void Soil(WeaponDefinition weapon, bool dry)
        {
            if (!Takes(weapon.visual))
            {
                return;
            }

            if (!Weapons.TryGetValue(weapon.displayName, out Soiled soiled))
            {
                soiled = new Soiled();
                Weapons[weapon.displayName] = soiled;
            }

            soiled.Blows++;
            soiled.Kind = dry ? BloodKind.Dry : BloodKind.Wet;
        }

        /// <summary>Everything is wiped clean, back at the hub.</summary>
        public static void Clean() => Weapons.Clear();

        /// <summary>How stained a weapon is, from 0 to 3.</summary>
        public static int LevelOf(WeaponDefinition weapon) => Weapons.TryGetValue(weapon.displayName, out Soiled soiled) ? WoundRules.Stain(soiled.Blows) : 0;

        /// <summary>Only what strikes is stained: not guns, and hands are left as they are.</summary>
        public static bool Takes(WeaponVisual weapon) =>
            weapon == WeaponVisual.Dagger || weapon == WeaponVisual.Cutlass || weapon == WeaponVisual.Club || weapon == WeaponVisual.Hammer;

        /// <summary>Shows a weapon's stains on the model held.</summary>
        public void Show(GameObject held, WeaponDefinition weapon)
        {
            int level = held != null && Takes(weapon.visual) && GameSettings.Blood ? LevelOf(weapon) : 0;
            BloodKind kind = level > 0 ? Weapons[weapon.displayName].Kind : _kind;
            MeshFilter model = level > 0 ? held.GetComponentInChildren<MeshFilter>() : null;
            if (level == _level && kind == _kind && (level == 0 || model.sharedMesh == _on || model.gameObject == _drawn))
            {
                return;
            }

            _level = level;
            _kind = kind;
            if (_drawn != null)
            {
                _drawn.SetActive(false);
            }

            if (level == 0)
            {
                _on = null;
                return;
            }

            _on = model.sharedMesh;
            List<WoundPatch> stains = Stains(_on, weapon.visual, level);
            if (stains.Count == 0)
            {
                return;
            }

            if (_drawn == null)
            {
                _drawn = new GameObject("Stains");
                _mesh = new Mesh { name = "Stains" };
                _drawn.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _drawn.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            WoundPatch.Join(stains, _mesh, System.Array.Empty<Matrix4x4>());
            _drawn.layer = model.gameObject.layer;
            _drawn.transform.SetParent(model.transform, false);
            // Last, so that the weapon's own model is the one found first.
            _drawn.transform.SetAsLastSibling();
            _drawn.GetComponent<MeshRenderer>().sharedMaterial = BloodDrips.Look(kind);
            _drawn.SetActive(true);
        }

        /// <summary>Marks over the striking end of a weapon, on both sides of it: two for each level.</summary>
        public static List<WoundPatch> Stains(Mesh weapon, WeaponVisual visual, int level)
        {
            var stains = new List<WoundPatch>();
            WoundPatch.Shape shape = WoundPatch.Read(weapon);
            if (shape == null)
            {
                return stains;
            }

            // The longest way of the model is its length, and the thinnest is through the blade. The hand is at its origin.
            Bounds bounds = weapon.bounds;
            int length = Widest(bounds.size);
            int thin = Thinnest(bounds.size);
            float tip = Mathf.Abs(bounds.max[length]) > Mathf.Abs(bounds.min[length]) ? bounds.max[length] : bounds.min[length];
            float end = visual == WeaponVisual.Hammer ? 0.3f : visual == WeaponVisual.Club ? 0.5f : 0.75f;
            float reach = visual == WeaponVisual.Hammer ? 0.08f : visual == WeaponVisual.Club ? 0.07f : visual == WeaponVisual.Dagger ? 0.055f : 0.09f;
            Vector3 along = Vector3.zero;
            along[length] = 1f;
            for (int i = 0; i < level * 2 && i < Spots.Length; i++)
            {
                float at = tip * (1f - Spots[i].down * end);
                Vector3 middle = Middle(shape, length, at, Mathf.Abs(tip) * 0.05f);
                foreach (float side in new[] { 1f, -1f })
                {
                    Vector3 outward = Vector3.zero;
                    outward[thin] = side;
                    WoundPatch stain = WoundPatch.Cut(shape, middle, outward, along, reach, 0.0012f, Spots[i].mark, i + (side > 0f ? 0 : 1));
                    if (stain != null)
                    {
                        stains.Add(stain);
                    }
                }
            }

            return stains;
        }

        /// <summary>The middle of the model at one place along it, as a cutlass curves.</summary>
        private static Vector3 Middle(WoundPatch.Shape shape, int length, float at, float within)
        {
            Vector3 low = Vector3.one * float.MaxValue;
            Vector3 high = Vector3.one * float.MinValue;
            foreach (Vector3 point in shape.Points)
            {
                if (Mathf.Abs(point[length] - at) <= within)
                {
                    low = Vector3.Min(low, point);
                    high = Vector3.Max(high, point);
                }
            }

            Vector3 middle = low.x <= high.x ? (low + high) * 0.5f : Vector3.zero;
            middle[length] = at;
            return middle;
        }

        private static int Widest(Vector3 size) => size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;

        private static int Thinnest(Vector3 size) => size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
    }
}
