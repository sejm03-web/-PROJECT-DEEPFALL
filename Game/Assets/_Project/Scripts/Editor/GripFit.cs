using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Fits the hands to every weapon (0.15.1). The palm is seated on the handle, then each finger closes joint by joint until
    /// its flesh meets the wood or metal, and the first finger is brought onto the trigger. The angles are kept in a
    /// <see cref="GripBook"/>, so nothing is worked out in play.
    /// </summary>
    public static partial class GripFit
    {
        private const string BookPath = "Assets/_Project/Data/GripBook.asset";

        /// <summary>How far flesh gives where it presses on something, in metres.</summary>
        private const float Give = 0.0012f;

        /// <summary>No joint goes further than a real one: knuckle, middle and last.</summary>
        private static Vector3 Furthest => new Vector3(88f, 106f, 64f);

        /// <summary>A place inside a finger, by its bone: a ball that just reaches the skin of the pad.</summary>
        private struct Ball
        {
            public Transform Bone;
            public Vector3 At;
            public float Radius;
            public int Part;
        }

        private struct Triangle
        {
            public Vector3 A, B, C, Middle;
            public float Reach;
        }

        public static GripBook Book()
        {
            var book = AssetDatabase.LoadAssetAtPath<GripBook>(BookPath);
            if (book == null)
            {
                book = ScriptableObject.CreateInstance<GripBook>();
                AssetDatabase.CreateAsset(book, BookPath);
            }

            return book;
        }

        [MenuItem("DEEPFALL/Fit Grips")]
        public static void Run() => Run(null);

        /// <summary>Fits every weapon, or only the ones named and leaves the rest as they were.</summary>
        public static void Run(string[] only)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            try
            {
                player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (Dressing dressing in player.GetComponentsInChildren<Dressing>(true))
                {
                    dressing.Apply(DressingCatalogue.Active);
                }

                var body = player.GetComponentInChildren<OwnBody>();
                body.Bind(PlayerFigure.Person);
                PlayerFigure figure = body.Figure;
                var view = player.GetComponentInChildren<WeaponViewmodel>();
                player.GetComponentInChildren<Camera>().transform.parent.parent.localPosition = new Vector3(0f, 1.65f, 0f);

                GripBook book = Book();
                int fresh = 0;
                var fitted = new List<GripShape>();
                WeaponDefinition[] weapons = AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                    .Where(w => only == null || only.Contains(w.name)).ToArray();
                foreach (bool woman in new[] { false, true })
                {
                    figure.Colour(Color.grey, woman ? 4 : 0);
                    foreach (WeaponDefinition weapon in weapons)
                    {
                        figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                        view.Preview(weapon, weapon.Idle, false, false);
                        string key = Key(view.Held, weapon, figure);
                        if (Known(book, fitted, weapon, woman, key))
                        {
                            continue;
                        }

                        GripShape right = Empty(weapon, woman, false);
                        bool both = weapon.twoHanded || weapon.visual == WeaponVisual.Fists;
                        GripShape left = both ? Empty(weapon, woman, true) : null;
                        Fit(figure, view, weapon, right, left, false);
                        right.key = key;
                        fitted.Add(right);
                        fresh++;
                        if (left != null)
                        {
                            Fit(figure, view, weapon, right, left, true);
                            left.key = key;
                            fitted.Add(left);
                        }
                    }

                    FitThings(figure, view, book, fitted, woman, ref fresh);
                }

                fitted.AddRange(book.Grips.Where(g => !fitted.Any(f => (f.item ?? "") == (g.item ?? "") && f.weapon == g.weapon && f.model == g.model && f.woman == g.woman && f.support == g.support) && only != null));
                book.Fill(fitted);
                EditorUtility.SetDirty(book);
                AssetDatabase.SaveAssets();
                Debug.Log($"DEEPFALL: fitted {fresh} weapons of {fitted.Count} grips in {clock.Elapsed.TotalSeconds:0} seconds.");
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        /// <summary>Raised when the way of fitting changes, so that everything is fitted afresh.</summary>
        private const int Method = 17;

        /// <summary>
        /// How far in from the roots of the fingers a one-handed handle may lie; the best of these is kept. Further in, the
        /// ball of the thumb holds it off the palm and the fingers close behind it instead of round it (0.17.11).
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] InHand = { 0.001f, 0.006f, 0.011f };

        private const float Soft = 0.0035f;

        /// <summary>How far round a handle the fingers of a fist go, in degrees, from their roots to their ends.</summary>
        private const float RightRound = 215f;

        /// <summary>All that a grip depends on: the shape of what is held, how it is held up, and the shape of the hand.</summary>
        private static string Key(Transform held, WeaponDefinition weapon, PlayerFigure figure)
        {
            var hash = new Hash128();
            void Add(Vector3 v) => hash.Append(Mathf.RoundToInt(v.x * 4000f) * 73856093 ^ Mathf.RoundToInt(v.y * 4000f) * 19349663 ^ Mathf.RoundToInt(v.z * 4000f) * 83492791);
            hash.Append(Method);
            hash.Append(JsonUtility.ToJson(weapon.idlePose) + weapon.pivotOffset + weapon.idlePose.supportHand + HandHold.GunPalm(true) + HandHold.GunPalm(false) + HandHold.GunAlong(true) + HandHold.GunAlong(false) + PlayerFigure.FistBends + (BlowBook.Stance(weapon.visual)?.slant ?? 0f) + HandHold.UnderAlong);
            foreach (Triangle t in Near(held, held.position, 5f))
            {
                Vector3 middle = held.InverseTransformPoint(t.Middle);
                if (middle.z < 0.14f || (weapon.twoHanded && middle.z < weapon.idlePose.supportHand + 0.16f))
                {
                    Add(held.InverseTransformPoint(t.A));
                    Add(held.InverseTransformPoint(t.B));
                    Add(held.InverseTransformPoint(t.C));
                }
            }

            Mesh hand = figure.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name.StartsWith("Hands")).sharedMesh;
            Vector3[] points = hand.vertices;
            for (int i = 0; i < points.Length; i += 7)
            {
                Add(points[i]);
            }

            return hash.ToString();
        }

        /// <summary>Whether this was fitted before and nothing has changed since, or is held just like one already done.</summary>
        private static bool Known(GripBook book, List<GripShape> fitted, WeaponDefinition weapon, bool woman, string key)
        {
            GripShape[] same = book.Grips.Where(g => g.key == key && g.woman == woman && g.weapon == (byte)weapon.visual && g.model == (byte)weapon.look).ToArray();
            same = same.Length > 0 ? same : fitted.Where(g => g.key == key && g.woman == woman && g.weapon == (byte)weapon.visual).ToArray();
            foreach (bool support in new[] { false, true })
            {
                GripShape grip = same.FirstOrDefault(g => g.support == support);
                if (grip != null)
                {
                    var copy = JsonUtility.FromJson<GripShape>(JsonUtility.ToJson(grip));
                    copy.model = (byte)weapon.look;
                    fitted.Add(copy);
                }
            }

            return same.Length > 0;
        }

        private static GripShape Empty(WeaponDefinition weapon, bool woman, bool support) =>
            new GripShape { weapon = (byte)weapon.visual, model = (byte)weapon.look, woman = woman, support = support };

        private static void Fit(PlayerFigure figure, WeaponViewmodel view, WeaponDefinition weapon, GripShape right, GripShape left, bool support)
        {
            GripShape grip = support ? left : right;
            SkinnedMeshRenderer skin = figure.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.name == (grip.woman ? "Hands F" : "Hands"));
            Transform[] joints = figure.FingerJoints(support);
            Transform hand = joints[0].parent;
            float side = support ? -1f : 1f;
            Ball[][] pads = Enumerable.Range(0, 5).Select(f => Balls(skin, joints, f, false)).ToArray();
            Ball[][] whole = Enumerable.Range(0, 5).Select(f => Balls(skin, joints, f, true)).ToArray();
            bool fist = !support && !weapon.isFirearm && !weapon.twoHanded;
            string note = "";
            if (weapon.visual == WeaponVisual.Fists)
            {
                for (int i = 0; i < 12; i++)
                {
                    grip.bends[i] = PlayerFigure.FistBends[i % 3];
                }

                Pose(figure, right, left);
                note = CrossThumb(figure, grip, support, pads[4], whole);
            }
            else
            {
                // Along the handle to where the fingers are clear of any guard.
                float least = float.MaxValue;
                foreach (float deep in fist ? InHand : new[] { 0f })
                foreach (float slide in support ? new[] { 0f } : weapon.isFirearm ? new[] { 0f, 0.007f, 0.014f, -0.007f } : weapon.visual == WeaponVisual.Cutlass ? new[] { 0f, -0.008f } : new[] { 0f, -0.008f, -0.016f, -0.024f })
                {
                    var tried = JsonUtility.FromJson<GripShape>(JsonUtility.ToJson(grip));
                    tried.slide = slide;
                    tried.deep = deep;
                    float cost = Mathf.Abs(slide) * 0.06f + Fit(figure, view, weapon, support ? right : tried, support ? tried : left, support, skin, hand, side, pads, whole, out string said);
                    if (cost < least)
                    {
                        least = cost;
                        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(tried), grip);
                        note = said;
                    }
                }
            }

            Vector3 fingers = view.Held.InverseTransformDirection(hand.right * side), thumb = view.Held.InverseTransformDirection(hand.forward);
            Debug.Log($"DEEPFALL: grip {weapon.name}{(grip.woman ? " F" : "")}{(support ? " support" : "")} fingers {fingers} thumb {thumb} slide {grip.slide * 1000f:0} seat {grip.seat * 1000f:0.0} bends {string.Join(" ", grip.bends.Select(b => b.ToString("0")))} thumb {string.Join(" ", grip.thumb.Select(b => b.ToString("0.0")))} swing {grip.swing} {note}");
        }

        /// <summary>Fits one hand where it is, and gives how badly: how far its flesh is from what it holds.</summary>
        private static float Fit(PlayerFigure figure, WeaponViewmodel view, WeaponDefinition weapon, GripShape right, GripShape left, bool support, SkinnedMeshRenderer skin, Transform hand, float side, Ball[][] pads, Ball[][] whole, out string said)
        {
            GripShape grip = support ? left : right;
            for (int i = 0; i < 3; i++)
            {
                Pose(figure, right, left);
                float gap = PalmGap(skin, hand, side, Near(view.Held, hand.position, 0.2f));
                // A tight fist presses its handle into the soft of the palm.
                grip.seat = Mathf.Clamp(grip.seat + gap + (grip.deep > 0f ? Soft : 0f), -0.03f, 0.03f);
            }

            Pose(figure, right, left);
            Triangle[] around = Near(view.Held, hand.TransformPoint(side * 0.09f, -0.03f, 0f), 0.14f);
            // Fingers go behind a blade's guard, never over it.
            Transform guard = !weapon.isFirearm && !weapon.twoHanded ? view.Held : null;
            _behind = weapon.visual == WeaponVisual.Cutlass ? 0.052f : 0.036f;
            _over = grip.deep > 0f ? whole[0].First(b => b.Part == 2) : default;
            _under = support && weapon.isFirearm ? view.Held : null;
            float cost = 0f;
            said = "off";
            foreach (int f in new[] { 1, 2, 3, 0 })
            {
                if (f == 0 && weapon.isFirearm && !support)
                {
                    float miss = PullTrigger(figure, view, weapon, grip, pads[0], around);
                    said += $" trigger {miss * 1000f:0.0}";
                    cost += miss * 4f;
                    grip.miss = miss;
                    continue;
                }

                float off = Wrap(figure, grip, support, f, pads[f], around, guard, (weapon.isFirearm && !support) || grip.deep > 0f);
                said += $" {off * 1000f:0.0}/{Depth(pads[f], around, null) * 1000f:0.0}";
                cost += off;
            }

            // The thumb comes round the other way, and rests on the handle or on the fingers under it.
            Ball[] others = whole.Take(4).SelectMany(b => b).Where(b => b.Part > 0).ToArray();
            float rests = FoldThumb(figure, grip, support, whole[4], around, others, support && weapon.isFirearm ? 1.2f : 2f, guard);
            grip.sunk = Mathf.Max(0f, Depth(pads.SelectMany(p => p).ToArray(), around, null));
            grip.clear = Mathf.Max(0f, Enumerable.Range(weapon.isFirearm && !support ? 1 : 0, weapon.isFirearm && !support ? 3 : 4).Max(f => -Depth(pads[f], around, null)), -Depth(whole[4], around, others));
            said += $" sunk {grip.sunk * 1000f:0.0} clear {grip.clear * 1000f:0.0}";
            said += $" thumb {rests * 1000f:0.0}/{Depth(whole[4], around, others) * 1000f:0.0}";
            return cost + rests;
        }

        /// <summary>
        /// Wraps a finger: all along it as near what is held as it will go with nothing pressed in, the joints bending in the
        /// proportions real ones do, and lying with its neighbour.
        /// </summary>
        private static float Wrap(PlayerFigure figure, GripShape grip, bool left, int finger, Ball[] pads, Triangle[] around, Transform guard, bool closed)
        {
            int first = finger * 3, beside = finger == 1 ? -1 : finger == 0 ? 3 : first - 3;
            float Cost(float[] a)
            {
                System.Array.Copy(a, 0, grip.bends, first, 3);
                figure.Bend(left, grip);
                float cost = 0.00004f * (Mathf.Abs(a[1] - 15f - a[0]) + Mathf.Abs(a[2] - a[1] * 0.6f));
                if (closed)
                {
                    // Round the grip, and not left lying straight along the outside of a guard.
                    cost += 0.0004f * Mathf.Max(0f, 32f - a[0]) + 0.0002f * Mathf.Max(0f, 40f - a[1]);
                }

                if (grip.deep > 0f)
                {
                    // A fist, the first finger too: right round the handle, so that the ends come back to the palm (0.17.11).
                    cost += 0.0003f * Mathf.Max(0f, RightRound - Round(guard, pads, left));
                }

                if (beside >= 0)
                {
                    cost += (_under != null ? 0.0002f : 0.0001f) * (Mathf.Abs(a[0] - grip.bends[beside]) + Mathf.Abs(a[1] - grip.bends[beside + 1]));
                }

                cost += 3f * Mathf.Max(0f, Depth(pads, around, null) - Give * 1.2f);
                foreach (Ball pad in pads)
                {
                    float gap = -Depth(new[] { pad }, around, null) + Give * 0.5f;
                    cost += Over(guard, pad) / pads.Length;
                    cost += (gap > 0f ? Mathf.Min(gap, 0.025f) : Mathf.Max(0f, -gap - Give * 0.5f) * 14f) / pads.Length;
                }

                return cost;
            }

            var tries = new List<float[]>();
            for (float x = 0f; x <= 88f; x += 11f)
            {
                for (float y = 5f; y <= 105f; y += 12.5f)
                {
                    tries.Add(new[] { x, y, Mathf.Min(y * 0.6f, 62f) });
                }
            }

            return Search(Cost, tries, new[] { 7f, 7f, 7f }, new[] { 0f, 0f, 4f }, new[] { Furthest.x, Furthest.y, Furthest.z });
        }

        /// <summary>How far round a handle a finger goes, in degrees. Curled up beside it, it goes hardly any way at all.</summary>
        private static float Round(Transform held, Ball[] pads, bool left)
        {
            Transform hand = pads[0].Bone.parent;
            Vector3 along = held.forward;
            Vector3 From(Vector3 at) => Vector3.ProjectOnPlane(at - held.position, along);
            Vector3 last = From(pads[0].Bone.position);
            float round = 0f;
            foreach (Ball pad in pads)
            {
                Vector3 now = From(pad.Bone.TransformPoint(pad.At));
                round += Vector3.SignedAngle(last, now, along);
                last = now;
            }

            // The way a finger closes: from the back of the hand towards the palm.
            Vector3 fingers = hand.right * (left ? -1f : 1f);
            return round * Mathf.Sign(Vector3.Dot(Vector3.Cross(fingers, -hand.up), along));
        }

        /// <summary>How far past the guard of a blade this is.</summary>
        private static float Over(Transform guard, Ball ball) =>
            guard == null ? 0f : 2f * Mathf.Max(0f, guard.InverseTransformPoint(ball.Bone.TransformPoint(ball.At)).z + ball.Radius - _behind);

        /// <summary>How far along a handle its guard begins.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static float _behind = 0.036f;

        /// <summary>The gun, while the hand under its barrel is fitted.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static Transform _under;

        /// <summary>Where the end of the thumb lies in a fist round a one-handed handle: over the end of the first finger.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static Ball _over;

        /// <summary>Tries each, then feels its way to the best near the best of them. Leaves that one in place, and gives its cost.</summary>
        private static float Search(System.Func<float[], float> cost, List<float[]> tries, float[] step, float[] low, float[] high)
        {
            float[] best = tries[0];
            float least = float.MaxValue;
            void Consider(float[] a)
            {
                for (int i = 0; i < a.Length; i++)
                {
                    a[i] = Mathf.Clamp(a[i], low[i], high[i]);
                }

                float now = cost(a);
                if (now < least)
                {
                    least = now;
                    best = a;
                }
            }

            foreach (float[] a in tries)
            {
                Consider(a);
            }

            for (float reach = 1f; reach > 0.05f;)
            {
                float before = least;
                for (int i = 0; i < step.Length * 2; i++)
                {
                    var a = (float[])best.Clone();
                    a[i / 2] += (i % 2 == 0 ? 1f : -1f) * step[i / 2] * reach;
                    Consider(a);
                }

                if (least >= before)
                {
                    reach *= 0.55f;
                }
            }

            return cost(best);
        }

        private static List<float[]> ThumbTries()
        {
            var tries = new List<float[]>();
            foreach (float x in new[] { -30f, -10f, 10f, 30f })
            {
                foreach (float y in new[] { -30f, -10f, 10f, 30f })
                {
                    foreach (float z in new[] { 0.5f, 1f, 1.5f })
                    {
                        tries.Add(new[] { x, y, 1f, z, z });
                        tries.Add(new[] { x, y, 1.6f, z, z });
                    }
                }
            }

            return tries;
        }

        private static void PoseThumb(PlayerFigure figure, GripShape grip, bool left, float[] a)
        {
            grip.swing = new Vector2(a[0], a[1]);
            System.Array.Copy(a, 2, grip.thumb, 0, 3);
            figure.Bend(left, grip);
        }

        /// <summary>
        /// Brings the thumb round the other side: its last two bones onto the handle or the fingers under it, nothing pressed
        /// in, and no further from how a thumb naturally folds than that takes. Gives how far from right it ended.
        /// </summary>
        private static float FoldThumb(PlayerFigure figure, GripShape grip, bool left, Ball[] balls, Triangle[] around, Ball[] others, float most, Transform guard)
        {
            Ball[] resting = balls.Where(b => b.Part > 0).ToArray();
            float Cost(float[] a)
            {
                PoseThumb(figure, grip, left, a);
                float off = 0f;
                foreach (Ball ball in resting)
                {
                    off += (Mathf.Min(0.03f, Mathf.Max(0f, -Depth(new[] { ball }, around, others))) + Over(guard, ball)) / resting.Length;
                }

                if (_under != null)
                {
                    // Up along the near side of the wood, never curled away beneath it.
                    Ball end = balls.Last();
                    off += 0.5f * Mathf.Max(0f, 0.004f - _under.InverseTransformPoint(end.Bone.TransformPoint(end.At)).y);
                }

                if (_over.Bone != null)
                {
                    Ball end = balls.Last();
                    off += 0.4f * Vector3.Distance(end.Bone.TransformPoint(end.At), _over.Bone.TransformPoint(_over.At) + _over.Bone.up * (_over.Radius + end.Radius));
                }

                return off + 5f * Mathf.Max(0f, Depth(balls, around, others) - Give) + 0.00007f * (Mathf.Abs(a[0]) + Mathf.Abs(a[1])) + 0.001f * (Mathf.Abs(a[2] - 1.2f) + Mathf.Abs(a[3] - 1.2f) + Mathf.Abs(a[4] - 1.2f));
            }

            return Search(Cost, ThumbTries(), new[] { 7f, 7f, 0.2f, 0.2f, 0.2f }, new[] { -40f, -40f, 0.2f, 0.2f, 0.2f }, new[] { 40f, 40f, most, most, most });
        }

        /// <summary>An empty fist: the thumb lies across the outside of the first two fingers.</summary>
        private static string CrossThumb(PlayerFigure figure, GripShape grip, bool left, Ball[] thumb, Ball[][] whole)
        {
            Ball[] fingers = whole.Take(4).SelectMany(b => b).ToArray();
            Ball[] resting = whole[4].Where(b => b.Part == 2).Append(whole[4].Last(b => b.Part == 1)).ToArray();
            Ball middle = whole[1].Where(b => b.Part == 1).ElementAt(1);
            Ball tip = whole[4].Last();
            var none = new Triangle[0];
            Vector3 Outside(Ball ball, float more) => ball.Bone.TransformPoint(ball.At) + ball.Bone.up * (ball.Radius + more);
            float Cost(float[] a)
            {
                PoseThumb(figure, grip, left, a);
                float off = 0.6f * Vector3.Distance(tip.Bone.TransformPoint(tip.At), Outside(middle, tip.Radius));
                foreach (Ball ball in resting)
                {
                    off += 1.5f * Mathf.Max(0f, -Depth(new[] { ball }, none, fingers)) / resting.Length;
                }

                return off + 5f * Mathf.Max(0f, Depth(whole[4], none, fingers) - Give) + 0.00003f * (Mathf.Abs(a[0]) + Mathf.Abs(a[1]));
            }

            float least = Search(Cost, ThumbTries(), new[] { 7f, 7f, 0.2f, 0.2f, 0.2f }, new[] { -60f, -60f, 0f, 0f, 0f }, new[] { 60f, 60f, 2.2f, 2.2f, 2.2f });
            return $"fist thumb off {least * 1000f:0.0}, in {Depth(whole[4], none, fingers) * 1000f:0.0}";
        }

        private static void Pose(PlayerFigure figure, GripShape right, GripShape left)
        {
            figure.Try(right, left);
            var signal = new FigureSignal();
            signal.Begin(FigureAct.None, 0.2f);
            figure.Preview(signal, FigureAct.None, 1f, Vector3.zero, 0.15f);
        }

        /// <summary>Everything held that is near a place, as triangles in the world.</summary>
        private static Triangle[] Near(Transform held, Vector3 place, float within)
        {
            var found = new List<Triangle>();
            foreach (MeshFilter filter in held.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<Renderer>();
                if (renderer == null || !renderer.enabled || filter.sharedMesh == null)
                {
                    continue;
                }

                Vector3[] points = filter.sharedMesh.vertices.Select(filter.transform.TransformPoint).ToArray();
                int[] corners = filter.sharedMesh.triangles;
                for (int i = 0; i < corners.Length; i += 3)
                {
                    var t = new Triangle { A = points[corners[i]], B = points[corners[i + 1]], C = points[corners[i + 2]] };
                    t.Middle = (t.A + t.B + t.C) / 3f;
                    t.Reach = Mathf.Sqrt(Mathf.Max((t.A - t.Middle).sqrMagnitude, (t.B - t.Middle).sqrMagnitude, (t.C - t.Middle).sqrMagnitude));
                    if ((t.Middle - place).magnitude - t.Reach < within)
                    {
                        found.Add(t);
                    }
                }
            }

            return found.ToArray();
        }

        /// <summary>How far the handle is from the skin of the palm, straight out of it. Less than nothing if it is inside.</summary>
        private static float PalmGap(SkinnedMeshRenderer skin, Transform hand, float side, Triangle[] around)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            Vector3[] points = baked.vertices;
            Vector3[] facing = baked.normals;
            BoneWeight[] weights = skin.sharedMesh.boneWeights;
            int palm = System.Array.IndexOf(skin.bones, hand);
            var gaps = new List<float>();
            Vector3 outward = -hand.up;
            for (int i = 0; i < points.Length; i += 2)
            {
                if (weights[i].boneIndex0 != palm || weights[i].weight0 < 0.8f)
                {
                    continue;
                }

                Vector3 at = skin.transform.TransformPoint(points[i]);
                Vector3 local = hand.InverseTransformPoint(at);
                if (local.x * side < 0.05f || local.x * side > 0.1f || Mathf.Abs(local.z) > 0.04f || local.y > 0f || Vector3.Dot(skin.transform.TransformDirection(facing[i]), outward) < 0.6f)
                {
                    continue;
                }

                const float back = 0.035f;
                float hit = float.MaxValue;
                for (int n = 0; n < around.Length; n++)
                {
                    ref Triangle t = ref around[n];
                    hit = Mathf.Min(hit, Hit(at - outward * back, outward, t));
                }

                if (hit < 0.1f)
                {
                    gaps.Add(hit - back);
                }
            }

            Object.DestroyImmediate(baked);
            if (gaps.Count < 5)
            {
                return 0f;
            }

            gaps.Sort();
            return gaps[gaps.Count / 25] + Give;
        }

        private static float Hit(Vector3 from, Vector3 way, in Triangle t)
        {
            Vector3 e1 = t.B - t.A, e2 = t.C - t.A, p = Vector3.Cross(way, e2);
            float d = Vector3.Dot(e1, p);
            if (Mathf.Abs(d) < 1e-12f)
            {
                return float.MaxValue;
            }

            Vector3 s = from - t.A;
            float u = Vector3.Dot(s, p) / d;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(way, q) / d, along = Vector3.Dot(e2, q) / d;
            return u < 0f || v < 0f || u + v > 1f || along < 0f ? float.MaxValue : along;
        }

        /// <summary>Fills a finger with balls that reach its skin, measured from the hand's own shape.</summary>
        private static Ball[] Balls(SkinnedMeshRenderer skin, Transform[] joints, int finger, bool centred)
        {
            Mesh mesh = skin.sharedMesh;
            Vector3[] points = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4[] rest = mesh.bindposes;
            var balls = new List<Ball>();
            for (int part = 0; part < 3; part++)
            {
                Transform joint = joints[finger * 3 + part];
                int bone = System.Array.IndexOf(skin.bones, joint);
                var mine = new List<Vector3>();
                for (int i = 0; i < points.Length; i++)
                {
                    BoneWeight w = weights[i];
                    float share = (w.boneIndex0 == bone ? w.weight0 : 0f) + (w.boneIndex1 == bone ? w.weight1 : 0f) + (w.boneIndex2 == bone ? w.weight2 : 0f) + (w.boneIndex3 == bone ? w.weight3 : 0f);
                    if (share > 0.35f)
                    {
                        mine.Add(rest[bone].MultiplyPoint3x4(points[i]));
                    }
                }

                Vector3 way = part < 2 ? joints[finger * 3 + part + 1].localPosition : joint.localPosition;
                float length = part < 2 ? way.magnitude : mine.Max(m => Vector3.Dot(m, way.normalized));
                way = way.normalized;
                foreach (float t in part == 0 ? new[] { 0.5f, 0.85f } : part == 1 ? new[] { 0.25f, 0.55f, 0.85f } : new[] { 0.25f, 0.5f, 0.72f })
                {
                    Vector3 middle = way * (length * t);
                    Vector3[] ring = mine.Where(m => Mathf.Abs(Vector3.Dot(m, way) - length * t) < 0.004f).ToArray();
                    if (ring.Length < 3)
                    {
                        continue;
                    }

                    if (centred || finger == 4)
                    {
                        Vector3 centre = ring.Aggregate(Vector3.zero, (a, b) => a + b) / ring.Length;
                        centre += way * (length * t - Vector3.Dot(centre, way));
                        balls.Add(new Ball { Bone = joint, Part = part, At = centre, Radius = ring.Average(m => Vector3.ProjectOnPlane(m - centre, way).magnitude) * 0.94f });
                        continue;
                    }

                    Vector3 under = Vector3.ProjectOnPlane(Vector3.down, way).normalized;
                    float depth = ring.Max(m => Vector3.Dot(m - middle, under));
                    float radius = Mathf.Min(depth, 0.0075f);
                    balls.Add(new Ball { Bone = joint, Part = part, At = middle + under * (depth - radius), Radius = radius });
                }
            }

            return balls.ToArray();
        }

        /// <summary>Whether what is held counts as solid, however thick it is, and not only its surface.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static bool _solid;

        /// <summary>How deep the worst of these balls is in what is held, or how far the nearest is from it (less than nothing).</summary>
        private static float Depth(Ball[] balls, Triangle[] around, Ball[] others, int from = 0)
        {
            float worst = float.MinValue;
            foreach (Ball ball in balls)
            {
                if (ball.Part < from)
                {
                    continue;
                }

                Vector3 at = ball.Bone.TransformPoint(ball.At);
                float nearest = _solid ? 0.12f : 0.04f, outside = 0f;
                for (int n = 0; n < around.Length; n++)
                {
                    ref Triangle t = ref around[n];
                    if ((t.Middle - at).sqrMagnitude < (nearest + t.Reach) * (nearest + t.Reach))
                    {
                        float away = Distance(at, t);
                        if (_solid && away < nearest + 0.00001f)
                        {
                            // Nearest an edge or a corner, the face it is most squarely before or behind decides.
                            float before = Vector3.Dot(at - t.A, Vector3.Cross(t.B - t.A, t.C - t.A).normalized);
                            outside = away < nearest - 0.00001f || Mathf.Abs(before) > Mathf.Abs(outside) ? before : outside;
                        }

                        nearest = Mathf.Min(nearest, away);
                    }
                }

                worst = Mathf.Max(worst, ball.Radius - (outside < 0f ? -nearest : nearest));
                if (others != null)
                {
                    foreach (Ball other in others)
                    {
                        worst = Mathf.Max(worst, ball.Radius + other.Radius - Vector3.Distance(at, other.Bone.TransformPoint(other.At)));
                    }
                }
            }

            return worst;
        }

        /// <summary>From a place to the nearest place on a triangle.</summary>
        private static float Distance(Vector3 p, in Triangle t)
        {
            Vector3 ab = t.B - t.A, ac = t.C - t.A, normal = Vector3.Cross(ab, ac);
            float area = normal.sqrMagnitude;
            if (area > 1e-16f)
            {
                Vector3 ap = p - t.A;
                float v = Vector3.Dot(Vector3.Cross(ap, ac), normal) / area, w = Vector3.Dot(Vector3.Cross(ab, ap), normal) / area;
                if (v >= 0f && w >= 0f && v + w <= 1f)
                {
                    return Mathf.Abs(Vector3.Dot(ap, normal)) / Mathf.Sqrt(area);
                }
            }

            return Mathf.Sqrt(Mathf.Min(ToEdge(p, t.A, t.B), ToEdge(p, t.B, t.C), ToEdge(p, t.C, t.A)));
        }

        private static float ToEdge(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-12f));
            return (p - a - ab * t).sqrMagnitude;
        }

        /// <summary>Where the pad of the first finger goes: the front of the trigger.</summary>
        private static Vector3 TriggerOf(WeaponDefinition weapon) =>
            weapon.visual != WeaponVisual.Pistol ? new Vector3(0f, -0.043f, 0.0505f) : new Vector3(0f, -0.0185f, weapon.name.Contains("Double") ? 0.0435f : 0.0375f);

        private static float PullTrigger(PlayerFigure figure, WeaponViewmodel view, WeaponDefinition weapon, GripShape grip, Ball[] balls, Triangle[] around)
        {
            Vector3 target = view.Held.TransformPoint(TriggerOf(weapon));
            Ball pad = balls.Last(b => b.Part == 2);
            Vector3 skin = pad.At + Vector3.down * pad.Radius;
            float Cost(float[] a)
            {
                System.Array.Copy(a, 0, grip.bends, 0, 3);
                grip.lean = a[3];
                figure.Bend(false, grip);
                return Vector3.Distance(pad.Bone.TransformPoint(skin), target) + 9f * Mathf.Max(0f, Depth(balls, around, null) - Give) + 0.00006f * Mathf.Abs(a[2] - a[1] * 0.6f) + 0.0004f * Mathf.Max(0f, -a[0]);
            }

            var tries = new List<float[]>();
            for (float x = -18f; x <= 60f; x += 11f)
            {
                for (float y = 6f; y <= 96f; y += 15f)
                {
                    for (float w = -12f; w <= 14f; w += 8f)
                    {
                        tries.Add(new[] { x, y, y * 0.6f, w });
                        tries.Add(new[] { x, y, 10f, w });
                    }
                }
            }

            Search(Cost, tries, new[] { 6f, 6f, 6f, 5f }, new[] { -20f, 0f, 2f, -14f }, new[] { 88f, 106f, 64f, 18f });
            return Vector3.Distance(pad.Bone.TransformPoint(skin), target);
        }
    }
}
