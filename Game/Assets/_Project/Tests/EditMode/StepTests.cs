using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>0.14.1: footsteps by floor, foot and armour, and walls that muffle.</summary>
    public sealed class StepTests
    {
        private static int Takes(Sound sound) =>
            Resources.LoadAll<AudioClip>("Sounds").Count(clip => GameAudio.RecordingKey(clip.name) == sound.ToString());

        [Test]
        public void EveryFloorAndFootHasSeveralRecordings()
        {
            foreach (Ground ground in Enum.GetValues(typeof(Ground)))
            {
                Assert.That(Takes(StepRules.Of(ground)), Is.GreaterThanOrEqualTo(4), ground.ToString());
            }

            foreach (Tread tread in Enum.GetValues(typeof(Tread)))
            {
                Sound? own = StepRules.Of(tread);
                Assert.That(own == null || Takes(own.Value) >= 4, tread.ToString());
            }

            Assert.That(Enum.GetValues(typeof(Ground)).Cast<Ground>().Select(StepRules.Of).Distinct().Count(), Is.EqualTo(6), "each floor differs");
        }

        [Test]
        public void EveryEnemyButTheWraithIsHeardWalking()
        {
            foreach (EnemyDefinition enemy in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data/Enemies" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid))))
            {
                Assert.That(enemy.tread == Tread.None, Is.EqualTo(enemy.name == "Wraith"), enemy.name);
                Assert.That(StepRules.Range(enemy.tread) > 0f, Is.EqualTo(enemy.tread != Tread.None), enemy.name);
            }
        }

        [Test]
        public void ArmourWeighsTheSameForFriendsAsInTheBag()
        {
            var parts = new Dictionary<EquipSlot, FigurePart>
            {
                { EquipSlot.Head, FigurePart.Head }, { EquipSlot.Chest, FigurePart.Chest }, { EquipSlot.Hands, FigurePart.Hands },
                { EquipSlot.Legs, FigurePart.Legs }, { EquipSlot.Boots, FigurePart.Boots },
            };
            int seen = 0;
            foreach (ItemDefinition item in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid))))
            {
                if (item.figureLook > 0 && parts.TryGetValue(item.equipSlot, out FigurePart part))
                {
                    seen++;
                    Assert.That(StepRules.WeightOf(part, item.figureLook), Is.EqualTo(item.armourWeight), item.name);
                }
            }

            Assert.That(seen, Is.GreaterThan(12));
        }

        [Test]
        public void SteelClinksLeatherCreaksAndBareSkinIsSilent()
        {
            var worn = new ArmourWeight[5];
            Assert.That(StepRules.Suit(worn, out _, out _), Is.False);
            worn[0] = ArmourWeight.Light;
            Assert.That(StepRules.Suit(worn, out Sound sound, out float light), Is.True);
            Assert.That(sound, Is.EqualTo(Sound.GearLeather));
            worn[1] = ArmourWeight.Heavy;
            Assert.That(StepRules.Suit(worn, out sound, out float one), Is.True);
            Assert.That(sound, Is.EqualTo(Sound.GearMail));
            worn[3] = ArmourWeight.Heavy;
            StepRules.Suit(worn, out _, out float two);
            Assert.That(light < one && one < two && two < 1f);
        }

        [Test]
        public void ACreepingFriendIsMuchQuieterThanARunningOne()
        {
            (float quiet, float near) = StepRules.Friend(crouching: true, sprinting: false);
            (float walk, float middling) = StepRules.Friend(false, false);
            (float run, float far) = StepRules.Friend(false, true);
            Assert.That(quiet < walk * 0.5f && walk < run);
            Assert.That(near < middling && middling < far);
        }

        [Test]
        public void EachFootIsHeardOnceAStride()
        {
            int heard = 0;
            float phase = 0.2f;
            for (int i = 0; i < 1000; i++)
            {
                float next = Mathf.Repeat(phase + 0.02f, 2f);
                heard += StepRules.Landed(phase, next) ? 1 : 0;
                phase = next;
            }

            Assert.That(heard, Is.EqualTo(20).Within(1));
        }

        [Test]
        public void WallsAndDoorsMuffleButFurnitureAndPillarsDoNot()
        {
            Assert.That(Muffle.Stops(new Vector3(8f, 4f, 0.4f)), "a wall");
            Assert.That(Muffle.Stops(new Vector3(1.6f, 2.45f, 0.08f)), "a closed door");
            Assert.That(Muffle.Stops(new Vector3(8f, 0.3f, 4f)), "the floor above");
            Assert.That(Muffle.Stops(new Vector3(2f, 1f, 0.9f)), Is.False, "a table");
            Assert.That(Muffle.Stops(new Vector3(0.9f, 4f, 0.9f)), Is.False, "a pillar");
            Assert.That(Muffle.Behind(0), Is.Zero);
            Assert.That(Muffle.Behind(1) < Muffle.Behind(2));
            Assert.That(Muffle.Cutoff(0f), Is.GreaterThan(20000f));
            Assert.That(Muffle.Cutoff(1f), Is.LessThan(1000f));
            Assert.That(Muffle.Loudness(1f), Is.InRange(0.4f, 0.7f), "still heard");
        }

        [Test]
        public void TimberAndGratesAreMarkedInTheRooms()
        {
            var found = new HashSet<Ground>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                foreach (FloorSurface surface in AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponentsInChildren<FloorSurface>(true))
                {
                    found.Add(surface.Ground);
                }
            }

            Assert.That(found, Is.SupersetOf(new[] { Ground.Wood, Ground.Rubble, Ground.Mud, Ground.Water }));
        }
    }
}
