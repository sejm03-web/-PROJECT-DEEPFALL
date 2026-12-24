using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Fits the hand to everything that isn't a weapon (0.15.2): what is thrown, drunk or wound on, and what guns are loaded
    /// with. The thing is seated in the palm and the fingers close on it, or it is pinched between finger and thumb.
    /// </summary>
    public static partial class GripFit
    {
        /// <summary>Raised when the way of fitting things changes.</summary>
        private const int ThingMethod = 2;

        private sealed class Thing
        {
            /// <summary>Its key in the catalogue, or a loading tool's name.</summary>
            public string Key;
            public float Size = 1f;
            /// <summary>With the thumb along z and the back of the hand along y.</summary>
            public Vector3 Turn;
            /// <summary>Its middle, from the middle of the hand towards the thumb: the places tried.</summary>
            public float[] Along = { 0f };
            /// <summary>And towards the fingertips.</summary>
            public float[] Ahead = { 0f, 0.012f };
            public float Spread;
            /// <summary>Between finger and thumb: how thick it is there.</summary>
            public float Pinched;
        }

        /// <summary>Tip towards the little finger.</summary>
        private static Vector3 Reversed => new Vector3(0f, 180f, 0f);

        /// <summary>The edge ahead of the fingers.</summary>
        private static Vector3 EdgeOut => new Vector3(0f, 0f, -90f);

        private static IEnumerable<Thing> Things => new[]
        {
            new Thing { Key = "Model/Firebomb", Size = 0.62f, Along = new[] { 0.01f, 0.025f }, Ahead = new[] { 0.004f, 0.016f }, Spread = 0.45f },
            new Thing { Key = "Model/SmokeBomb", Size = 0.46f, Ahead = new[] { 0.008f, 0.02f }, Spread = 0.6f },
            new Thing { Key = "Model/PowderGrenade", Size = 0.56f, Along = new[] { 0.008f, 0.02f }, Ahead = new[] { 0.006f, 0.018f }, Spread = 0.5f },
            new Thing { Key = "Model/HolyWater", Size = 0.52f, Along = new[] { 0.012f, 0.026f }, Spread = 0.35f },
            new Thing { Key = "Model/Rock", Size = 0.6f, Ahead = new[] { 0.012f, 0.026f }, Spread = 0.7f },
            new Thing { Key = "Model/EmptyBottle", Turn = Reversed, Along = new[] { 0.075f, 0.085f } },
            new Thing { Key = "Model/ThrowingKnife", Turn = EdgeOut, Along = new[] { 0.07f, 0.08f }, Ahead = new[] { -0.004f, 0.008f } },
            new Thing { Key = "Model/ThrowingAxe", Turn = EdgeOut, Along = new[] { 0.115f, 0.13f }, Ahead = new[] { -0.004f, 0.008f } },
            new Thing { Key = "Model/Javelin", Turn = Reversed, Ahead = new[] { -0.004f, 0.008f } },
            new Thing { Key = "Model/HuntingSpear", Turn = Reversed, Ahead = new[] { -0.004f, 0.008f } },
            new Thing { Key = "Model/Bandage" },
            new Thing { Key = "Model/Cloth", Ahead = new[] { 0.016f, 0.03f } },
            new Thing { Key = "Model/ArmourPatches", Ahead = new[] { 0.016f, 0.03f } },
            new Thing { Key = "Model/CleaningKit", Spread = 0.3f },
            new Thing { Key = "Model/Whetstone", Ahead = new[] { 0f, 0.014f } },
            new Thing { Key = "Model/HealthPotion", Along = new[] { 0.004f, 0.016f }, Spread = 0.3f },
            new Thing { Key = "Model/StrongPotion", Along = new[] { 0.004f, 0.016f }, Spread = 0.4f },
            new Thing { Key = GripBook.Tool(HeldThing.Flask), Along = new[] { 0.05f }, Ahead = new[] { 0f, 0.01f } },
            new Thing { Key = GripBook.Tool(HeldThing.Rod), Ahead = new[] { 0f, 0.01f, 0.02f } },
            new Thing { Key = GripBook.Tool(HeldThing.Shot), Pinched = 0.011f },
            new Thing { Key = GripBook.Tool(HeldThing.Cock), Pinched = 0.0045f },
        };

        /// <summary>Everything a player can throw or use, by the key of its model.</summary>
        public static IEnumerable<string> Handled() => AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(item => item.throwable != null || item.IsUsable).Select(item => ItemModel.Prefix + item.name);

        private static void FitThings(PlayerFigure figure, WeaponViewmodel view, GripBook book, List<GripShape> fitted, bool woman, ref int fresh)
        {
            foreach (string missing in Handled().Where(key => Things.All(t => t.Key != key)))
            {
                Debug.LogWarning($"DEEPFALL: nothing says how {missing} is held.");
            }

            SkinnedMeshRenderer skin = figure.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == (woman ? "Hands F" : "Hands"));
            Transform[] joints = figure.FingerJoints(true);
            Ball[][] pads = null, whole = null;
            foreach (Thing thing in Things)
            {
                GameObject subject = Subject(thing, view);
                if (subject == null)
                {
                    Debug.LogWarning($"DEEPFALL: there is no model of {thing.Key} to fit a hand to.");
                    continue;
                }

                try
                {
                    string key = KeyOf(thing, subject, skin);
                    GripShape known = book.Find(thing.Key, woman);
                    if (known != null && known.key == key)
                    {
                        fitted.Add(known);
                        continue;
                    }

                    pads ??= Enumerable.Range(0, 5).Select(f => Balls(skin, joints, f, false)).ToArray();
                    whole ??= Enumerable.Range(0, 5).Select(f => Balls(skin, joints, f, true)).ToArray();
                    _solid = true;
                    GripShape best = null;
                    float least = float.MaxValue;
                    string note = "";
                    foreach (float along in thing.Along)
                    {
                        foreach (float ahead in thing.Pinched > 0f ? new[] { 0f } : thing.Ahead)
                        {
                            var grip = new GripShape { weapon = (byte)WeaponVisual.Fists, item = thing.Key, woman = woman, support = true, spread = thing.Spread, turn = thing.Turn, size = thing.Size, at = new Vector3(along, 0f, ahead) };
                            float cost = thing.Pinched > 0f ? Pinch(figure, thing, grip, pads, whole, joints[0].parent, out string said) : Seat(figure, subject, grip, skin, pads, whole, joints[0].parent, out said);
                            if (cost < least)
                            {
                                (least, best, note) = (cost, grip, said);
                            }
                        }
                    }

                    best.key = key;
                    fitted.Add(best);
                    fresh++;
                    Debug.Log($"DEEPFALL: hold {thing.Key}{(woman ? " F" : "")} at {best.at * 1000f} bends {string.Join(" ", best.bends.Select(b => b.ToString("0")))} thumb {best.swing} {best.thumb[0]:0.0} {best.thumb[1]:0.0} {best.thumb[2]:0.0} |{note}");
                }
                finally
                {
                    _solid = false;
                    Object.DestroyImmediate(subject);
                }
            }
        }

        /// <summary>The thing by itself, turned with its tip along z.</summary>
        private static GameObject Subject(Thing thing, WeaponViewmodel view)
        {
            var subject = new GameObject(thing.Key);
            if (thing.Pinched > 0f)
            {
                return subject;
            }

            bool tool = !thing.Key.StartsWith(ItemModel.Prefix);
            if (!tool)
            {
                // As ItemModel.Put does, but from the shape itself: in the run that made it, the prefab hasn't caught up.
                Mesh shape = PlayerTestLevelBuilder.ItemMesh(HeldItems.ShapeOf(thing.Key).Substring(ItemModel.Prefix.Length));
                if (shape == null)
                {
                    Object.DestroyImmediate(subject);
                    return null;
                }

                Quaternion turn = HeldItems.Ahead(thing.Key);
                var item = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
                item.transform.SetParent(subject.transform, false);
                item.transform.SetLocalPositionAndRotation(-(turn * shape.bounds.center), turn);
                item.GetComponent<MeshFilter>().sharedMesh = shape;
                subject.transform.localScale = Vector3.one * thing.Size;
                return subject;
            }

            bool rod = thing.Key == GripBook.Tool(HeldThing.Rod);
            MeshFilter model = view.transform.Find(rod ? "Ramrod" : "PowderFlask").GetComponentInChildren<MeshFilter>(true);
            var part = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(subject.transform, false);
            part.GetComponent<MeshFilter>().sharedMesh = model.sharedMesh;
            // Anywhere along the rod will do.
            part.transform.localPosition = rod ? Vector3.back * model.sharedMesh.bounds.center.z : Vector3.zero;
            return subject;
        }

        private static string KeyOf(Thing thing, GameObject subject, SkinnedMeshRenderer skin)
        {
            var hash = new Hash128();
            void Add(Vector3 v) => hash.Append(Mathf.RoundToInt(v.x * 4000f) * 73856093 ^ Mathf.RoundToInt(v.y * 4000f) * 19349663 ^ Mathf.RoundToInt(v.z * 4000f) * 83492791);
            hash.Append(ThingMethod);
            hash.Append(JsonUtility.ToJson(thing.Turn) + thing.Size + thing.Spread + thing.Pinched + string.Join(",", thing.Along) + string.Join(",", thing.Ahead));
            foreach (Triangle t in Near(subject.transform, Vector3.zero, 5f))
            {
                Add(t.A);
                Add(t.B);
                Add(t.C);
            }

            Vector3[] points = skin.sharedMesh.vertices;
            for (int i = 0; i < points.Length; i += 7)
            {
                Add(points[i]);
            }

            return hash.ToString();
        }

        /// <summary>How the left hand is turned: its fingers along z, its back along y.</summary>
        private static Quaternion Frame(Transform hand) => Quaternion.LookRotation(-hand.right, hand.up);

        private static Vector3 Middle => new Vector3(0f, -0.028f, 0.085f);

        private static void Place(GameObject subject, GripShape grip, Transform hand)
        {
            Quaternion frame = Frame(hand);
            subject.transform.SetPositionAndRotation(hand.position + frame * (Middle + grip.at), Quaternion.LookRotation(frame * Vector3.right, frame * Vector3.up) * Quaternion.Euler(grip.turn));
        }

        /// <summary>Against the palm, with the fingers and thumb round it.</summary>
        private static float Seat(PlayerFigure figure, GameObject subject, GripShape grip, SkinnedMeshRenderer skin, Ball[][] pads, Ball[][] whole, Transform hand, out string said)
        {
            // Just clear of the palm to begin with.
            Place(subject, grip, hand);
            Triangle[] around = Near(subject.transform, hand.position, 1f);
            float top = around.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => Mathf.Abs(Vector3.Dot(p - hand.position, hand.forward)) < 0.05f)
                .Select(p => Vector3.Dot(p - subject.transform.position, hand.up)).DefaultIfEmpty(0f).Max();
            grip.at.y = -top;
            // An axe's handle is off to one side of its middle: what counts is where the part in the hand is.
            grip.at.z -= Across(around, hand);
            for (int i = 0; i < 4; i++)
            {
                Place(subject, grip, hand);
                around = Near(subject.transform, hand.position, 0.3f);
                grip.at.y += PalmGap(skin, hand, -1f, around);
            }

            Place(subject, grip, hand);
            around = Near(subject.transform, hand.TransformPoint(-0.09f, -0.03f, 0f), 0.16f);
            float cost = 0f;
            said = "off";
            foreach (int f in new[] { 1, 2, 3, 0 })
            {
                float off = Wrap(figure, grip, true, f, pads[f], around, null, false);
                said += $" {off * 1000f:0.0}/{Depth(pads[f], around, null) * 1000f:0.0}";
                cost += off;
            }

            Ball[] others = whole.Take(4).SelectMany(b => b).Where(b => b.Part > 0).ToArray();
            float rests = FoldThumb(figure, grip, true, whole[4], around, others, 2f, null);
            grip.sunk = Mathf.Max(0f, Depth(pads.SelectMany(p => p).ToArray(), around, null));
            // Something small or short leaves the last finger with nothing to touch.
            grip.clear = Mathf.Max(0f, Enumerable.Range(0, 3).Max(f => -Depth(pads[f], around, null)), -Depth(whole[4], around, others));
            said += $" thumb {rests * 1000f:0.0}/{Depth(whole[4], around, others) * 1000f:0.0} sunk {grip.sunk * 1000f:0.0} clear {grip.clear * 1000f:0.0}";
            return cost + rests;
        }

        /// <summary>How far ahead of the middle of the hand the part of a thing is that lies across it.</summary>
        private static float Across(Triangle[] around, Transform hand)
        {
            Vector3 middle = hand.position + Frame(hand) * Middle, thumb = hand.forward, ahead = -hand.right;
            float low = float.MaxValue, high = float.MinValue;
            foreach (float at in new[] { -0.02f, 0f, 0.02f })
            {
                foreach (Triangle t in around)
                {
                    foreach ((Vector3 a, Vector3 b) in new[] { (t.A, t.B), (t.B, t.C), (t.C, t.A) })
                    {
                        float from = Vector3.Dot(a - middle, thumb) - at, to = Vector3.Dot(b - middle, thumb) - at;
                        if (from * to < 0f)
                        {
                            float there = Vector3.Dot(Vector3.Lerp(a, b, from / (from - to)) - middle, ahead);
                            low = Mathf.Min(low, there);
                            high = Mathf.Max(high, there);
                        }
                    }
                }
            }

            return high < low ? 0f : (low + high) * 0.5f;
        }

        /// <summary>Between the thumb and the first two fingers, the others curled out of the way.</summary>
        private static float Pinch(PlayerFigure figure, Thing thing, GripShape grip, Ball[][] pads, Ball[][] whole, Transform hand, out string said)
        {
            Ball first = pads[0].Last(), second = pads[1].Last(), tip = whole[4].Last();
            Ball[] others = whole.Take(4).SelectMany(b => b).ToArray();
            var none = new Triangle[0];
            float least = float.MaxValue;
            GripShape best = null;
            Vector3 at = Vector3.zero;
            foreach (float x in new[] { 30f, 42f, 54f, 66f })
            {
                foreach (float y in new[] { 32f, 44f, 56f, 68f })
                {
                    var tried = JsonUtility.FromJson<GripShape>(JsonUtility.ToJson(grip));
                    tried.bends = new[] { x, y, y * 0.5f, x + 5f, y + 4f, y * 0.52f, Mathf.Min(x + 16f, 80f), y + 18f, y * 0.6f, Mathf.Min(x + 24f, 84f), y + 24f, y * 0.62f };
                    tried.lean = 3f;
                    figure.Bend(true, tried);
                    Vector3 Pad(Ball ball) => ball.Bone.TransformPoint(ball.At + Vector3.down * ball.Radius);
                    Vector3 way = -(first.Bone.up + second.Bone.up).normalized;
                    Vector3 middle = (Pad(first) + Pad(second)) * 0.5f + way * thing.Pinched;
                    Vector3 beyond = middle + way * (thing.Pinched + tip.Radius);
                    float Cost(float[] a)
                    {
                        PoseThumb(figure, tried, true, a);
                        return Vector3.Distance(tip.Bone.TransformPoint(tip.At), beyond) + 5f * Mathf.Max(0f, Depth(whole[4], none, others) - Give)
                            + 0.00004f * (Mathf.Abs(a[0]) + Mathf.Abs(a[1])) + 0.0006f * (Mathf.Abs(a[2] - 1f) + Mathf.Abs(a[3] - 1f) + Mathf.Abs(a[4] - 1f));
                    }

                    float cost = Search(Cost, ThumbTries(), new[] { 7f, 7f, 0.2f, 0.2f, 0.2f }, new[] { -45f, -45f, 0.1f, 0.1f, 0.1f }, new[] { 45f, 45f, 2f, 2f, 2f });
                    cost += 0.00003f * (Mathf.Abs(x - 48f) + Mathf.Abs(y - 48f));
                    if (cost < least)
                    {
                        (least, best, at) = (cost, tried, middle);
                        best.clear = Mathf.Max(0f, Vector3.Distance(tip.Bone.TransformPoint(tip.At), middle) - tip.Radius - thing.Pinched);
                    }
                }
            }

            best.at = Quaternion.Inverse(Frame(hand)) * (at - hand.position) - Middle;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(best), grip);
            figure.Bend(true, grip);
            said = $" pinch {least * 1000f:0.0} clear {grip.clear * 1000f:0.0}";
            return least;
        }
    }
}
