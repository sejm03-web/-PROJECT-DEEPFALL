using System;
using System.Collections;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace Deepfall.Combat
{
    /// <summary>
    /// Testing (part of -deepfallUiShots): makes a run of quick attacks with each kind of weapon, reloads a pistol and a
    /// musket, and looks down while moving, with pictures and a log of what happened (0.6.11).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HandsTrial
    {
        private static Mouse s_mouse;
        private static Keyboard s_keys;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            s_mouse = null;
            s_keys = null;
        }

        public static IEnumerator Run(Func<string, IEnumerator> snap)
        {
            SafeGround.Lifted = true;
            PlayerPresence player = Players.Local;
            ItemCatalogue[] catalogues = Resources.FindObjectsOfTypeAll<ItemCatalogue>();
            if (player == null || catalogues.Length == 0)
            {
                Debug.LogError("DEEPFALL: hands: no player or no items to try.");
                yield break;
            }

            var motor = player.GetComponent<PlayerMotor>();
            var combat = player.GetComponent<PlayerCombat>();
            var firearm = player.GetComponent<PlayerFirearm>();
            var inventory = player.GetComponent<PlayerInventory>();
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, 399.5f, 0f);
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 402f, 9f);
            wall.transform.localScale = new Vector3(60f, 6f, 1f);
            foreach (MeshRenderer stone in Object.FindObjectsByType<MeshRenderer>())
            {
                // Bare primitives have no material in a build: borrow the dungeon's.
                if (stone.name.Contains("Floor") && stone.sharedMaterial != null)
                {
                    floor.GetComponent<Renderer>().sharedMaterial = stone.sharedMaterial;
                    wall.GetComponent<Renderer>().sharedMaterial = stone.sharedMaterial;
                    break;
                }
            }

            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.position = new Vector3(1.5f, 403f, -1f);
            lamp.range = 14f;
            lamp.intensity = 12f;
            Physics.SyncTransforms();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s_mouse = InputSystem.AddDevice<Mouse>();
            s_keys = InputSystem.AddDevice<Keyboard>();
            motor.Teleport(new Vector3(0f, 400.05f, 0f), Quaternion.identity);
            yield return new WaitForSeconds(0.6f);

            if (FilmTrial.Asked != null)
            {
                wall.name = "Film Wall";
                yield return FilmTrial.Run(player, catalogues[0], s_mouse, s_keys);
                yield break;
            }

            foreach (string name in new[] { null, "Dagger", "Cutlass", "Club" })
            {
                inventory.Equipment.Unequip(EquipSlot.Weapon);
                inventory.Equipment.Unequip(EquipSlot.Sidearm);
                if (name != null)
                {
                    inventory.Equipment.Equip(new ItemStack(catalogues[0].Find(name)), EquipSlot.Weapon);
                }

                yield return new WaitForSeconds(0.8f);
                yield return Combo(combat, name ?? "Fists", snap);
                yield return Counter(combat, name ?? "Fists", wall, snap);
            }

            // Attacking on the move, filmed.
            foreach (string name in new[] { "Fists", "Dagger", "Cutlass", "Club" })
            {
                inventory.Equipment.Unequip(EquipSlot.Weapon);
                if (name != "Fists")
                {
                    inventory.Equipment.Equip(new ItemStack(catalogues[0].Find(name)), EquipSlot.Weapon);
                }

                motor.Teleport(new Vector3(8f, 400.05f, -14f), Quaternion.identity);
                yield return new WaitForSeconds(5f);
                yield return Film(motor, combat, name);
            }

            foreach (string name in new[] { "Fists", "Cutlass", "Musket" })
            {
                inventory.Equipment.Unequip(EquipSlot.Weapon);
                if (name != "Fists")
                {
                    inventory.Equipment.Equip(new ItemStack(catalogues[0].Find(name)), EquipSlot.Weapon);
                }

                motor.Teleport(new Vector3(8f, 400.05f, -14f), Quaternion.identity);
                yield return new WaitForSeconds(1f);
                yield return LookFilm(motor, combat, name);
            }

            yield return Pace(motor, combat, "walking", Key.W);
            yield return Pace(motor, combat, "sprinting", Key.W, Key.LeftShift);
            motor.Teleport(new Vector3(0f, 400.05f, 0f), Quaternion.identity);
            ItemDefinition shot = catalogues[0].Find("PowderandShot");
            foreach (string name in new[] { "FlintlockPistol", "Musket" })
            {
                inventory.Equipment.Unequip(EquipSlot.Weapon);
                inventory.Equipment.Equip(new ItemStack(catalogues[0].Find(name)), EquipSlot.Weapon);
                inventory.Backpack.TryAdd(new ItemStack(shot, 4));
                yield return new WaitForSeconds(0.8f);
                yield return Reload(firearm, name, snap);
            }

            yield return Pair(inventory, firearm, catalogues[0], snap);

            // The blows struck so far may have left a wound, and nobody can load a musket while bleeding to death.
            player.GetComponent<Deepfall.Core.Bleeding>().Model.Stop();
            player.GetComponent<Deepfall.Core.Health>().Heal(100f);

            // Again, walking to the left the whole way through.
            motor.Teleport(new Vector3(12f, 400.05f, 0f), Quaternion.identity);
            inventory.Equipment.Unequip(EquipSlot.Sidearm);
            inventory.Equipment.Unequip(EquipSlot.Weapon);
            inventory.Equipment.Equip(new ItemStack(catalogues[0].Find("Musket")), EquipSlot.Weapon);
            inventory.Backpack.TryAdd(new ItemStack(shot, 4));
            yield return new WaitForSeconds(0.4f);
            yield return Reload(firearm, "Musket_left", snap, Key.A);
            motor.Teleport(new Vector3(0f, 400.05f, 0f), Quaternion.identity);

            inventory.Equipment.Unequip(EquipSlot.Weapon);
            inventory.Equipment.Equip(new ItemStack(catalogues[0].Find("Cutlass")), EquipSlot.Weapon);
            for (int i = 0; i < 60 && Mathf.DeltaAngle(0f, motor.ViewPitch) < 62f; i++)
            {
                InputSystem.QueueStateEvent(s_mouse, new MouseState { delta = new Vector2(0f, -30f) });
                yield return null;
            }

            InputSystem.QueueStateEvent(s_mouse, new MouseState());
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"DEEPFALL: hands: looking down {Mathf.DeltaAngle(0f, motor.ViewPitch):0} degrees.");
            yield return snap("hands_down_standing");
            yield return Hold(0.7f, Key.W);
            yield return snap("hands_down_walking");
            yield return Hold(0.6f, Key.W, Key.LeftShift);
            yield return snap("hands_down_sprinting");
            yield return Hold(0.25f, Key.W, Key.LeftShift, Key.LeftCtrl, Key.C);
            yield return snap("hands_down_sliding");
            yield return Hold(0.8f, Key.LeftCtrl, Key.C);
            yield return snap("hands_down_crouching");
            yield return Hold(0.3f);

            InputSystem.RemoveDevice(s_mouse);
            InputSystem.RemoveDevice(s_keys);
            Object.Destroy(floor);
            Object.Destroy(wall);
            Object.Destroy(lamp.gameObject);
        }

        /// <summary>Four clicks in a row, each made as the last blow is ending.</summary>
        private static IEnumerator Combo(PlayerCombat combat, string name, Func<string, IEnumerator> snap)
        {
            string made = string.Empty;
            PlayerFigure body = combat.GetComponentInChildren<OwnBody>().Figure;
            combat.StartCoroutine(Watch(body, combat, name));
            for (int blow = 0; blow < 4; blow++)
            {
                float began = Time.time;
                InputSystem.QueueStateEvent(s_mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(s_mouse, new MouseState());
                while (combat.Phase != AttackPhase.Active && Time.time - began < 2f)
                {
                    yield return null;
                }

                if (combat.Phase != AttackPhase.Active)
                {
                    Debug.LogError($"DEEPFALL: hands: blow {blow + 1} with {name} never came.");
                    yield break;
                }

                made += $" {combat.Swing.kind}";
                yield return new WaitForSeconds(combat.CurrentWeapon.light.active * 0.4f);
                yield return snap($"hands_{name}_{blow + 1}");
                while (combat.IsAttacking && combat.Phase != AttackPhase.Recovery)
                {
                    yield return null;
                }

                yield return new WaitForSeconds(combat.CurrentWeapon.light.recovery * 0.6f);
            }

            Debug.Log($"DEEPFALL: hands: {name} combo:{made}.");
            yield return new WaitForSeconds(1.2f);
        }

        /// <summary>A blow blocked perfectly and answered at once, then one answered too late: only the first may be a counter (0.17.2).</summary>
        private static IEnumerator Counter(PlayerCombat combat, string name, GameObject striker, Func<string, IEnumerator> snap)
        {
            var health = combat.GetComponentInParent<Deepfall.Core.Health>();
            string told = string.Empty;
            void Tell(BlockFault fault) => told += $" {fault}";
            combat.BlockFailed += Tell;
            string made = string.Empty;
            foreach (float wait in new[] { 0.25f, 1.1f })
            {
                float before = health.Model.Current;
                InputSystem.QueueStateEvent(s_mouse, new MouseState().WithButton(MouseButton.Right));
                yield return new WaitForSeconds(0.1f);
                health.ApplyDamage(new Deepfall.Core.DamageInfo(5f, striker, -combat.transform.forward, combat.transform.position + Vector3.up, 0.3f));
                bool ready = combat.CounterReady;
                yield return new WaitForSeconds(wait);
                if (wait < 0.5f)
                {
                    yield return snap($"hands_{name}_ready");
                }

                // Block is let go of as attack is pressed, or a late blow would still be a guard.
                InputSystem.QueueStateEvent(s_mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(s_mouse, new MouseState());
                float until = Time.time + 1f;
                while (combat.Phase != AttackPhase.Active && Time.time < until)
                {
                    yield return null;
                }

                made += $" after {wait:0.00} s: ready {ready}, {(combat.IsAttacking ? combat.Swing.kind.ToString() : "nothing")}, counter {combat.IsCounter}, hurt {before - health.Model.Current:0};";
                if (combat.IsCounter != wait < CounterRules.Window)
                {
                    Debug.LogError($"DEEPFALL: hands: {name} counter after {wait:0.00} s was {combat.IsCounter}.");
                }

                yield return new WaitForSeconds(1.5f);
            }

            // Guard down: the blow lands, and a guard raised just after it is too late.
            health.ApplyDamage(new Deepfall.Core.DamageInfo(1f, striker, -combat.transform.forward, combat.transform.position + Vector3.up, 0.1f));
            yield return null;
            InputSystem.QueueStateEvent(s_mouse, new MouseState().WithButton(MouseButton.Right));
            yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(s_mouse, new MouseState());
            combat.BlockFailed -= Tell;
            health.Heal(100f);
            Debug.Log($"DEEPFALL: hands: {name}{made} told:{told}.");
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>Counts how often the free hand swings against the footsteps: one swing should take two steps.</summary>
        private static IEnumerator Pace(PlayerMotor motor, PlayerCombat combat, string how, params Key[] held)
        {
            var inventory = combat.GetComponent<PlayerInventory>();
            inventory.Equipment.Unequip(EquipSlot.Weapon);
            inventory.Equipment.Equip(new ItemStack(Resources.FindObjectsOfTypeAll<ItemCatalogue>()[0].Find("Cutlass")), EquipSlot.Weapon);
            motor.Teleport(new Vector3(8f, 400.05f, -26f), Quaternion.identity);
            yield return new WaitForSeconds(4f);
            PlayerFigure body = combat.GetComponentInChildren<OwnBody>().Figure;
            Transform eye = combat.GetComponentInChildren<Camera>().transform;
            var steps = combat.GetComponentInChildren<Deepfall.Audio.PlayerSounds>();
            yield return Hold(0.8f, held);
            float began = Time.time;
            float first = steps.StepPhase;
            float turn = 0f;
            float last = eye.InverseTransformPoint(body.LeftHand).z;
            float furthest = last;
            int turns = 0;
            while (Time.time - began < 3f)
            {
                yield return new WaitForEndOfFrame();
                float at = eye.InverseTransformPoint(body.LeftHand).z;
                float way = Mathf.Sign(at - furthest);
                if (turn == 0f || way == turn)
                {
                    turn = way;
                    furthest = at;
                }
                else if (Mathf.Abs(at - furthest) > 0.012f)
                {
                    turn = -turn;
                    furthest = at;
                    turns++;
                }
            }

            Debug.Log($"DEEPFALL: hands: {how} on the move: {turns / 6f:0.0} swings and {(steps.StepPhase - first) / 3f:0.0} footsteps a second.");
            yield return Hold(0.3f);
        }

        /// <summary>
        /// Walks left, right and ahead, then sprints, attacking all the while, and lays the frames out on one picture. Also
        /// tells how the left hand turned: at rest it should hardly turn, and never spin.
        /// </summary>
        private static IEnumerator Film(PlayerMotor motor, PlayerCombat combat, string name)
        {
            const int wide = 384;
            const int high = 216;
            const int columns = 8;
            const int rows = 8;
            const int every = 3;
            var page = new Texture2D(wide * columns, high * rows, TextureFormat.RGB24, false);
            var small = new RenderTexture(wide, high, 0);
            PlayerFigure body = combat.GetComponentInChildren<OwnBody>().Figure;
            Transform eye = combat.GetComponentInChildren<Camera>().transform;
            float quickest = 0f;
            float still = 0f;
            float total = 0f;
            Quaternion last = Quaternion.identity;
            Vector3 lastAt = Vector3.zero;
            Time.captureDeltaTime = 1f / 45f;
            var ways = new[] { new[] { Key.A }, new[] { Key.D }, new[] { Key.W }, new[] { Key.W, Key.LeftShift } };
            for (int frame = 0; frame < columns * rows * every; frame++)
            {
                InputSystem.QueueStateEvent(s_keys, new KeyboardState(ways[frame * ways.Length / (columns * rows * every)]));
                // Two frames down in every fourteen: clicks that carry a combo on. The sprint starts without any.
                bool sprint = frame >= columns * rows * every * 3 / 4;
                bool click = frame % 14 < 2 && (!sprint || frame > columns * rows * every * 7 / 8);
                InputSystem.QueueStateEvent(s_mouse, click ? new MouseState().WithButton(MouseButton.Left) : new MouseState());
                yield return new WaitForEndOfFrame();
                body.OwnLeftArm(out Quaternion hand, out _);
                hand = Quaternion.Inverse(eye.rotation) * hand;
                Vector3 at = eye.InverseTransformPoint(body.LeftHand);
                if (frame > 5)
                {
                    float turned = Quaternion.Angle(last, hand);
                    quickest = Mathf.Max(quickest, turned * 45f);
                    total += turned;
                    still += Vector3.Distance(at, lastAt) < 0.0015f ? 1f : 0f;
                }

                last = hand;
                lastAt = at;
                if (frame % every == 0)
                {
                    Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                    Graphics.Blit(shot, small);
                    Object.Destroy(shot);
                    RenderTexture.active = small;
                    int tile = frame / every;
                    page.ReadPixels(new Rect(0, 0, wide, high), tile % columns * wide, (rows - 1 - tile / columns) * high);
                    RenderTexture.active = null;
                }
            }

            Time.captureDeltaTime = 0f;
            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
            InputSystem.QueueStateEvent(s_mouse, new MouseState());
            page.Apply();
            string folder = System.IO.Path.Combine(Application.dataPath, "..", "UiShots");
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"film_{name}.png"), page.EncodeToPNG());
            Object.Destroy(page);
            Object.Destroy(small);
            Debug.Log($"DEEPFALL: hands: {name} on the move: left hand turned {total:0} degrees in all, at most {quickest:0} a second, and hung still for {still / (columns * rows * every - 6) * 100f:0}% of frames.");
        }

        /// <summary>Looks down to the feet and up again, standing and then walking, and tells how far the arms turned in view (0.10.4).</summary>
        private static IEnumerator LookFilm(PlayerMotor motor, PlayerCombat combat, string name)
        {
            const int wide = 480;
            const int high = 270;
            const int columns = 6;
            const int rows = 4;
            const int every = 6;
            const int frames = columns * rows * every;
            var page = new Texture2D(wide * columns, high * rows, TextureFormat.RGB24, false);
            var small = new RenderTexture(wide, high, 0);
            PlayerFigure body = combat.GetComponentInChildren<OwnBody>().Figure;
            Transform eye = combat.GetComponentInChildren<Camera>().transform;
            Quaternion lastR = Quaternion.identity;
            Quaternion lastL = Quaternion.identity;
            float quickest = 0f;
            float lowest = 0f;
            Time.captureDeltaTime = 1f / 45f;
            for (int frame = 0; frame < frames; frame++)
            {
                bool walking = frame >= frames / 2;
                InputSystem.QueueStateEvent(s_keys, walking ? new KeyboardState(Key.W) : new KeyboardState());
                bool down = frame % (frames / 2) < frames / 4;
                InputSystem.QueueStateEvent(s_mouse, new MouseState { delta = new Vector2(0f, down ? -32f : 32f) });
                yield return new WaitForEndOfFrame();
                Quaternion turn = Quaternion.Inverse(eye.rotation);
                body.OwnRightArm(out _, out Quaternion right);
                body.OwnLeftArm(out _, out Quaternion left);
                (right, left) = (turn * right, turn * left);
                if (frame > 3)
                {
                    quickest = Mathf.Max(quickest, Mathf.Max(Quaternion.Angle(lastR, right), Quaternion.Angle(lastL, left)) * 45f);
                }

                (lastR, lastL) = (right, left);
                lowest = Mathf.Max(lowest, Mathf.DeltaAngle(0f, motor.ViewPitch));
                if (frame % every == 0)
                {
                    Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                    Graphics.Blit(shot, small);
                    Object.Destroy(shot);
                    RenderTexture.active = small;
                    int tile = frame / every;
                    page.ReadPixels(new Rect(0, 0, wide, high), tile % columns * wide, (rows - 1 - tile / columns) * high);
                    RenderTexture.active = null;
                }
            }

            Time.captureDeltaTime = 0f;
            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
            InputSystem.QueueStateEvent(s_mouse, new MouseState());
            page.Apply();
            string folder = System.IO.Path.Combine(Application.dataPath, "..", "UiShots");
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"look_{name}.png"), page.EncodeToPNG());
            Object.Destroy(page);
            Object.Destroy(small);
            Debug.Log($"DEEPFALL: hands: looking down to {lowest:0} and back with {name}: forearms turned at most {quickest:0} degrees a second in view.");
        }

        /// <summary>The quickest the hand and forearm turn during a combo: a wrist that flips over shows as a huge figure.</summary>
        private static IEnumerator Watch(PlayerFigure body, PlayerCombat combat, string name)
        {
            float hand = 0f;
            float forearm = 0f;
            int frames = 0;
            int told = 0;
            WeaponViewmodel view = combat.GetComponentInChildren<WeaponViewmodel>(true);
            Vector3 lastThumb = Vector3.forward;
            Vector3 lastAlong = Vector3.up;
            Vector3 lastPlace = Vector3.zero;
            body.OwnRightArm(out Quaternion lastHand, out Quaternion lastForearm);
            float until = Time.time + 0.5f;
            while (Time.time < until)
            {
                yield return new WaitForEndOfFrame();
                if (combat.IsAttacking)
                {
                    until = Time.time + 0.5f;
                }

                body.OwnRightArm(out Quaternion nextHand, out Quaternion nextForearm);
                view.Hands(out HandHold hold, out _);
                Vector3 thumb = hold.Thumb.normalized;
                Vector3 along = hold.Along.normalized;
                float turned = Quaternion.Angle(lastHand, nextHand);
                float swung = Mathf.Max(turned, Quaternion.Angle(lastForearm, nextForearm));
                if (swung > 3f && swung / Time.deltaTime > 2500f && told < 6)
                {
                    told++;
                    Debug.Log($"DEEPFALL: hands: quick turn, {name} {combat.Swing.kind} {combat.Phase} dt {Time.deltaTime * 1000f:0.0}ms hand {turned:0.0} forearm {Quaternion.Angle(lastForearm, nextForearm):0.0} haft {Vector3.Angle(lastThumb, thumb):0.0} edge {Vector3.Angle(lastAlong, along):0.0} moved {Vector3.Distance(lastPlace, hold.Place) * 100f:0.0}cm scale {Time.timeScale:0.00}");
                }

                lastThumb = thumb;
                lastAlong = along;
                lastPlace = hold.Place;
                hand = Mathf.Max(hand, Quaternion.Angle(lastHand, nextHand) / Time.deltaTime);
                forearm = Mathf.Max(forearm, Quaternion.Angle(lastForearm, nextForearm) / Time.deltaTime);
                lastHand = nextHand;
                lastForearm = nextForearm;
                frames++;
            }

            Debug.Log($"DEEPFALL: hands: {name} turned at most {hand:0} (hand) and {forearm:0} (forearm) degrees a second over {frames} frames.");
        }

        private static IEnumerator Reload(PlayerFirearm firearm, string name, Func<string, IEnumerator> snap, params Key[] moving)
        {
            float began = Time.time;
            var held = new Key[moving.Length + 1];
            moving.CopyTo(held, 1);
            held[0] = Key.R;
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(held));
            int stage = -1;
            while (!firearm.IsLoaded && Time.time - began < 40f)
            {
                yield return null;
                if (firearm.IsReloading && firearm.Reload.Stage != stage && firearm.ReloadProgress > 0.45f)
                {
                    stage = firearm.Reload.Stage;
                    yield return snap($"hands_{name}_reload_{stage + 1}_{firearm.ReloadStep}");
                }
            }

            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
            Debug.Log($"DEEPFALL: hands: {name} loaded {firearm.IsLoaded} in {Time.time - began:0.0}s, {stage + 1} steps.");
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>A pistol in each hand (0.8.13): each button fires its own, one reload does both, and Q puts one away.</summary>
        private static IEnumerator Pair(PlayerInventory inventory, PlayerFirearm firearm, ItemCatalogue catalogue, Func<string, IEnumerator> snap)
        {
            inventory.Equipment.Unequip(EquipSlot.Weapon);
            inventory.Equipment.Equip(new ItemStack(catalogue.Find("FlintlockPistol")) { Loaded = true }, EquipSlot.Weapon);
            inventory.Equipment.Equip(new ItemStack(catalogue.Find("FlintlockPistol")) { Loaded = true }, EquipSlot.Sidearm);
            inventory.Backpack.TryAdd(new ItemStack(catalogue.Find("PowderandShot"), 6));
            yield return new WaitForSeconds(1f);
            yield return snap("hands_Pair_ready");
            string told = $"held as a pair {firearm.Paired}, loaded {firearm.RoundsIn(true)} and {firearm.RoundsIn(false)}";
            foreach (bool left in new[] { true, false })
            {
                InputSystem.QueueStateEvent(s_mouse, new MouseState().WithButton(left ? MouseButton.Left : MouseButton.Right));
                yield return new WaitForSeconds(0.17f);
                InputSystem.QueueStateEvent(s_mouse, new MouseState());
                yield return snap(left ? "hands_Pair_fire_left" : "hands_Pair_fire_right");
                told += $"; after the {(left ? "left" : "right")} button {firearm.RoundsIn(true)} and {firearm.RoundsIn(false)}";
                yield return new WaitForSeconds(0.6f);
            }

            float began = Time.time;
            int stage = -1;
            bool second = false;
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.R));
            while (!firearm.IsLoaded && Time.time - began < 60f)
            {
                yield return null;
                if (firearm.LoadingLeft != second)
                {
                    second = firearm.LoadingLeft;
                    stage = -1;
                    told += $"; first loaded in {Time.time - began:0.0}s";
                }

                if (firearm.IsReloading && firearm.Reload.Stage != stage && firearm.ReloadProgress > 0.45f)
                {
                    stage = firearm.Reload.Stage;
                    yield return snap($"hands_Pair_reload_{(second ? "left" : "right")}_{stage + 1}");
                }
            }

            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
            told += $"; both loaded {firearm.IsLoaded} in {Time.time - began:0.0}s";

            // A blow part way through the second leaves the first loaded.
            foreach (EquipSlot slot in new[] { EquipSlot.Weapon, EquipSlot.Sidearm })
            {
                inventory.Equipment.Get(slot).Loaded = false;
            }

            inventory.Backpack.TryAdd(new ItemStack(catalogue.Find("PowderandShot"), 4));
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.R));
            began = Time.time;
            while (!(firearm.LoadingLeft && firearm.Reload.Stage >= 1) && Time.time - began < 30f)
            {
                yield return null;
            }

            inventory.GetComponent<Health>().ApplyDamage(new DamageInfo(1f, null, Vector3.back, inventory.transform.position + Vector3.up, 0f));
            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
            yield return null;
            yield return null;
            told += $"; struck during the second: loaded {firearm.RoundsIn(true)} and {firearm.RoundsIn(false)}, reloading {firearm.IsReloading}, stage {firearm.Reload.Stage} kept";
            yield return Hold(0.1f, Key.Q);
            yield return Hold(1f);
            told += $"; after Q a pair {firearm.Paired}";
            yield return snap("hands_Pair_one");
            Debug.Log("DEEPFALL: hands: two pistols: " + told + ".");
        }

        private static IEnumerator Hold(float seconds, params Key[] held)
        {
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(held));
            yield return new WaitForSeconds(seconds);
        }
    }
}
