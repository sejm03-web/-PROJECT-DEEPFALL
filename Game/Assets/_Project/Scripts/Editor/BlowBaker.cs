using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Deepfall.Combat;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Puts the blows worked out in ArtSource/blows.py, and the stances of guns from gunhold.py, into the game (0.15.1).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BlowBaker
    {
        private const string BookPath = "Assets/_Project/Resources/" + BlowBook.ResourcePath + ".asset";
        private const string Source = "ArtSource/Blows/";

        private static readonly (string File, WeaponVisual Weapon)[] Files =
        {
            ("Cutlass", WeaponVisual.Cutlass), ("Club", WeaponVisual.Club), ("Dagger", WeaponVisual.Dagger), ("WarHammer", WeaponVisual.Hammer), ("Fists", WeaponVisual.Fists),
        };

        [MenuItem("DEEPFALL/Art/Bake Blows")]
        public static void Run()
        {
            var stances = new List<BlowStance>();
            var blows = new List<Blow>();
            foreach ((string file, WeaponVisual weapon) in Files)
            {
                BlowBook.Read(File.ReadAllLines(Source + file + ".txt"), weapon, stances, blows);
            }

            foreach (WeaponVisual weapon in new[] { WeaponVisual.Pistol, WeaponVisual.Musket, WeaponVisual.Blunderbuss })
            {
                float[] Of(string when) => File.ReadAllLines(Source + "Guns.txt").Select(l => l.Split(' ')).Single(l => l[0] == when && l[1] == weapon.ToString())
                    .Skip(2).Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                stances.Add(new BlowStance { weapon = weapon, idle = Gun(Of("idle")), guard = Gun(Of("guard")) });
            }

            var book = AssetDatabase.LoadAssetAtPath<BlowBook>(BookPath);
            if (book == null)
            {
                book = ScriptableObject.CreateInstance<BlowBook>();
                AssetDatabase.CreateAsset(book, BookPath);
            }

            book.Fill(stances, blows);
            EditorUtility.SetDirty(book);
            Dictionary<string, float[]> guns = File.ReadAllLines(Source + "Guns.txt").Select(l => l.Split(' '))
                .ToDictionary(l => l[0] + " " + l[1], l => l.Skip(2).Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray());
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" }))
            {
                var w = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                BlowStance stance = stances.FirstOrDefault(s => s.weapon == w.visual);
                w.workedOut = stance != null;
                if (w.isFirearm)
                {
                    w.idlePose = Gun(guns["idle " + w.visual], w);
                    w.guardPose = Gun(guns["guard " + w.visual], w);
                }
                else if (stance != null)
                {
                    w.idlePose = Plain(stance.idle, w, w.idlePose);
                    w.guardPose = Plain(stance.guard, w, w.guardPose);
                }

                EditorUtility.SetDirty(w);
            }

            AssetDatabase.SaveAssets();
            BlowBook.Forget();
            Debug.Log($"BLOWS baked: {blows.Count} for {stances.Count} kinds of weapon.");
        }

        /// <summary>A gun's stance, as gunhold.py writes it.</summary>
        private static BlowMoment Gun(float[] n) => new BlowMoment
        {
            hand = new Vector3(n[0], n[1], n[2]),
            turn = Quaternion.Euler(n[4], n[3], 0f),
            arm = new ArmPose { Elbow = n[7], ElbowLeft = n[8], Shoulder = new Vector3(n[9], n[10], n[11]), ShoulderLeft = new Vector3(n[12], n[13], n[14]), Sure = 1f },
        };

        private static WeaponPose Gun(float[] n, WeaponDefinition w) =>
            new WeaponPose(n[3], n[4], 0f, n[5], new Vector3(n[0], n[1], n[2]) - Quaternion.Euler(n[4], n[3], 0f) * Vector3.forward * n[5] - w.pivotOffset, n[6]);

        private static WeaponPose Plain(in BlowMoment moment, WeaponDefinition w, in WeaponPose was) =>
            WeaponPose.From(moment.hand - w.pivotOffset, moment.turn, was.extension, was.supportHand, default);
    }
}
