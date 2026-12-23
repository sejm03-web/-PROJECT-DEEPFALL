using System.Collections;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (part of -deepfallUiShots, 0.8.1): stands a room with height on its own, pictures it, times how long it
    /// takes to draw, drops the player off its edges, and sees whether a Hollow finds its way to them on another level.
    /// </summary>
    public static class HeightTrial
    {
        private static readonly Vector3 Apart = new Vector3(600f, 0f, 600f);

        private static void Mend()
        {
            Players.Local.Health.Heal(1000f);
            if (Players.Local.TryGetComponent(out Bleeding wound))
            {
                wound.Stop();
            }
        }

        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            var motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (runner == null || motor == null)
            {
                yield break;
            }

            Vector3 home = motor.transform.position;
            Quaternion facing = motor.transform.rotation;
            yield return Room(runner, motor, picture, "Room_GalleryHall",
                new[] { (new Vector3(12f, 1.7f, 1.5f), new Vector3(12f, 2.6f, 20f)), (new Vector3(22f, 5.4f, 22f), new Vector3(9f, 0f, 9f)), (new Vector3(2f, 1.7f, 3f), new Vector3(14f, 2.5f, 14f)) },
                new Vector3(22f, 3.7f, 16.5f), new Vector3(12f, 0.1f, 5f), new Vector3(12f, 3.7f, 19f));
            yield return Edges(runner, motor);
            yield return Room(runner, motor, picture, "Room_BrokenBridge",
                new[] { (new Vector3(12f, 1.9f, 1.2f), new Vector3(12f, -0.8f, 14f)), (new Vector3(22.5f, 2.6f, 22.5f), new Vector3(10f, -2.4f, 10f)), (new Vector3(6f, -1.9f, 18f), new Vector3(16f, -2f, 8f)) },
                new Vector3(8f, -3.4f, 8f), new Vector3(2.2f, 0.1f, 20f), new Vector3(12f, 0.2f, 17f));
            motor.Teleport(home, facing);
            Mend();
            yield return null;
        }

        /// <summary>Pictures and times each of the Cathedral's halls, in its own light (0.8.3).</summary>
        public static IEnumerator Cathedral(System.Func<string, IEnumerator> picture, string[] only = null)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            var motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (runner == null || motor == null)
            {
                yield break;
            }

            Vector3 home = motor.transform.position;
            Quaternion facing = motor.transform.rotation;
            Camera usual = Camera.main;
            usual.enabled = false;
            var camera = new GameObject("PlaceCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.tag = "MainCamera";
            camera.fieldOfView = 78f;
            PlaceLook.Apply(DungeonPlace.Cathedral);
            foreach ((string name, Vector3 from, Vector3 to) in new[]
            {
                ("Room_FortressStart", new Vector3(7.6f, 1.8f, 10.8f), new Vector3(4f, 1.6f, 2f)),
                ("Room_FortressStoreroom", new Vector3(10.6f, 1.9f, 4.4f), new Vector3(2f, 1.2f, 7f)),
                ("Room_FortressCell", new Vector3(1.6f, 1.9f, 2.6f), new Vector3(8f, 1f, 8f)),
                ("Room_FallenPassage", new Vector3(6f, 1.8f, 0.9f), new Vector3(5f, 1.6f, 9f)),
                ("Room_RuinedCourtyard", new Vector3(18.4f, 1.8f, 1.4f), new Vector3(8f, 4.6f, 20f)),
                ("Room_RuinedCourtyard", new Vector3(2f, 5.4f, 21.6f), new Vector3(18f, 2.6f, 6f)),
                ("Room_RuinedCourtyard", new Vector3(5.6f, 1.8f, 4f), new Vector3(20f, 3.4f, 16f)),
                ("Room_CathedralStart", new Vector3(10.8f, 1.7f, 1.2f), new Vector3(3f, 1.4f, 9f)),
                ("Room_CathedralVault", new Vector3(1.4f, 1.8f, 1.4f), new Vector3(9f, 1f, 9f)),
                ("Room_StatueNave", new Vector3(12f, 1.8f, 1.4f), new Vector3(12f, 3.6f, 30f)),
                ("Room_StatueNave", new Vector3(20.5f, 2f, 5f), new Vector3(3f, 2.6f, 20f)),
                ("Room_FloodedCrypt", new Vector3(1.6f, 2f, 10.6f), new Vector3(15f, -0.6f, 4.5f)),
                ("Room_BridgeCrossing", new Vector3(12f, 2f, 1.4f), new Vector3(12f, -0.4f, 14f)),
                ("Room_BridgeCrossing", new Vector3(6f, -1.8f, 18.4f), new Vector3(16f, -0.8f, 8f)),
                ("Room_BellTower", new Vector3(11f, 1.7f, 1.2f), new Vector3(4.5f, 4.2f, 8f)),
                ("Room_Cloister", new Vector3(1.2f, 1.8f, 1.2f), new Vector3(8f, 1f, 8f)),
                ("Room_ChoirBalcony", new Vector3(12f, 1.8f, 0.9f), new Vector3(7f, 3.6f, 11f)),
                ("Room_ChoirBalcony", new Vector3(22.6f, 5.4f, 1.6f), new Vector3(8f, 2.4f, 8f)),
                ("Room_DrownedChapel", new Vector3(12f, 2f, 1.4f), new Vector3(12f, 1.6f, 18f)),
                ("Room_BladeWalk", new Vector3(12f, 2f, 1.2f), new Vector3(12f, -0.6f, 14f)),
                ("Room_BladeWalk", new Vector3(12f, -1.6f, 5f), new Vector3(13f, -0.4f, 15f)),
                ("Room_CrackedHall", new Vector3(22.8f, 2.2f, 1.2f), new Vector3(12f, -0.8f, 7f)),
                ("Room_GateHouse", new Vector3(21f, 2f, 2f), new Vector3(9f, 2f, 14f)),
                ("Room_MournersCrossing", new Vector3(6f, 1.8f, 0.8f), new Vector3(7f, 1.6f, 9f)),
                ("Room_FloodedPassage", new Vector3(1.4f, 2f, 2f), new Vector3(14f, 0f, 7f)),
                ("Room_Reliquary", new Vector3(1.4f, 1.8f, 2.8f), new Vector3(7f, 1.2f, 7f)),
                ("Room_DrownedTreasury", new Vector3(1.4f, 1.9f, 3.4f), new Vector3(9f, 0.4f, 8.4f)),
                ("Room_Rotunda", new Vector3(6f, 1.8f, 0.8f), new Vector3(7f, 1.6f, 9f)),
                ("Room_LongPassage", new Vector3(1.2f, 1.8f, 6f), new Vector3(16f, 1.3f, 6f)),
                ("Room_Guardroom", new Vector3(6f, 2.2f, 0.9f), new Vector3(6.4f, 0.9f, 9f)),
                ("Room_Ossuary", new Vector3(6f, 2f, 0.9f), new Vector3(6.4f, 0.9f, 9f)),
                ("Room_SideChapel", new Vector3(6f, 2.2f, 0.9f), new Vector3(6.4f, 0.9f, 9f)),
                ("Room_Baptistery", new Vector3(6f, 2.2f, 0.9f), new Vector3(6.4f, 0.9f, 9f)),
                ("Room_BrokenGuardhouse", new Vector3(6f, 2.2f, 0.9f), new Vector3(6.4f, 0.9f, 9f)),
                ("Room_Kennels", new Vector3(6f, 2.2f, 0.9f), new Vector3(6.4f, 0.9f, 9f)),
                ("Room_BrokenBattlements", new Vector3(3f, 2.4f, 1.6f), new Vector3(16f, 2f, 16f)),
                ("Room_BrokenBattlements", new Vector3(21f, 5.4f, 21f), new Vector3(8f, 0f, 8f)),
                ("Room_CollapsedBridge", new Vector3(12f, 2.4f, 1.4f), new Vector3(12f, 0f, 14f)),
                ("Room_FloodedUndercroft", new Vector3(1.6f, 2f, 6f), new Vector3(16f, 0.4f, 6f)),
                ("Room_FallenTower", new Vector3(2f, 2.4f, 2f), new Vector3(13f, 2.4f, 13f)),
                ("Room_Barracks", new Vector3(1.6f, 2.2f, 6f), new Vector3(16f, 1f, 6f)),
                ("Room_SallyPassage", new Vector3(6f, 1.9f, 0.9f), new Vector3(6f, 2.4f, 8f)),
                ("Room_Strongroom", new Vector3(2.4f, 1.9f, 2.4f), new Vector3(10f, 1f, 10f)),
                ("Room_CountingRoom", new Vector3(2f, 1.9f, 2f), new Vector3(10f, 0.8f, 9f)),
            })
            {
                if (only != null && !System.Array.Exists(only, part => name.Contains(part)))
                {
                    continue;
                }

                RoomTemplate room = Object.Instantiate(runner.Template(name), Apart, Quaternion.identity);
                for (int i = 0; i < room.Doorways.Count; i++)
                {
                    room.SetDoorwayOpen(i, false);
                }

                // Those that fit anywhere are shown as in the Cathedral.
                PlaceLook.Apply(room.Place == DungeonPlace.Any ? DungeonPlace.Cathedral : room.Place);
                if (room.Place == DungeonPlace.Fortress)
                {
                    Object.Instantiate(runner.Sky, room.transform);
                }

                motor.Teleport(Apart + from + Vector3.down * 1.6f, Quaternion.identity);
                camera.transform.position = Apart + from;
                camera.transform.LookAt(Apart + to);
                yield return new WaitForSeconds(0.3f);
                float began = Time.realtimeSinceStartup;
                for (int f = 0; f < 40; f++)
                {
                    yield return null;
                }

                float took = (Time.realtimeSinceStartup - began) * 1000f / 40f;
                yield return picture($"10_{name}_{from.x:0}_{from.y:0}");
                Debug.Log($"DEEPFALL: height trial: {name}: {took:0.0} ms a frame.");
                if (name == "Room_CrackedHall")
                {
                    motor.Teleport(Apart + new Vector3(15f, 0.05f, 7f), Quaternion.identity);
                    yield return new WaitForSeconds(0.5f);
                    float held = Apart.y - motor.transform.position.y;
                    yield return new WaitForSeconds(2f);
                    Debug.Log($"DEEPFALL: height trial: a cracked slab held the player for half a second ({held:0.0} m down), then dropped them {Apart.y - motor.transform.position.y:0.0} m.");
                    yield return picture("10_CrackedHall_after");
                }
                if (name == "Room_SallyPassage")
                {
                    yield return Stones(runner, motor, room, picture);
                }

                if (name == "Room_GateHouse")
                {
                    // Through the gateway at chest height: barred, then clear once the lever has been pulled.
                    bool Clear() => !Physics.CheckCapsule(Apart + new Vector3(14.5f, 0.5f, 9.5f), Apart + new Vector3(14.5f, 1.5f, 9.5f), 0.4f, ~0, QueryTriggerInteraction.Ignore);
                    bool before = Clear();
                    room.GetComponentInChildren<Deepfall.Traps.ContraptionLever>().Works.Fire();
                    yield return new WaitForSeconds(4f);
                    var block = room.GetComponentInChildren<Deepfall.Traps.Portcullis>().GetComponentInChildren<UnityEngine.AI.NavMeshObstacle>();
                    Debug.Log($"DEEPFALL: height trial: cage gateway clear before the lever {before}, after {Clear()}; still shut to enemies {block.enabled}.");
                    yield return picture("10_GateHouse_open");
                }

                Object.Destroy(room.gameObject);
                yield return null;
            }

            PlaceLook.Apply(DungeonPlace.Dungeon);
            Object.Destroy(camera.gameObject);
            usual.enabled = true;
            motor.Teleport(home, facing);
            Mend();
            yield return null;
        }

        /// <summary>Loose stones (0.8.14): one who stands beneath is struck, one who steps aside in time is not, and enemies are struck too.</summary>
        private static IEnumerator Stones(DungeonRunner runner, PlayerMotor motor, RoomTemplate room, System.Func<string, IEnumerator> picture)
        {
            var health = motor.GetComponent<Health>();
            var stones = room.GetComponentInChildren<Deepfall.Traps.LooseMasonry>();
            Vector3 under = stones.transform.position;
            foreach (string how in new[] { "stood beneath", "stepped aside", "fired a gun nearby", "a Hollow beneath" })
            {
                RoomTemplate again = Object.Instantiate(runner.Template("Room_SallyPassage"), room.transform.position, Quaternion.identity);
                room.gameObject.SetActive(false);
                stones = again.GetComponentInChildren<Deepfall.Traps.LooseMasonry>();
                Mend();
                EnemyController hollow = null;
                motor.Teleport(under + (how == "stood beneath" || how == "stepped aside" ? Vector3.up * 0.05f : new Vector3(0f, 0.05f, -4.5f)), Quaternion.identity);
                if (how == "a Hollow beneath")
                {
                    hollow = runner.SpawnAsHostDid(0, under + Vector3.up * 0.05f, 180f, false, "TrialCrushed");
                }

                yield return null;
                float before = health.Model.Current;
                float hollowBefore = hollow != null ? hollow.Health.Model.Current : 0f;
                if (how == "fired a gun nearby")
                {
                    EnemyHearing.MakeNoise(motor.transform.position, 35f);
                }

                if (hollow != null)
                {
                    stones.Fire();
                }

                float began = Time.time;
                while (!stones.Sprung && Time.time - began < 2f)
                {
                    yield return null;
                }

                float sprung = Time.time - began;
                yield return new WaitForSeconds(0.45f);
                if (how == "stood beneath")
                {
                    yield return picture("10_Masonry_warning");
                }

                if (how == "stepped aside")
                {
                    motor.Teleport(under + new Vector3(0f, 0.05f, -3f), Quaternion.identity);
                }

                while (!stones.Landed && Time.time - began < 5f)
                {
                    yield return null;
                }

                float landed = Time.time - began;
                yield return new WaitForSeconds(0.3f);
                Debug.Log($"DEEPFALL: height trial: loose stones, {how}: sprung {stones.Sprung} after {sprung:0.00} s, down after {landed:0.0} s; the player lost {before - health.Model.Current:0}"
                    + (hollow != null ? $", the Hollow {hollowBefore - hollow.Health.Model.Current:0}." : "."));
                if (hollow != null)
                {
                    Object.Destroy(hollow.gameObject);
                }

                if (how == "stepped aside")
                {
                    yield return picture("10_Masonry_fallen");
                }

                Object.Destroy(again.gameObject);
                yield return null;
            }

            Mend();
            room.gameObject.SetActive(true);
        }

        /// <summary>Knocks over edges (0.8.2): a Hollow and the player at a gap in the railing, and at the railing itself.</summary>
        private static IEnumerator Edges(DungeonRunner runner, PlayerMotor motor)
        {
            RoomTemplate room = Object.Instantiate(runner.Template("Room_GalleryHall"), Apart, Quaternion.identity);
            var surface = room.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            foreach (bool railing in new[] { false, true })
            {
                float z = railing ? 13f : 16.5f;
                motor.Teleport(Apart + new Vector3(1.2f, 3.7f, z), Quaternion.Euler(0f, 90f, 0f));
                EnemyController hollow = runner.SpawnAsHostDid(0, Apart + new Vector3(3.2f, 3.6f, z), -90f, false, "TrialFaller");
                yield return new WaitForSeconds(0.4f);
                float before = hollow.Health.Model.Current;
                hollow.Health.ApplyDamage(new DamageInfo(1f, motor.gameObject, Vector3.right, hollow.transform.position + Vector3.up, 20f));
                yield return new WaitForSeconds(1.5f);
                Debug.Log($"DEEPFALL: height trial: a staggered Hollow at {(railing ? "a railing" : "a gap")} dropped {3.6f - hollow.transform.position.y:0.0} m and lost {before - hollow.Health.Model.Current:0} health; state {hollow.State}.");
                hollow.gameObject.SetActive(false);
                Object.Destroy(hollow.gameObject);

                Mend();
                motor.Teleport(Apart + new Vector3(3.2f, 3.7f, z), Quaternion.Euler(0f, -90f, 0f));
                yield return new WaitForSeconds(0.3f);
                Players.Local.Health.ApplyDamage(new DamageInfo(5f, null, Vector3.right, motor.transform.position + Vector3.up, 1f));
                yield return new WaitForSeconds(1.5f);
                Debug.Log($"DEEPFALL: height trial: the player, struck hard at {(railing ? "a railing" : "a gap")}, dropped {3.6f - motor.transform.position.y:0.0} m.");
                Mend();
            }

            // A gunman on the balcony, and the player in the hall below.
            motor.Teleport(Apart + new Vector3(13f, 0.1f, 13f), Quaternion.identity);
            EnemyController brigand = runner.SpawnAsHostDid(1, Apart + new Vector3(2.4f, 3.6f, 15f), 90f, false, "TrialGunman");
            brigand.HoldPost();
            yield return new WaitForSeconds(0.3f);
            brigand.Health.ApplyDamage(new DamageInfo(1f, motor.gameObject, Vector3.left, brigand.transform.position + Vector3.up, 0f));
            int shots = 0;
            EnemyState last = brigand.State;
            float until = Time.time + 9f;
            while (Time.time < until)
            {
                Mend();
                if (last == EnemyState.Aiming && brigand.State == EnemyState.Reloading)
                {
                    shots++;
                }

                last = brigand.State;
                yield return null;
            }

            Debug.Log($"DEEPFALL: height trial: a gunman on the balcony fired {shots} times in 9 s and is {brigand.transform.position.y - Apart.y:0.0} m up.");
            brigand.gameObject.SetActive(false);
            Object.Destroy(brigand.gameObject);
            Object.Destroy(room.gameObject);
            yield return null;
        }

        private static IEnumerator Room(DungeonRunner runner, PlayerMotor motor, System.Func<string, IEnumerator> picture, string name,
            (Vector3 from, Vector3 to)[] views, Vector3 refuge, Vector3 hunterAt, Vector3 ledge)
        {
            RoomTemplate template = runner.Template(name);
            RoomTemplate room = Object.Instantiate(template, Apart, Quaternion.identity);
            for (int i = 0; i < room.Doorways.Count; i++)
            {
                room.SetDoorwayOpen(i, false);
            }

            var surface = room.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            motor.Teleport(Apart + refuge, Quaternion.identity);
            yield return new WaitForSeconds(0.5f);

            Camera usual = Camera.main;
            usual.enabled = false;
            var camera = new GameObject("HeightCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.tag = "MainCamera";
            camera.fieldOfView = 75f;
            for (int i = 0; i < views.Length; i++)
            {
                camera.transform.position = Apart + views[i].from;
                camera.transform.LookAt(Apart + views[i].to);
                yield return null;
                yield return null;
                float began = Time.realtimeSinceStartup;
                const int frames = 60;
                for (int f = 0; f < frames; f++)
                {
                    yield return null;
                }

                float took = (Time.realtimeSinceStartup - began) * 1000f / frames;
                yield return picture($"9_{name}_{i + 1}");
                Debug.Log($"DEEPFALL: height trial: {name} view {i + 1}: {took:0.0} ms a frame.");
            }

            Object.Destroy(camera.gameObject);
            usual.enabled = true;

            // Off an edge.
            float hurt = 0f;
            void Count(DamageInfo info) => hurt += info.Amount;
            Mend();
            Players.Local.Health.DamageTaken += Count;
            motor.Teleport(Apart + ledge, Quaternion.identity);
            yield return new WaitForSeconds(1.6f);
            Debug.Log($"DEEPFALL: height trial: {name}: fell {ledge.y - motor.transform.position.y:0.0} m for {hurt:0} damage, in water {Deepfall.World.ShallowWater.At(motor.transform.position)}.");

            // Hunted from another level.
            motor.Teleport(Apart + refuge, Quaternion.identity);
            Mend();
            yield return new WaitForSeconds(0.5f);
            hurt = 0f;
            Vector3 way = refuge - hunterAt;
            EnemyController hunter = runner.SpawnAsHostDid(0, Apart + hunterAt, Quaternion.LookRotation(new Vector3(way.x, 0f, way.z)).eulerAngles.y, false, "TrialHunter");
            yield return new WaitForSeconds(0.3f);
            hunter.Health.ApplyDamage(new DamageInfo(1f, motor.gameObject, Vector3.forward, hunter.transform.position + Vector3.up, 0f));
            float started = Time.time;
            float wrong = 0f;
            bool arrived = false;
            while (Time.time - started < 25f && !arrived)
            {
                Mend();
                Vector3 off = hunter.transform.position - motor.transform.position;
                bool level = Mathf.Abs(off.y) < 1f;
                off.y = 0f;
                if (!level && hunter.State == EnemyState.Attacking)
                {
                    wrong += Time.deltaTime;
                }

                arrived = level && off.magnitude < 2.5f;
                yield return null;
            }

            Debug.Log($"DEEPFALL: height trial: {name}: a Hollow {(arrived ? "reached" : "NEVER REACHED")} the player on another level in {Time.time - started:0.0} s; swung from the wrong level for {wrong:0.0} s; took {hurt:0} damage on the way.");
            Players.Local.Health.DamageTaken -= Count;
            hunter.gameObject.SetActive(false);
            Object.Destroy(hunter.gameObject);
            Object.Destroy(room.gameObject);
            Mend();
            yield return null;
        }
    }
}
