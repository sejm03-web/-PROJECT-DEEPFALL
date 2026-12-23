using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Faces that blink, look about and strain (0.14.7).</summary>
    public class FaceTests
    {
        private GameObject _avatar;
        private PlayerFigure _figure;

        [SetUp]
        public void MakeOne()
        {
            _avatar = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            _figure = _avatar.GetComponent<PlayerFigure>();
            _figure.Bind(PlayerFigure.Person);
            _figure.Wear(new FigureGear());
        }

        [TearDown]
        public void PutAway() => Object.DestroyImmediate(_avatar);

        private SkinnedMeshRenderer Face(int person)
        {
            _figure.Colour(Color.gray, person);
            foreach (SkinnedMeshRenderer skin in _avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skin.name == $"Face {person + 1}")
                {
                    return skin;
                }
            }

            return null;
        }

        [Test]
        public void ABlinkClosesTheEyesAndOpensThemAgain()
        {
            Assert.AreEqual(0f, PlayerFigure.Lid(0f));
            Assert.Greater(PlayerFigure.Lid(0.068f), 0.99f);
            Assert.AreEqual(0f, PlayerFigure.Lid(0.2f));
        }

        [TestCase(0)]
        [TestCase(4)]
        public void AFineFaceCanMoveAndHasItsOwnSkin(int person)
        {
            SkinnedMeshRenderer face = Face(person);
            Assert.IsNotNull(face);
            foreach (string move in new[] { "Blink", "Strain", "Side", "Up" })
            {
                Assert.GreaterOrEqual(face.sharedMesh.GetBlendShapeIndex(move), 0, move);
            }

            Assert.AreEqual(2, face.sharedMaterials.Length, "brow hairs on the shared sheet, skin on its own picture");
            Assert.IsNotNull(face.sharedMaterials[1].mainTexture);
        }

        [Test]
        public void EveryoneCanBeSteppedWhetherTheirFaceMovesOrNot()
        {
            for (int person = 0; person < PlayerFigure.People; person++)
            {
                Assert.IsNotNull(Face(person));
                Assert.DoesNotThrow(() => _figure.Step(0.02f), $"person {person + 1}");
            }
        }

        [Test]
        public void EyesCloseWhenSomeoneFalls()
        {
            SkinnedMeshRenderer face = Face(0);
            _figure.Signal(default, 0f, true, false);
            for (int i = 0; i < 90; i++)
            {
                _figure.Step(1f / 60f);
            }

            Assert.Greater(_figure.EyesShut, 0.98f);
            Assert.Greater(face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("Blink")), 95f);
        }

        [Test]
        public void AHeavyBlowSetsTheFaceAndItEasesAfter()
        {
            Face(4);
            var signal = new FigureSignal();
            signal.Begin(FigureAct.HeavyStrike, 0.3f);
            _figure.Signal(signal, 0f, false, false);
            for (int i = 0; i < 15; i++)
            {
                _figure.Step(1f / 60f);
            }

            Assert.Greater(_figure.Effort, 0.9f);
            signal.Begin(FigureAct.None, 0.2f);
            _figure.Signal(signal, 0f, false, false);
            for (int i = 0; i < 90; i++)
            {
                _figure.Step(1f / 60f);
            }

            Assert.Less(_figure.Effort, 0.05f);
        }

        [Test]
        public void TheyBlinkOfTheirOwnAccord()
        {
            Face(0);
            int blinks = 0;
            bool shut = false;
            for (int i = 0; i < 60 * 40; i++)
            {
                _figure.Step(1f / 60f);
                blinks += !shut && _figure.EyesShut > 0.6f ? 1 : 0;
                shut = _figure.EyesShut > 0.6f;
            }

            Assert.That(blinks, Is.InRange(5, 30), "in forty seconds");
        }
    }
}
