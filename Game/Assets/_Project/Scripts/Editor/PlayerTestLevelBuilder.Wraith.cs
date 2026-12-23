using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.EditorTools
{
    /// <summary>The Wraith (0.9.2): an empty shroud with claws, built in code.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string WraithPrefabPath = Root + "/Prefabs/Wraith.prefab";
        private const string WraithMaterialPath = Root + "/Materials/WraithShroud.mat";

        private static void ConfigureWraith(EnemyDefinition d)
        {
            d.displayName = "Wraith";
            d.voice = Deepfall.Audio.EnemyVoice.Wraith;
            d.faction = EnemyFaction.Undead;
            d.undead = true;
            d.ghostly = true;

            d.maxHealth = 70f;
            d.maxPoise = 0.9f;
            d.staggerDuration = 1.6f;
            d.staggerKnockback = 0f;

            d.walkSpeed = 1.2f;
            d.chaseSpeed = 2.7f;
            d.turnSpeed = 200f;
            d.attackTurnSpeed = 70f;

            d.sightRange = 15f;
            d.sightAngle = 110f;
            d.closeAwarenessRange = 4f;
            d.noticeTime = 1.1f;
            d.loseInterestTime = 5f;
            d.leashRange = 22f;

            d.weapon = new SwingShape(new Vector3(0f, -0.3f, 0f), 0f, 0.7f, 0.16f);
            d.idlePose = new WeaponPose(20f, -20f, 0f, 0.4f);
            d.attackCooldown = 1.7f;
            d.attacks = new[]
            {
                new EnemyAttack
                {
                    name = "Grave touch", range = 2.1f, weight = 1f, lungeDistance = 1.1f,
                    attack = new AttackDefinition
                    {
                        damage = 24f, staminaCost = 0f, impact = 0.5f,
                        windup = 1f, active = 0.3f, recovery = 0.7f,
                        moveSpeedMultiplier = 0.35f, hitStop = 0f,
                        startPose = new WeaponPose(15f, -55f, 0f, 0.7f),
                        endPose = new WeaponPose(15f, 50f, 0f, 0.8f),
                    },
                },
            };
        }

        private static Material WraithMaterial()
        {
            var cloth = AssetDatabase.LoadAssetAtPath<Material>(WraithMaterialPath);
            bool made = cloth == null;
            if (made)
            {
                cloth = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "WraithShroud" };
            }

            cloth.SetTexture("_BaseMap", PaintedSurfaces.Materials()[0].GetTexture("_BaseMap"));
            cloth.SetFloat("_Surface", 1f);
            cloth.SetFloat("_Blend", 0f);
            cloth.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            cloth.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            // It hides its own far side, or it would look like a tangle of cloth.
            cloth.SetFloat("_ZWrite", 1f);
            cloth.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            cloth.SetOverrideTag("RenderType", "Transparent");
            cloth.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            cloth.SetColor("_BaseColor", new Color(0.42f, 0.72f, 0.74f, 0.3f));
            cloth.SetFloat("_EnvironmentReflections", 0f);
            cloth.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            cloth.SetFloat("_Smoothness", 0.1f);
            cloth.EnableKeyword("_EMISSION");
            cloth.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            cloth.SetColor("_EmissionColor", new Color(0.05f, 0.27f, 0.28f));
            if (made)
            {
                AssetDatabase.CreateAsset(cloth, WraithMaterialPath);
            }
            else
            {
                EditorUtility.SetDirty(cloth);
            }

            return cloth;
        }

        private static LootTable WraithLoot(ItemSet i) => Also(Loot("Wraith", 1, 2,
            Entry(i.Coins, 4f, 1, 4), Entry(i.Ring, 3f), Entry(i.Candlestick, 3f), Entry(i.Chalice, 2f), Entry(i.Charm, 2f), Entry(i.GraveSalt, 1f), Entry(i.HolyWater, 2f)),
            Entry(i.GraveDust, 6f, 2, 3));

        private static GameObject BuildWraithPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m)
        {
            var root = new GameObject("Wraith");
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.speed = definition.chaseSpeed;
            agent.angularSpeed = 0f;
            // It never walks: it drifts, whatever is in the way.
            agent.enabled = false;

            var hull = root.AddComponent<CapsuleCollider>();
            hull.radius = 0.35f;
            hull.height = 1.8f;
            hull.center = Vector3.up * 1.05f;
            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            Transform body = Group("Body", root.transform);
            Transform shell = Group("Shell", body);
            var controller = root.AddComponent<EnemyController>();
            Assign(controller, "definition", definition);
            Assign(controller, "agent", agent);
            Assign(controller, "health", health);
            Assign(controller, "body", hull);

            Dictionary<string, Mesh> shapes = CreatureShapes.Make();
            foreach (KeyValuePair<string, Mesh> part in OwnMonsters.Parts("Wraith"))
            {
                shapes[part.Key] = part.Value;
            }

            Material painted = PaintedSurfaces.Materials()[0];
            Material cloth = WraithMaterial();
            var clothes = new List<Object>();
            Renderer Shape(string name, Transform parent, string mesh, Vector3 at, Vector3 scale, Quaternion turn, Material material)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(parent, false);
                part.transform.SetLocalPositionAndRotation(at, turn);
                part.transform.localScale = scale;
                part.GetComponent<MeshFilter>().sharedMesh = shapes[mesh];
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (material == cloth)
                {
                    clothes.Add(renderer);
                }

                return renderer;
            }

            Shape("Shroud", shell, "WraithRobe", Vector3.zero, Vector3.one, Quaternion.identity, cloth);
            Transform head = Group("Head", shell);
            head.localPosition = new Vector3(0f, 1.62f, 0.06f);
            Shape("Hood", head, "WraithHood", Vector3.zero, Vector3.one, Quaternion.identity, cloth);
            Shape("Face", head, "WraithFace", new Vector3(0f, -0.02f, 0.04f), Vector3.one, Quaternion.identity, painted);
            var warning = new List<Object>
            {
                Shape("Eye_L", head, "Boil", new Vector3(-0.030f, -0.007f, 0.098f), Vector3.one * 0.026f, Quaternion.identity, m.HollowEyes),
                Shape("Eye_R", head, "Boil", new Vector3(0.030f, -0.007f, 0.098f), Vector3.one * 0.026f, Quaternion.identity, m.HollowEyes),
            };

            Transform Arm(string name, float side)
            {
                Transform arm = Group(name, shell);
                arm.localPosition = new Vector3(0.24f * side, 1.36f, 0.04f);
                Shape("Sleeve", arm, "WraithSleeve", Vector3.zero, Vector3.one, Quaternion.identity, cloth);
                Shape("Claw", arm, "WraithHand", Vector3.zero, new Vector3(side, 1f, 1f), Quaternion.identity, painted);
                return arm;
            }

            Transform left = Arm("Arm_L", -1f), right = Arm("Arm_R", 1f);
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(shell, false);
            glow.transform.localPosition = new Vector3(0f, 1.2f, 0.5f);
            glow.type = LightType.Point;
            glow.range = 5f;
            glow.intensity = 1.4f;
            glow.color = new Color(0.4f, 0.9f, 0.9f);

            Transform eyes = Group("Eyes", body);
            eyes.localPosition = new Vector3(0f, 1.6f, 0.1f);
            Transform weaponPivot = Group("WeaponPivot", eyes);
            Transform hand = Group("Hand", weaponPivot);

            var remains = new Vector3(1f, 0.4f, 1f);
            FinishBeast(root, controller, body, weaponPivot, hand, warning, new List<Object>(), m, WraithPrefabPath, Vector3.up * 0.2f, remains, () =>
            {
                var drops = root.AddComponent<LootContainer>();
                ConfigureContainer(drops, "Wraith", loot, 6, 4);
                Assign(drops, "requireDead", health);
                var wraith = root.AddComponent<Wraith>();
                Assign(wraith, "controller", controller);
                Assign(wraith, "visuals", root.GetComponent<EnemyVisuals>());
                Assign(wraith, "shell", shell);
                Assign(wraith, "leftArm", left);
                Assign(wraith, "rightArm", right);
                Assign(wraith, "cloth", clothes.ToArray());
                Assign(wraith, "glow", glow);
            });
            return AssetDatabase.LoadAssetAtPath<GameObject>(WraithPrefabPath);
        }
    }
}
