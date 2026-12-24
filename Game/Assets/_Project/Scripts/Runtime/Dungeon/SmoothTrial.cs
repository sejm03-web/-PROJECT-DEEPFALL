using System.Collections;
using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Dungeon
{
    /// <summary>Testing (part "smooth" of -deepfallUiShots, with -deepfallSmooth): walks a whole floor at a run, then stands in a big fight.</summary>
    public static class SmoothTrial
    {
        public static IEnumerator Run()
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            PlayerMotor motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (runner == null || motor == null || SmoothWatch.Current == null)
            {
                yield break;
            }

            (int vsync, int target) = (QualitySettings.vSyncCount, Application.targetFrameRate);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 144;
            // Never killed: the dead go home, and the fight would then be timed in the hub.
            Players.Local.Health.Model.Least = 1f;
            SmoothWatch.Current.Tell("before");

            // Closed doors would end the walk at the first of them.
            foreach (Deepfall.Interaction.Door door in Object.FindObjectsByType<Deepfall.Interaction.Door>())
            {
                door.MatchOthers(true, 100f, 0f, false);
            }

            yield return new WaitForSeconds(2f);
            int reached = 0;

            // Every room in turn, at a run.
            Vector3 at = motor.transform.position;
            bool stood = NavMesh.SamplePosition(at, out NavMeshHit under, 0.3f, NavMesh.AllAreas);
            bool found = NavMesh.SamplePosition(at, out under, 3f, NavMesh.AllAreas);
            if (!stood)
            {
                Debug.Log($"DEEPFALL: smooth: the start {at} is off the enemies' floor; nearest {(found ? under.position.ToString() : "none")}.");
            }

            at = found ? under.position : at;
            Vector3 home = at;
            Routes(runner, home, "before the walk, from the start");
            foreach (RoomTemplate room in runner.BuiltRooms)
            {
                Vector3 middle = room.transform.TransformPoint(new Vector3(room.Width * RoomTemplate.CellSize * 0.5f, 0f, room.Depth * RoomTemplate.CellSize * 0.5f));
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(middle, out NavMeshHit near, 6f, NavMesh.AllAreas) || !NavMesh.CalculatePath(at, near.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                {
                    Debug.Log($"DEEPFALL: smooth walk: no way to {room.name} at {middle} from {at}: {path.status}{StoppedBy(path)}.");
                    continue;
                }

                reached++;
                foreach (Vector3 corner in path.corners)
                {
                    while (Vector3.Distance(at, corner) > 0.15f)
                    {
                        Vector3 way = corner - at;
                        way.y = 0f;
                        at = Vector3.MoveTowards(at, corner, 6.5f * Time.deltaTime);
                        Quaternion facing = way.sqrMagnitude > 0.001f ? Quaternion.RotateTowards(motor.transform.rotation, Quaternion.LookRotation(way), 260f * Time.deltaTime) : motor.transform.rotation;
                        motor.Teleport(at + Vector3.up * 0.05f, facing);
                        Mend();
                        yield return null;
                    }
                }
            }

            Doorways(runner);
            Routes(runner, home, "after the walk, from the start");
            Routes(runner, at, $"after the walk, from {at}");
            Debug.Log($"DEEPFALL: smooth walk: {reached} of {runner.BuiltRooms.Count} rooms.");
            SmoothWatch.Current.Tell($"walking {PlaceLook.Name(runner.Place)}");
            yield return ShotInParts(motor.transform);
            SmoothWatch.Current.Tell("a shot in parts");
            yield return Friends(motor);

            // A fight with ten, struck now and then so that they flinch, stagger and fall.
            var foes = new List<EnemyController>();
            Vector3 centre = motor.transform.position;
            for (int i = 0; i < 10; i++)
            {
                Vector3 spot = centre + Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward * 4f;
                if (NavMesh.SamplePosition(spot, out NavMeshHit near, 3f, NavMesh.AllAreas))
                {
                    foes.Add(runner.SpawnAsHostDid((byte)(i % 3), near.position, i * 36f + 180f, false, "TrialSmooth"));
                }
            }

            float until = Time.time + 25f, strike = Time.time + 2f;
            int blows = 0;
            while (Time.time < until)
            {
                Mend();
                if (Time.time > strike)
                {
                    strike = Time.time + 0.7f;
                    EnemyController foe = foes[blows++ % foes.Count];
                    if (foe != null && !foe.Health.IsDead)
                    {
                        SmoothWatch.Current.Doing = $"blow {blows} at {Time.timeSinceLevelLoad:0.00} on {foe.name}";
                        Vector3 away = (foe.transform.position - motor.transform.position).normalized;
                        foe.Health.ApplyDamage(new DamageInfo(blows % 5 == 0 ? 60f : 14f, motor.gameObject, away, foe.transform.position + Vector3.up, blows % 3 == 0 ? 3f : 0.4f));
                    }
                }

                yield return null;
            }

            SmoothWatch.Current.Tell("a big fight");
            Debug.Log($"DEEPFALL: smooth fight: {blows} blows; still in the dungeon {runner != null}; foes left {foes.FindAll(f => f != null && !f.Health.IsDead).Count} of {foes.Count}.");
            QualitySettings.vSyncCount = vsync;
            Application.targetFrameRate = target;
        }

        /// <summary>
        /// Three friends close by in full steel, each striking away: as fast as the game will go, first with nobody there, then
        /// with them, and then with their hands whole however far off they are (0.15.4).
        /// </summary>
        private static IEnumerator Friends(PlayerMotor motor)
        {
            PlayerFigure pattern = null;
            foreach (PlayerFigure each in Object.FindObjectsByType<PlayerFigure>(FindObjectsInactive.Include))
            {
                pattern = each.IsBound ? pattern : each;
            }

            if (pattern == null)
            {
                Debug.Log("DEEPFALL: smooth friends: nobody to copy.");
                yield break;
            }

            // Looking the way with the most room, and kept there whatever comes to bother them.
            Vector3 stand = motor.transform.position;
            float clear = 0f, yaw = 0f;
            for (int turn = 0; turn < 360; turn += 15)
            {
                float far = Physics.SphereCast(stand + Vector3.up * 1.2f, 0.4f, Quaternion.Euler(0f, turn, 0f) * Vector3.forward, out RaycastHit wall, 12f, ~0, QueryTriggerInteraction.Ignore) ? wall.distance : 12f;
                (clear, yaw) = far > clear ? (far, turn) : (clear, yaw);
            }

            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            void Stay()
            {
                motor.Teleport(stand, facing);
                Mend();
            }

            int target = Application.targetFrameRate;
            Application.targetFrameRate = -1;
            float until = Time.time + 5f;
            while (Time.time < until)
            {
                Stay();
                yield return null;
            }

            SmoothWatch.Current.Tell("no friends");
            var friends = new List<PlayerFigure>();
            Camera eye = Camera.main;
            Vector3 ahead = facing * Vector3.forward;
            for (int i = 0; i < 3; i++)
            {
                PlayerFigure friend = Object.Instantiate(pattern, stand + ahead * (2f + i % 2 * 0.6f) + Vector3.Cross(Vector3.up, ahead) * (i - 1) * 1.1f, Quaternion.LookRotation(-ahead));
                friend.gameObject.SetActive(true);
                friend.transform.localScale = Vector3.one;
                friend.Bind(PlayerFigure.Person);
                foreach (Transform part in friend.GetComponentsInChildren<Transform>(true))
                {
                    part.gameObject.layer = 0;
                }

                friend.Wear(new FigureGear { Head = 1, Chest = (byte)(4 + i % 2), Hands = 1, Legs = 1, Boots = 1, Weapon = (byte)WeaponVisual.Cutlass });
                friend.Colour(Color.red, i + 1);
                friends.Add(friend);
            }

            // Not the frame in which they are made.
            yield return new WaitForSeconds(0.5f);
            SmoothWatch.Current.Tell("friends arriving");
            foreach (string how in new[] { "three friends", "three friends, hands whole" })
            {
                foreach (PlayerFigure friend in friends)
                {
                    foreach (Renderer part in friend.GetComponentsInChildren<Renderer>(true))
                    {
                        part.forceMeshLod = (short)(how == "three friends" ? -1 : 0);
                    }
                }

                var doing = new FigureSignal[friends.Count];
                until = Time.time + 6f;
                while (Time.time < until)
                {
                    Stay();
                    for (int i = 0; i < friends.Count; i++)
                    {
                        FigureAct act = Mathf.Repeat(Time.time + i * 0.3f, 1f) < 0.35f ? FigureAct.LightWindUp : Mathf.Repeat(Time.time + i * 0.3f, 1f) < 0.55f ? FigureAct.LightStrike : FigureAct.LightRecover;
                        if (doing[i].Act != act)
                        {
                            doing[i].Begin(act, act == FigureAct.LightWindUp ? 0.35f : act == FigureAct.LightStrike ? 0.2f : 0.45f);
                        }

                        friends[i].Signal(doing[i], 0f, false, false);
                    }

                    yield return null;
                }

                int seen = 0;
                foreach (PlayerFigure friend in friends)
                {
                    Vector3 on = eye.WorldToViewportPoint(friend.transform.position + Vector3.up * 1.2f);
                    seen += on.z > 0f && on.x > 0f && on.x < 1f && on.y > 0f && on.y < 1f ? 1 : 0;
                }

                SmoothWatch.Current.Tell($"{how} ({seen} on screen, {clear:0.0} m clear)");
            }

            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "UiShots", "Friends.png"));
            yield return new WaitForSeconds(0.3f);
            friends.ForEach(f => Object.Destroy(f.gameObject));
            Application.targetFrameRate = target;
        }

        /// <summary>The first shot, a part at a time, to see which part holds up a frame.</summary>
        private static IEnumerator ShotInParts(Transform player)
        {
            Vector3 at = player.position + Vector3.up * 1.6f + player.forward * 3f;
            var material = (Material)typeof(PlayerFirearm).GetField("effectMaterial", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(player.root.GetComponentInChildren<PlayerFirearm>());
            var parts = new (string name, System.Action act)[]
            {
                ("sound", () => Deepfall.Audio.GameAudio.PlayAt(Deepfall.Audio.Sound.PistolShot, at, 1f, 70f)),
                ("muzzle", () => ShotEffects.MuzzleBlast(at, player.right, material)),
                ("tracer", () => ShotEffects.Tracer(at, at + player.right * 3f, material)),
                ("impact", () => ShotEffects.Impact(at, Vector3.up, material)),
                ("hurt", () => Players.Local.Health.ApplyDamage(new DamageInfo(20f, player.gameObject, player.forward, at, 1f) { Unblockable = true })),
            };
            foreach ((string name, System.Action act) in parts)
            {
                yield return new WaitForSeconds(0.5f);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                act();
                double own = watch.Elapsed.TotalMilliseconds;
                float most = 0f;
                for (int i = 0; i < 6; i++)
                {
                    yield return null;
                    most = Mathf.Max(most, Time.unscaledDeltaTime * 1000f);
                }

                Debug.Log($"DEEPFALL: smooth shot, {name}: {own:0.0} ms of its own, slowest frame after {most:0.0} ms.");
            }
        }

        private static void Routes(DungeonRunner runner, Vector3 from, string when)
        {
            var missed = new List<string>();
            foreach (RoomTemplate room in runner.BuiltRooms)
            {
                foreach (RoomTemplate.Doorway doorway in room.Doorways)
                {
                    if (doorway.plug != null && doorway.plug.activeSelf)
                    {
                        continue;
                    }

                    Vector3 centre = room.transform.TransformPoint(RoomTemplate.DoorwayCentre(doorway.socket));
                    Vector3 middle = room.transform.TransformPoint(new Vector3(room.Width * RoomTemplate.CellSize * 0.5f, 0f, room.Depth * RoomTemplate.CellSize * 0.5f));
                    Vector3 inward = Vector3.Cross(Vector3.up, room.transform.TransformDirection(RoomTemplate.DoorwayAcross(doorway.socket.side))).normalized;
                    inward *= Vector3.Dot(inward, middle - centre) < 0f ? -1f : 1f;
                    var path = new NavMeshPath();
                    if (!NavMesh.SamplePosition(centre + inward * 1.5f, out NavMeshHit near, 1.5f, NavMesh.AllAreas) || !NavMesh.CalculatePath(from, near.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    {
                        missed.Add($"{room.name} {centre}");
                    }
                }
            }

            Debug.Log($"DEEPFALL: smooth walk: {when}: {missed.Count} doorways out of reach: {string.Join("; ", missed)}");
        }

        /// <summary>Every open doorway that nobody could walk through, and what stands in it.</summary>
        private static void Doorways(DungeonRunner runner)
        {
            foreach (RoomTemplate room in runner.BuiltRooms)
            {
                foreach (RoomTemplate.Doorway doorway in room.Doorways)
                {
                    if (doorway.plug != null && doorway.plug.activeSelf)
                    {
                        continue;
                    }

                    Vector3 centre = room.transform.TransformPoint(RoomTemplate.DoorwayCentre(doorway.socket)), across = room.transform.TransformDirection(RoomTemplate.DoorwayAcross(doorway.socket.side));
                    Vector3 through = Vector3.Cross(Vector3.up, across).normalized;
                    var walk = new System.Text.StringBuilder();
                    for (float step = -2f; step <= 2f; step += 0.25f)
                    {
                        walk.Append(NavMesh.SamplePosition(centre + through * step, out _, 0.3f, NavMesh.AllAreas) ? "+" : ".");
                    }

                    var path = new NavMeshPath();
                    bool ends = NavMesh.SamplePosition(centre - through * 2f, out NavMeshHit a, 1f, NavMesh.AllAreas) & NavMesh.SamplePosition(centre + through * 2f, out NavMeshHit b, 1f, NavMesh.AllAreas);
                    if (ends && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    {
                        continue;
                    }

                    var there = new HashSet<string>();
                    foreach (Collider each in Physics.OverlapBox(centre + Vector3.up * 1.2f, new Vector3(2.2f, 1.15f, 2.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    {
                        Bounds b2 = each.bounds;
                        there.Add($"{each.transform.parent?.name}/{each.name} {b2.min:0.00}..{b2.max:0.00}");
                    }

                    // Whether someone the size of a player could squeeze by, anywhere across.
                    for (float step = -2f; step <= 2f; step += 0.25f)
                    {
                        bool gap = false;
                        for (float side = -1.2f; side <= 1.2f; side += 0.1f)
                        {
                            Vector3 foot = centre + through * step + across * side;
                            gap |= !Physics.CheckCapsule(foot + Vector3.up * 0.5f, foot + Vector3.up * 1.4f, 0.35f, ~0, QueryTriggerInteraction.Ignore);
                        }

                        walk.Append(gap ? "o" : "X");
                    }

                    Debug.Log($"DEEPFALL: smooth walk: doorway of {room.name} ({room.Category}) at {centre} shut {walk}: {string.Join(", ", there)}");
                }
            }
        }

        /// <summary>Where a path gave out, and what is blocking the floor near there.</summary>
        private static string StoppedBy(NavMeshPath path)
        {
            if (path.corners.Length == 0)
            {
                return ", no path at all";
            }

            Vector3 end = path.corners[path.corners.Length - 1];
            var near = new List<string>();
            foreach (NavMeshObstacle block in Object.FindObjectsByType<NavMeshObstacle>())
            {
                if (block.enabled && Vector3.Distance(block.transform.position, end) < 7f)
                {
                    near.Add($"{block.transform.parent?.name}/{block.name} {Vector3.Distance(block.transform.position, end):0.0} m");
                }
            }

            return $", stopped at {end}, near {string.Join(", ", near)}";
        }

        private static void Mend()
        {
            Players.Local.Health.Heal(1000f);
            if (Players.Local.TryGetComponent(out Bleeding wound))
            {
                wound.Stop();
            }
        }
    }
}
