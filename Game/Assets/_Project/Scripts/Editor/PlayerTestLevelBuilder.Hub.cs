using Deepfall.Progression;
using Deepfall.Combat;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Builds the item catalogue and the hub scene: see the Plaza file for how it is laid out.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string HubScenePath = Root + "/Scenes/Hub.unity";
        private const string CataloguePath = Root + "/Data/ItemCatalogue.asset";

        /// <summary>The catalogue lists every item asset; it is rebuilt each time, since it only mirrors the items folder.</summary>
        private static ItemCatalogue LoadOrCreateCatalogue()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>(CataloguePath);
            if (catalogue == null)
            {
                catalogue = ScriptableObject.CreateInstance<ItemCatalogue>();
                AssetDatabase.CreateAsset(catalogue, CataloguePath);
            }

            var items = new System.Collections.Generic.List<ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemsFolder }))
            {
                items.Add(AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            items.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            catalogue.SetItems(items.ToArray());
            EditorUtility.SetDirty(catalogue);
            return catalogue;
        }

        private static void BuildHubScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureLighting();
            GradeScene();

            var m = new LevelMaterials();
            WeaponDefinition club = LoadOrCreateWeapon("Club", ConfigureClub);
            ItemSet items = LoadOrCreateItems(club);
            ItemCatalogue catalogue = LoadOrCreateCatalogue();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            Transform hub = new GameObject("Hub").transform;
            Mottled(m.MerchantGreen);
            Mottled(m.TrainerBlue);
            BuildPlaza(hub, m);

            var controllerObject = new GameObject("HubController");
            controllerObject.transform.SetParent(hub, false);
            var controller = controllerObject.AddComponent<HubController>();
            var hideout = controllerObject.AddComponent<Deepfall.Net.HideoutShare>();
            Assign(hideout, "hub", controller);

            // Round the well: the portals to the north, everything else to the south, all in the gaps between the areas.
            LootContainer stash = PlaceStash(hub, controller, 157.5f, m);
            PlaceHearth(hub, 202.5f, m);
            PlaceBoards(hub, controller, m);
            Portal(hub, controller, hideout, ExpeditionRules.Shallows, -22.5f, m.Healing, new Color(0.5f, 1f, 0.55f), m);
            Portal(hub, controller, hideout, ExpeditionRules.Deep, 22.5f, m.Danger, new Color(1f, 0.35f, 0.25f), m);
            Portal(hub, controller, hideout, ExpeditionRules.Endless, -67.5f, m.Effect, new Color(0.55f, 0.6f, 1f), m);
            Portal(hub, controller, hideout, ExpeditionRules.Abyss, 67.5f, m.Rag, new Color(0.75f, 0.35f, 1f), m);

            // The areas, clockwise from north.
            BuildCraftStations(hub, controller, hideout, items, 0f, 90f, m);
            BuildLibrary(hub, controller, hideout, 45f, m);
            BuildTrophyHall(hub, controller, hideout, 135f, m);
            PlaceTraining(hub, controller, hideout, items, 180f, m);
            Ruined(hub, "Garden", Deepfall.Progression.Area.Garden, 225f, controller, hideout, m);
            PlaceMerchant(hub, controller, hideout, items, 270f, m);
            BuildTraders(hub, controller, hideout, items, 315f, m);

            PlazaDecor(hub, controller, hideout, m);

            Assign(controller, "catalogue", catalogue);
            Assign(controller, "stash", stash);
            PutRuinsAway(hub);

            hub.gameObject.AddComponent<HubLook>();
            foreach (GameObject each in scene.GetRootGameObjects())
            {
                PaintedPlaces.Carve(each, PaintedPlaces.Materials[3], 0);
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -5.2f), Quaternion.identity);
            player.AddComponent<SparringGuard>();

            EditorSceneManager.SaveScene(scene, HubScenePath);
            AddSceneToBuildSettings(HubScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"DEEPFALL: built {HubScenePath}.");
        }

        /// <summary>An area with little more than walls yet.</summary>
        private static void Ruined(Transform hub, string name, Deepfall.Progression.Area area, float bearing, HubController controller, Deepfall.Net.HideoutShare hideout, LevelMaterials m)
        {
            Transform restored = OpenArea(hub, name, area, 1f, controller, hideout, m);
            House(restored, 1f, m.Banner, m);
            SettleArea(restored.parent, 1f, bearing);
        }
    }
}
