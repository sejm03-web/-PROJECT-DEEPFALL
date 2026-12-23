using System.Collections;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (0.9.2): a Wraith struck while it is faint and while it is solid, burnt, and led through a wall, with
    /// pictures of each shape it takes.
    /// </summary>
    public static class WraithTrial
    {
        private static readonly Vector3 Apart = new Vector3(1700f, 0f, 700f);

        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            PlayerPresence player = Players.Local;
            if (runner == null || player == null)
            {
                yield break;
            }

            var motor = player.GetComponent<PlayerMotor>();
            Vector3 home = player.transform.position;
            RoomTemplate design = runner.Template("Room_Guardroom");
            float width = design.Width * RoomTemplate.CellSize;
            RoomTemplate near = Object.Instantiate(design, Apart, Quaternion.identity);
            RoomTemplate far = Object.Instantiate(design, Apart + Vector3.right * width, Quaternion.identity);
            var surface = near.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            Vector3 middle = Apart + new Vector3(width * 0.5f, 0f, near.Depth * RoomTemplate.CellSize * 0.5f);

            var camera = new GameObject("TrialCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.fieldOfView = 50f;
            camera.tag = "MainCamera";
            void Look(Transform at, float ahead, float aside)
            {
                camera.transform.position = at.position + at.forward * ahead + at.right * aside + Vector3.up * 1.5f;
                camera.transform.LookAt(at.position + Vector3.up * 1f);
            }

            float Strike(EnemyController ghost, string cause)
            {
                float before = ghost.Health.Model.Current;
                ghost.Health.ApplyDamage(new DamageInfo(10f, cause == null ? player.gameObject : null, Vector3.back, ghost.transform.position + Vector3.up * 1.2f, 0.1f) { Cause = cause });
                return before - ghost.Health.Model.Current;
            }

            // Faint, then as it strikes.
            EnemyController wraith = runner.SpawnWraith(middle + Vector3.forward * 3f, 180f);
            motor.Teleport(middle + new Vector3(0f, 0.05f, -4f), Quaternion.identity);
            yield return new WaitForSeconds(0.7f);
            Look(wraith.transform, 2.8f, 0.9f);
            yield return picture("12_Wraith_faint");
            Debug.Log($"DEEPFALL: wraith trial: faint, solid {wraith.IsSolid}: a blade took {Strike(wraith, null):0}, fire {Strike(wraith, "fire"):0}, holy water {Strike(wraith, "holy water"):0}.");

            // An old wound would pass for one of its blows.
            player.GetComponent<Bleeding>().Stop();
            float full = player.Health.Model.Max, solid = 0f, waited = 0f, taken = -1f;
            player.Health.Model.SetCurrent(full);
            bool wound = false, struck = false, stuck = false;
            for (; waited < 14f && !(struck && wraith.State == EnemyState.Chasing); waited += Time.deltaTime)
            {
                solid += wraith.IsSolid ? Time.deltaTime : 0f;
                stuck |= wraith.IsSolid && wraith.InsideWall;
                if (!wound && wraith.ShownAttackPhase == Deepfall.Combat.AttackPhase.Windup && wraith.ShownAttackProgress > 0.6f)
                {
                    wound = true;
                    Look(wraith.transform, 2.3f, 1.6f);
                    yield return picture("12_Wraith_windup");
                }

                if (wound && !struck && wraith.ShownAttackPhase == Deepfall.Combat.AttackPhase.Recovery)
                {
                    struck = true;
                    taken = full - player.Health.Model.Current;
                    float blade = Strike(wraith, null);
                    Vector3 to = player.transform.position - wraith.transform.position;
                    to.y = 0f;
                    Debug.Log($"DEEPFALL: wraith trial: after its lunge it is {to.magnitude:0.0} m off, facing {Vector3.Angle(wraith.transform.forward, to):0} degrees from the player.");
                    Debug.Log($"DEEPFALL: wraith trial: striking, solid {wraith.IsSolid}: a blade took {blade:0}; its own blow took {taken:0}.");
                    Look(wraith.transform, 0.4f, 2.6f);
                    yield return picture("12_Wraith_solid");
                }

                yield return null;
            }

            Debug.Log($"DEEPFALL: wraith trial: struck after {waited:0.0} s, solid for {solid:0.00} s of it, solid in a wall {stuck}.");

            // Left open by a perfect block.
            wraith.OpenAfterPerfectBlock();
            Debug.Log($"DEEPFALL: wraith trial: after a perfect block, solid {wraith.IsSolid}: a blade took {Strike(wraith, null):0}.");

            // On the far side of a wall from its quarry.
            motor.Teleport(middle + new Vector3(width * 0.5f + 3f, 0.05f, 0f), Quaternion.Euler(0f, 270f, 0f));
            player.Health.Model.SetCurrent(full);
            float through = -1f, hit = -1f;
            bool within = false, solidWithin = false;
            for (waited = 0f; waited < 14f && hit < 0f; waited += Time.deltaTime)
            {
                bool inside = wraith.InsideWall;
                within |= inside;
                solidWithin |= inside && wraith.IsSolid;
                if (through < 0f && wraith.transform.position.x > Apart.x + width)
                {
                    through = waited;
                }

                if (player.Health.Model.Current < full - 10f)
                {
                    hit = waited;
                }

                yield return null;
            }

            Debug.Log($"DEEPFALL: wraith trial: behind a wall: was in it {within}, solid in it {solidWithin}, through after {through:0.0} s, struck after {hit:0.0} s.");
            wraith.Health.ApplyDamage(new DamageInfo(9999f, player.gameObject, Vector3.back, wraith.transform.position + Vector3.up, 0f) { Cause = "holy water" });
            yield return new WaitForSeconds(1.5f);
            motor.Teleport(wraith.transform.position - wraith.transform.forward * 3f + Vector3.up * 0.05f, wraith.transform.rotation);
            yield return null;
            camera.transform.position = wraith.transform.position + wraith.transform.forward * 0.7f + Vector3.up * 2.3f;
            camera.transform.LookAt(wraith.transform.position);
            yield return picture("12_Wraith_dead");
            Debug.Log($"DEEPFALL: wraith trial: dead, it can be searched {wraith.GetComponentInChildren<Deepfall.Items.LootContainer>().IsAvailable}.");

            Object.Destroy(wraith.gameObject);
            Object.Destroy(camera.gameObject);
            Object.Destroy(near.gameObject);
            Object.Destroy(far.gameObject);
            player.Health.Model.SetCurrent(full);
            motor.Teleport(home, Quaternion.identity);
            yield return null;
        }
    }
}
