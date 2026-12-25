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
    /// Builds the item catalogue and the hub scene: see the Cavern file for how it is laid out.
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

        /// <summary>Rebuilds the hub alone from what is already made, and pictures it: much quicker than every level.</summary>
        public static void HubOnly()
        {
            PaintedPlaces.Begin();
            BuildHubScene();
            HubPictures.Cave();
            HubPictures.Rooms();
            HubPictures.Life();
            MenuPictures.Take();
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
            BuildCavern(hub, m);

            var controllerObject = new GameObject("HubController");
            controllerObject.transform.SetParent(hub, false);
            var controller = controllerObject.AddComponent<HubController>();
            var hideout = controllerObject.AddComponent<Deepfall.Net.HideoutShare>();
            Assign(hideout, "hub", controller);

            // Round the well, clear of the ways to the stairs, the portals and the rooms.
            LootContainer stash = PlaceStash(hub, controller, 214f, m);
            PlaceHearth(hub, controller, 150f, m);
            PlaceBoards(hub, controller, m);
            Portal(hub, controller, hideout, ExpeditionRules.Shallows, -4.95f, m.Healing, new Color(0.5f, 1f, 0.55f), m);
            Portal(hub, controller, hideout, ExpeditionRules.Deep, -1.65f, m.Danger, new Color(1f, 0.35f, 0.25f), m);
            Portal(hub, controller, hideout, ExpeditionRules.Endless, 4.95f, m.Effect, new Color(0.55f, 0.6f, 1f), m);
            Portal(hub, controller, hideout, ExpeditionRules.Abyss, 1.65f, m.Rag, new Color(0.75f, 0.35f, 1f), m);

            // The areas. Cuts says where each stands.
            BuildCraftStations(hub, controller, hideout, items, m);
            BuildLibrary(hub, controller, hideout, m);
            BuildTrophyHall(hub, controller, hideout, m);
            PlaceTraining(hub, controller, hideout, items, m);
            BuildGarden(hub, controller, hideout, m);
            PlaceMerchant(hub, controller, hideout, items, m);
            BuildTraders(hub, controller, hideout, items, m);

            PlazaDecor(hub, controller, hideout, m);
            BuildGate(hub, controller, hideout, m);
            BuildLife(hub, controller, hideout, m);

            Assign(controller, "catalogue", catalogue);
            Assign(controller, "stash", stash);
            PutRuinsAway(hub);

            hub.gameObject.AddComponent<HubLook>();
            foreach (GameObject each in scene.GetRootGameObjects())
            {
                PaintedPlaces.Carve(each, PaintedPlaces.Materials[3], 0);
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -10f), Quaternion.identity);
            player.AddComponent<SparringGuard>();

            EditorSceneManager.SaveScene(scene, HubScenePath);
            AddSceneToBuildSettings(HubScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"DEEPFALL: built {HubScenePath}.");
        }    }
}
