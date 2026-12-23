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
    /// Builds the item catalogue and the greybox hub: a hall between two bays (see BuildBay) with the stash, the merchant and
    /// two expedition gates (Shallow and Deep).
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

            var m = new LevelMaterials();
            WeaponDefinition club = LoadOrCreateWeapon("Club", ConfigureClub);
            ItemSet items = LoadOrCreateItems(club);
            ItemCatalogue catalogue = LoadOrCreateCatalogue();
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            // Room: interior x[-8,8] z[-6,6], 5 m high (the art pack's walls are 5 m).
            Transform hub = new GameObject("Hub").transform;
            var dressing = hub.gameObject.AddComponent<Dressing>();
            Transform structure = Group("Structure", hub);
            GameObject floor = Block("Floor", structure, new Vector3(-8.5f, -0.5f, -6.5f), new Vector3(8.5f, 0f, 6.5f), m.Floor);
            Block("Ceiling", structure, new Vector3(-8.5f, 5f, -6.5f), new Vector3(8.5f, 5.3f, 6.5f), m.Wall);
            GameObject wallS = Block("Wall_S", structure, new Vector3(-8.5f, 0f, -6.5f), new Vector3(8.5f, 5f, -6f), m.Wall);
            GameObject wallN = Block("Wall_N", structure, new Vector3(-8.5f, 0f, 6f), new Vector3(8.5f, 5f, 6.5f), m.Wall);
            DressHubShell(dressing, floor, wallS, wallN);
            BuildBay(dressing, structure, "Smithy", 1f, m);
            BuildBay(dressing, structure, "StillRoom", -1f, m);
            CreatePointLight("Light_S", structure, new Vector3(0f, 3.3f, -2.5f), 12f, 2.5f);
            CreatePointLight("Light_N", structure, new Vector3(0f, 3.3f, 3.5f), 12f, 2f);

            var controllerObject = new GameObject("HubController");
            controllerObject.transform.SetParent(hub, false);
            var controller = controllerObject.AddComponent<HubController>();
            var hideout = controllerObject.AddComponent<Deepfall.Net.HideoutShare>();
            Assign(hideout, "hub", controller);

            // Stash: a large chest against the west wall.
            GameObject stashBox = Block("Stash", hub, new Vector3(-7.9f, 0f, -5.3f), new Vector3(-6.7f, 1f, -2.5f), m.Metal);
            DressStash(dressing, stashBox);
            LootContainer stash = stashBox.AddComponent<LootContainer>();
            ConfigureContainer(stash, "Stash", null, 10, 8, "Open");

            // The general merchant: a counter against the east wall. Buys anything of value, sells supplies and gear.
            GameObject counter = Block("MerchantCounter", hub, new Vector3(6.7f, 0f, 2.2f), new Vector3(7.9f, 0.95f, 4.4f), m.Wood);
            DressCounter(counter);
            LootContainer wares = counter.AddComponent<LootContainer>();
            ConfigureContainer(wares, "Merchant", null, 10, 8, "Trade with");
            var merchant = counter.AddComponent<Merchant>();
            Assign(merchant, "hub", controller);
            Assign(merchant, "counter", wares);
            ConfigureMerchant(merchant, items);
            BuildTraders(hub, controller, hideout, items, m);
            BuildQuestBoard(hub, controller, m);
            BuildHearth(hub, m);
            BuildCraftStations(hub, controller, hideout, items, m);

            // The trainer: a post against the south wall, west of the start. Sells permanent upgrades.
            GameObject post = Block("TrainerPost", hub, new Vector3(-5f, 0f, -5.9f), new Vector3(-3.6f, 1.8f, -5.3f), m.Metal);
            DressBlock(post, "Furniture/WeaponRack_Big", new Vector3(1.16f, 1.4f, 0.73f), 0f);
            var trainer = post.AddComponent<Trainer>();
            Assign(trainer, "hub", controller);
            Assign(trainer, "settings", LoadOrCreateUpgradeSettings(items.Relic));
            Light trainerLight = CreatePointLight("TrainerLight", hub, new Vector3(-4.3f, 2.4f, -4.8f), 4f, 1.5f);
            trainerLight.color = new Color(0.55f, 0.8f, 1f);

            BuildHubNpcs(hub, wares, trainer, m);
            BuildCoopBoard(hub, BuildCoopAvatar(m), m);
            BuildRecordsBoard(hub, controller, m);

            // Expedition gates in the north wall.
            CreateGate(hub, controller, "Shallow", 1, Descent.ExpeditionFloors, -5f, m.Healing, new Color(0.5f, 1f, 0.55f), m);
            CreateGate(hub, controller, "Deep", 3, Descent.ExpeditionFloors, 0f, m.Danger, new Color(1f, 0.35f, 0.25f), m);
            CreateGate(hub, controller, "Endless descent", 1, 0, 5f, m.Effect, new Color(0.55f, 0.6f, 1f), m);

            Assign(controller, "catalogue", catalogue);
            Assign(controller, "stash", stash);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -4f), Quaternion.identity);

            EditorSceneManager.SaveScene(scene, HubScenePath);
            AddSceneToBuildSettings(HubScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"DEEPFALL: built {HubScenePath}.");
        }

        private static void CreateGate(Transform parent, HubController controller, string name, int danger, int floors, float x, Material portalMaterial, Color glow, LevelMaterials m)
        {
            Transform gate = Group($"Gate_{name}", parent);
            Block("Pillar_L", gate, new Vector3(x - 1.5f, 0f, 5.4f), new Vector3(x - 1.1f, 3f, 6f), m.Wall);
            Block("Pillar_R", gate, new Vector3(x + 1.1f, 0f, 5.4f), new Vector3(x + 1.5f, 3f, 6f), m.Wall);
            Block("Lintel", gate, new Vector3(x - 1.5f, 3f, 5.4f), new Vector3(x + 1.5f, 3.4f, 6f), m.Wall);
            GameObject portal = Block("Portal", gate, new Vector3(x - 1.1f, 0f, 5.8f), new Vector3(x + 1.1f, 3f, 6f), portalMaterial);
            portal.AddComponent<ExpeditionGate>().Configure(controller, name, danger, floors);
            Light light = CreatePointLight("Glow", gate, new Vector3(x, 1.5f, 5f), 5f, 2f);
            light.color = glow;
        }
    }
}
