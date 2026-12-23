using System.Collections.Generic;
using System.IO;
using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Net;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The faults found in the 0.8.7 playtest (0.8.9).</summary>
    public sealed class PlaytestFixTests
    {
        private static IEnumerable<GameObject> Rooms()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                yield return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        [Test]
        public void GroupsGatherOnTheStairsWhicheverWayTheRoomIsTurned()
        {
            int found = 0;
            foreach (GameObject prefab in Rooms())
            {
                if (prefab.GetComponentInChildren<Stairwell>(true) == null)
                {
                    continue;
                }

                for (int turn = 0; turn < 4; turn++)
                {
                    GameObject room = Object.Instantiate(prefab, new Vector3(30f, 0f, -12f), Quaternion.Euler(0f, turn * 90f, 0f));
                    Stairwell stairs = room.GetComponentInChildren<Stairwell>(true);
                    Transform steps = stairs.transform.Find("Descent");
                    Vector3 off = stairs.Centre - steps.position;
                    off.y = 0f;
                    Assert.That(off.magnitude, Is.LessThan(0.6f), $"{prefab.name}, turned {turn * 90}");
                    Object.DestroyImmediate(room);
                }

                found++;
            }

            Assert.That(found, Is.GreaterThanOrEqualTo(4), "each place's exit, and the boss's chamber");
        }

        [Test]
        public void AJoinedPlayersClockCountsWithTheHosts()
        {
            var host = new DangerClock(1, 240f);
            var joined = new DangerClock(1, 240f);
            host.Tick(100f);
            joined.Follow(host.StartLevel, host.Elapsed);
            Assert.That(joined.UntilNextLevel, Is.EqualTo(140f).Within(0.01f));
            host.SkipToNextLevel();
            joined.Follow(host.StartLevel, host.Elapsed);
            Assert.That(joined.Level, Is.EqualTo(2));
            Assert.That(joined.UntilNextLevel, Is.EqualTo(host.UntilNextLevel).Within(0.01f));
        }

        [Test]
        public void AFriendsFireBurnsHereAndIsUsedUpTogether()
        {
            byte[] data = CoopFires.Pack(CoopFires.Warmed, 7, 2.5f);
            using (BinaryReader reader = CoopCodec.Read(data))
            {
                Assert.That(reader.ReadByte(), Is.EqualTo(CoopFires.Warmed));
                Assert.That(reader.ReadUInt16(), Is.EqualTo(7));
                Assert.That(reader.ReadSingle(), Is.EqualTo(2.5f));
            }

            LogPile pile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LogPile>("Assets/_Project/Prefabs/LogPile.prefab"));
            pile.LightAsOthersDid();
            Assert.That(pile.IsBurning);
            Assert.That(pile.CanInteract(null), Is.False);
            pile.OthersWarmed(12f);
            Assert.That(pile.Healed, Is.EqualTo(12f));
            pile.BurnOut();
            pile.LightAsOthersDid();
            Assert.That(pile.IsSpent, "ash can't be lit again");
            Object.DestroyImmediate(pile.gameObject);
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Fire));
        }

        [Test]
        public void AnEnemyPressedIntoThePlayerStepsBack()
        {
            Vector3 step = EnemyController.StepOff(new Vector3(0.5f, 0f, 0f), Vector3.zero, 0.4f);
            Assert.That(step.x, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(EnemyController.StepOff(new Vector3(1f, 0f, 0f), Vector3.zero, 0.4f), Is.EqualTo(Vector3.zero), "at arm's length");
            Assert.That(EnemyController.StepOff(new Vector3(0.2f, 3f, 0f), Vector3.zero, 0.4f), Is.EqualTo(Vector3.zero), "on a balcony above");
        }

        [Test]
        public void AGunmansTwoWarningsSoundDifferent()
        {
            float[] ready = SoundSynth.Generate(Sound.BrigandReady, 0);
            float[] cock = SoundSynth.Generate(Sound.BrigandCock, 0);
            Assert.That(ready, Is.Not.EqualTo(cock));
            Assert.That(SoundSynth.StandIn(Sound.BrigandReady), Is.EqualTo(Sound.BrigandReady));
        }

        [Test]
        public void NoPlainFloorIsDrawnAtTheSameHeightAsTheTilesOverIt()
        {
            int tiles = 0;
            var faults = new List<string>();
            foreach (GameObject prefab in Rooms())
            {
                GameObject room = Object.Instantiate(prefab);
                var hidden = new HashSet<Renderer>();
                foreach (Dressing dressing in room.GetComponentsInChildren<Dressing>(true))
                {
                    hidden.UnionWith(dressing.Hidden);
                }

                var plain = new List<Renderer>();
                foreach (Renderer part in room.GetComponentsInChildren<Renderer>(true))
                {
                    if (part.name.StartsWith("Floor") && !hidden.Contains(part))
                    {
                        plain.Add(part);
                    }
                }

                foreach (Dressing dressing in room.GetComponentsInChildren<Dressing>(true))
                {
                    foreach (Dressing.Placement placement in dressing.Placements)
                    {
                        if (placement.key != "Tiles/FloorTIle")
                        {
                            continue;
                        }

                        tiles++;
                        Vector3 at = dressing.Anchor.TransformPoint(placement.position);
                        foreach (Renderer part in plain)
                        {
                            Bounds b = part.bounds;
                            bool over = at.x > b.min.x && at.x < b.max.x && at.z > b.min.z && at.z < b.max.z;
                            if (over && Mathf.Abs(b.max.y - at.y) < 0.015f)
                            {
                                faults.Add($"{prefab.name}: {part.name} shares its height with the tile at {at}");
                            }
                        }
                    }
                }

                Object.DestroyImmediate(room);
            }

            Assert.That(faults, Is.Empty);
            Assert.That(tiles, Is.GreaterThan(200), "the rooms' floors are tiled");
        }
    }
}
