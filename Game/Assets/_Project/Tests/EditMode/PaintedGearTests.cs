using System.Linq;
using Deepfall.Combat;
using Deepfall.EditorTools;
using Deepfall.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Painted hands and weapons (0.12.1).</summary>
    public sealed class PaintedGearTests
    {
        private static GameObject Player => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");

        private static PaintedModel Held(string name) => Player.GetComponentInChildren<WeaponViewmodel>(true).GetComponentsInChildren<PaintedModel>(true).First(m => m.name == name);

        [Test]
        public void HeldModelsKeepTheirLengthAndMuzzle()
        {
            foreach ((string kind, float tip) in new[] { ("Cutlass", 0.768f), ("Dagger", 0.31f), ("Club", 0.825f), ("WarHammer", 1.07f), ("Pistol", 0.32f), ("Musket", 1.08f), ("Blunderbuss", 0.68f) })
            {
                PaintedModel held = Held(kind);
                Transform muzzle = held.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == "Muzzle");
                foreach (Mesh look in held.Looks)
                {
                    Assert.That(look.bounds.max.z, Is.EqualTo(tip).Within(0.01f), $"{look.name}: the tip is where swings expect it");
                    Assert.That(look.bounds.min.z, Is.LessThan(-0.06f), $"{look.name}: the grip fills the hand");
                    if (muzzle != null)
                    {
                        Assert.That(look.bounds.max.z, Is.EqualTo(muzzle.localPosition.z).Within(0.005f), $"{look.name}: shots leave the end of the barrel");
                    }
                }
            }
        }

        [Test]
        public void EveryGradeHasItsOwnSurfaces()
        {
            GameObject made = Object.Instantiate(Held("Cutlass").gameObject);
            try
            {
                var model = made.GetComponent<PaintedModel>();
                var shown = made.GetComponentInChildren<Renderer>(true);
                var seen = Enumerable.Range(0, 4).Select(grade =>
                {
                    model.ShowGrade(grade);
                    return shown.sharedMaterial;
                }).ToArray();
                Assert.That(seen, Has.None.Null);
                Assert.That(seen.Distinct().Count(), Is.EqualTo(4));
                Assert.That(seen.Select(m => m.GetTexture("_BaseMap")).Distinct().Count(), Is.EqualTo(4));
                Assert.DoesNotThrow(() => model.ShowGrade(9), "a grade from a newer version shows as the best known");
            }
            finally
            {
                Object.DestroyImmediate(made);
            }
        }

        [Test]
        public void NothingIsPaintedOutsideItsBand()
        {
            foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Models/PaintedWeapons.asset").OfType<Mesh>())
            {
                string name = mesh.name;
                Vector2[] uvs = mesh.uv;
                for (int i = 0; i < uvs.Length; i += 3)
                {
                    int band = Mathf.FloorToInt(uvs[i].y * 16f);
                    Assert.That(uvs.Skip(i).Take(3).All(uv => Mathf.FloorToInt(uv.y * 16f) == band), Is.True, $"{name}, face {i / 3}");
                }
            }
        }

        [Test]
        public void AFriendSeesTheSameWeaponAndGrade()
        {
            GameObject friend = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            try
            {
                var figure = friend.GetComponentInChildren<PlayerFigure>(true);
                figure.Bind(PlayerFigure.Person);
                PaintedModel shown = figure.GetComponentsInChildren<PaintedModel>(true).First(m => m.name == "Cutlass");
                foreach ((byte look, byte grade) in new[] { ((byte)3, (byte)2), ((byte)5, (byte)0) })
                {
                    var gear = new FigureGear { Weapon = (byte)WeaponVisual.Cutlass, Model = look, Grade = grade };
                    Assert.That(gear.Equals(new FigureGear { Weapon = gear.Weapon, Model = look }), Is.EqualTo(grade == 0), "a change of grade is sent");
                    figure.Wear(gear);
                    Assert.That(shown.Look, Is.EqualTo(look));
                    Assert.That(shown.Grade, Is.EqualTo(grade));
                }
            }
            finally
            {
                Object.DestroyImmediate(friend);
            }
        }

        [Test]
        public void BareForearmsAreWrappedAndGlovesReplaceTheWraps()
        {
            foreach (SkinnedMeshRenderer skin in PlayerFigure.Person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string name = skin.name;
                Assert.That(skin.sharedMesh.boneWeights.All(w => Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1f) < 0.01f && w.boneIndex0 < skin.bones.Length), Is.True, $"{name} follows its joints");
            }

            GameObject player = Object.Instantiate(Player);
            try
            {
                OwnBody body = player.GetComponentInChildren<OwnBody>(true);
                body.Bind(PlayerFigure.Person);
                bool Under() => body.Figure.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == PlayerFigure.WrapsUnder).gameObject.activeSelf;
                bool Wrapped() => body.Figure.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == PlayerFigure.Wraps).gameObject.activeSelf;
                body.Figure.Wear(new FigureGear());
                Assert.That(Wrapped(), Is.True);
                Assert.That(Under(), Is.False);
                body.Figure.Wear(new FigureGear { Hands = 1 });
                Assert.That(Wrapped(), Is.False);
                Assert.That(Under(), Is.True, "linen goes on up from inside the cuff");
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }
    }
}
