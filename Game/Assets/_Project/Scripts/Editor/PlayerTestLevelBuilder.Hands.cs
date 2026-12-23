using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Player;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The first-person hands and body (0.6.11): swing combos, reload steps, loading tools and the player's own figure.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>What the hands do in each reload step, by the step's name.</summary>
        private static Dictionary<string, ReloadAction> ReloadActions => new Dictionary<string, ReloadAction>
        {
            ["Half-cocking"] = ReloadAction.Cock,
            ["Half-cocking both locks"] = ReloadAction.Cock,
            ["Priming the pan"] = ReloadAction.Prime,
            ["Pouring powder"] = ReloadAction.Powder,
            ["Pouring powder twice"] = ReloadAction.Powder,
            ["Ramming the ball"] = ReloadAction.Ram,
            ["Ramming the shot"] = ReloadAction.Ram,
            ["Ramming both balls"] = ReloadAction.Ram,
            ["Returning the rod"] = ReloadAction.ReturnRod,
            ["Pouring and ramming"] = ReloadAction.PowderAndRam,
            ["Priming and cocking"] = ReloadAction.PrimeAndCock,
        };

        /// <summary>
        /// Gives every melee weapon its run of quick attacks, and every reload step its movements. A combo already on a
        /// weapon is left alone, so it can be tuned; clear it to have it made again.
        /// </summary>
        private static void AssignHandMotions()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { Root + "/Data/Weapons" }))
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (ReloadStage stage in weapon.firearm.reloadStages)
                {
                    if (!ReloadActions.TryGetValue(stage.name, out ReloadAction action))
                    {
                        Debug.LogError($"DEEPFALL: no hand movements for the reload step \"{stage.name}\" of {weapon.displayName}.");
                        continue;
                    }

                    if (stage.action != action)
                    {
                        stage.action = action;
                        EditorUtility.SetDirty(weapon);
                    }
                }

                if (!weapon.isFirearm && weapon.lightCombo.Length == 0)
                {
                    weapon.lightCombo = Combo(weapon);
                    EditorUtility.SetDirty(weapon);
                }
            }
        }

        /// <summary>Three quick attacks, each starting about where the last ended. The first is the weapon's own.</summary>
        private static SwingPath[] Combo(WeaponDefinition w)
        {
            var first = new SwingPath(SwingKind.Usual, w.light.startPose, w.light.endPose);
            float grip = w.idlePose.supportHand;
            switch (w.visual)
            {
                case WeaponVisual.Fists:
                    return new[]
                    {
                        first,
                        new SwingPath(SwingKind.OffHand, WeaponDefinition.Mirror(w.light.startPose, w.pivotOffset), WeaponDefinition.Mirror(w.light.endPose, w.pivotOffset)),
                        new SwingPath(SwingKind.FromRight, new WeaponPose(50f, 4f, -30f, 0.3f), new WeaponPose(-28f, 0f, -30f, 0.54f)),
                    };
                case WeaponVisual.Dagger:
                    return new[]
                    {
                        first,
                        new SwingPath(SwingKind.FromRight, new WeaponPose(62f, -18f, -90f, 0.36f, new Vector3(0.02f, 0.14f, 0f), 0f), new WeaponPose(-55f, 14f, -90f, 0.48f, new Vector3(-0.05f, 0.12f, 0.05f), 0f)),
                        new SwingPath(SwingKind.FromLeft, new WeaponPose(-58f, 12f, 90f, 0.36f, new Vector3(-0.1f, 0.14f, 0.02f), 0f), new WeaponPose(55f, -15f, 90f, 0.48f, new Vector3(0.02f, 0.14f, 0.05f), 0f)),
                    };
                default:
                    return new[]
                    {
                        first,
                        new SwingPath(SwingKind.FromLeft, new WeaponPose(-72f, 15f, 90f, 0.24f, new Vector3(-0.08f, 0.14f, 0.03f), grip), new WeaponPose(66f, -18f, 90f, 0.3f, new Vector3(0.06f, 0.14f, 0.05f), grip)),
                        new SwingPath(SwingKind.Down, new WeaponPose(32f, -64f, -28f, 0.2f, new Vector3(0.04f, 0.27f, -0.03f), grip), new WeaponPose(-28f, 36f, -28f, 0.3f, new Vector3(-0.05f, 0.08f, 0.1f), grip)),
                    };
            }
        }

        /// <summary>The powder flask, ramrod and ball, shown in the loading hand.</summary>
        private static void BuildLoadingTools(Transform view, WeaponViewmodel viewmodel, LevelMaterials m)
        {
            Transform flask = new GameObject("PowderFlask").transform;
            flask.SetParent(view, false);
            Round("Body", flask, new Vector3(0f, -0.015f, 0f), new Vector3(0.062f, 0.06f, 0.05f), m.Wood);
            Round("Collar", flask, new Vector3(0f, 0.05f, 0f), new Vector3(0.036f, 0.008f, 0.036f), m.Metal);
            Round("Nozzle", flask, new Vector3(0f, 0.075f, 0f), new Vector3(0.016f, 0.022f, 0.016f), m.Metal);

            Transform rod = new GameObject("Ramrod").transform;
            rod.SetParent(view, false);
            Transform shaft = Round("Shaft", rod, new Vector3(0f, 0f, 0.5f), new Vector3(0.011f, 0.5f, 0.011f), m.Wood);
            shaft.localRotation = Quaternion.Euler(90f, 0f, 0f);

            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(view, false);
            ball.transform.localScale = Vector3.one * 0.022f;
            Quiet(ball, m.Metal);

            foreach (Transform tool in new[] { flask, rod, ball.transform })
            {
                tool.gameObject.SetActive(false);
            }

            Assign(viewmodel, "flask", flask);
            Assign(viewmodel, "ramrod", rod);
            Assign(viewmodel, "ball", ball.transform);
        }

        private static Transform Round(string name, Transform parent, Vector3 at, Vector3 size, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
            Quiet(part, material);
            return part.transform;
        }

        private static void Quiet(GameObject part, Material material)
        {
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>The player's own arms, chest, legs and feet.</summary>
        private static void BuildOwnBody(GameObject player, PlayerMotor motor, WeaponViewmodel held, LevelMaterials m)
        {
            var own = new GameObject("OwnBody");
            PlayerFigure figure = BuildFigure(own, m, false);
            own.transform.SetParent(player.transform, false);
            var body = own.AddComponent<OwnBody>();
            Assign(body, "figure", figure);
            Assign(body, "motor", motor);
            Assign(body, "held", held);
        }
    }
}
