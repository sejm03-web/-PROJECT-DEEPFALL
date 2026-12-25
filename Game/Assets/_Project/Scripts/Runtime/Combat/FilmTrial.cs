using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Deepfall.Combat
{
    /// <summary>
    /// Testing: films one action at a time at a steady 60 frames a second, through the player's own eyes and beside it as a
    /// friend sees it. Tools/film.ps1 runs it and makes the videos. With -deepfallPart hands:
    /// -deepfallFilm cutlass_combo,potion (or all), -deepfallFilmTo folder, -deepfallFilmRate 60. With
    /// -deepfallFilmWear SteelCuirass,PlatedGauntlets it is done in armour, with -deepfallFilmWho 2
    /// by the third character, and with
    /// -deepfallFilmFrom Game/ArtSource it films the movement worked out there, before any of it is baked into a build.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FilmTrial
    {
        private const int EyesWide = 1280;
        private const int High = 720;
        private const int FriendWide = 560;

        private static CoopAvatar s_pattern;
        private static Mouse s_mouse;
        private static Keyboard s_keys;
        private static bool s_rolling;

        private static ItemCatalogue s_items;
        private static PlayerInventory s_bag;
        private static PlayerCombat s_combat;
        private static PlayerFirearm s_gun;
        private static PlayerMotor s_motor;
        private static Health s_health;

        /// <summary>What to film, or null.</summary>
        public static string Asked => Argument("-deepfallFilm");

        /// <summary>The figure friends are made from is only at hand in the hub, so it is kept from there.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Keep()
        {
            if (Asked == null)
            {
                return;
            }

            foreach (CoopAvatar each in Resources.FindObjectsOfTypeAll<CoopAvatar>())
            {
                s_pattern = each;
            }
        }

        private static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        private static IEnumerable<(string Name, Func<IEnumerator> Set, Func<IEnumerator> Do)> Actions()
        {
            foreach ((string name, string item) in new[] { ("fists", null), ("dagger", "Dagger"), ("cutlass", "Cutlass"), ("club", "Club"), ("hammer", "WarHammer") })
            {
                Func<IEnumerator> hold = () => Hold(item);
                yield return (name + "_combo", hold, Combo);
                yield return (name + "_heavy", hold, Heavy);
                yield return (name + "_counter", hold, Counter);
                yield return (name + "_block", hold, Block);
                yield return (name + "_cut_short", hold, CutShort);
                yield return (name + "_draw", () => Hold(item, "FlintlockPistol"), Swap);
            }

            foreach ((string name, string item) in new[] { ("pistol", "FlintlockPistol"), ("quick_pistol", "Quick-loadingPistol"), ("double_pistol", "Double-barrelPistol"), ("musket", "Musket"), ("blunderbuss", "Blunderbuss") })
            {
                Func<IEnumerator> hold = () => Hold(item);
                yield return (name + "_shot", hold, Shot);
                yield return (name + "_reload", hold, Reload);
                yield return (name + "_draw", () => Hold(item, "Cutlass"), Swap);
                yield return (name + "_cut_short", () => Hold(item, "Cutlass"), LoadingCutShort);
            }

            yield return ("pair_reload", () => Hold("FlintlockPistol", "FlintlockPistol"), PairReload);
            foreach ((string name, string item) in new[] { ("firebomb", "Firebomb"), ("grenade", "PowderGrenade"), ("rock", "Rock"), ("javelin", "Javelin"), ("axe", "ThrowingAxe"), ("knife", "ThrowingKnife") })
            {
                yield return ("throw_" + name, () => Hold("Cutlass", null, item), Throw);
            }

            foreach ((string name, string item) in new[] { ("potion", "HealthPotion"), ("bandage", "Bandage"), ("whetstone", "Whetstone"), ("patches", "ArmourPatches") })
            {
                yield return (name, () => Hold("Cutlass"), () => Use(item));
            }

            yield return ("strong_potion", () => Hold("Musket"), () => Use("StrongPotion"));
            yield return ("cloth", () => Hold("Cutlass"), () => Use("Cloth"));
            // The same with other weapons in the other hand.
            foreach (string held in new[] { "Dagger", "FlintlockPistol", "WarHammer", "Musket", null })
            {
                string with = held ?? "Fists";
                yield return ("bandage_" + with, () => Hold(held), () => Use("Bandage"));
                yield return ("potion_" + with, () => Hold(held), () => Use("HealthPotion"));
            }

            yield return ("heal_cut_short", () => Hold("Cutlass"), HealCutShort);
            yield return ("standing", () => Hold("Cutlass"), () => Wait(6f));
            yield return ("walking", () => Hold("Cutlass"), Walk);
        }

        public static IEnumerator Run(PlayerPresence player, ItemCatalogue items, Mouse mouse, Keyboard keys)
        {
            s_items = items;
            s_mouse = mouse;
            s_keys = keys;
            s_motor = player.GetComponent<PlayerMotor>();
            s_combat = player.GetComponent<PlayerCombat>();
            s_gun = player.GetComponent<PlayerFirearm>();
            s_bag = player.GetComponent<PlayerInventory>();
            s_health = player.GetComponent<Health>();

            string tried = Argument("-deepfallFilmFrom");
            if (tried != null)
            {
                foreach ((string file, WeaponVisual weapon) in new[] { ("Cutlass", WeaponVisual.Cutlass), ("Dagger", WeaponVisual.Dagger), ("Club", WeaponVisual.Club), ("WarHammer", WeaponVisual.Hammer), ("Fists", WeaponVisual.Fists) })
                {
                    BlowBook.Try(File.ReadAllLines(Path.Combine(tried, "Blows/" + file + ".txt")), weapon);
                }

                var moves = ScriptableObject.CreateInstance<MoveBook>();
                JsonUtility.FromJsonOverwrite(File.ReadAllText(Path.Combine(tried, "Moves/moves.json")), moves);
                MoveBook.Try(moves);
            }

            string folder = Argument("-deepfallFilmTo") ?? Path.Combine(Application.dataPath, "..", "Film");
            float rate = float.TryParse(Argument("-deepfallFilmRate"), out float asked) ? asked : 60f;
            string wanted = Asked;
            string[] names = wanted.Split(',');
            foreach (string worn in (Argument("-deepfallFilmWear") ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                ItemDefinition piece = items.Find(worn);
                s_bag.Equipment.Equip(new ItemStack(piece), piece.equipSlot);
            }


            int.TryParse(Argument("-deepfallFilmWho"), out int who);
            s_bag.Character = who;
            Camera friendEye = FriendEye(player, out PlayerFigure friend, out FigureReader reader, out GameObject lamp);
            Time.captureDeltaTime = 1f / rate;
            foreach ((string name, Func<IEnumerator> set, Func<IEnumerator> act) in Actions())
            {
                if (wanted != "all" && !Array.Exists(names, n => name == n || (n.EndsWith("*") && name.StartsWith(n.TrimEnd('*')))))
                {
                    continue;
                }

                Release();
                s_motor.Teleport(new Vector3(0f, 400.05f, 0f), Quaternion.identity);
                yield return set();
                string to = Path.Combine(folder, name);
                if (Directory.Exists(to))
                {
                    Directory.Delete(to, true);
                }

                Directory.CreateDirectory(to);
                s_rolling = true;
                Coroutine film = s_combat.StartCoroutine(Film(to, friendEye, friend, reader));
                yield return Wait(0.2f);
                yield return act();
                Release();
                yield return Wait(0.3f);
                s_rolling = false;
                yield return film;
                Debug.Log($"DEEPFALL: film: {name} done.");
            }

            Time.captureDeltaTime = 0f;
            reader.Release();
            if (friend != null)
            {
                Object.Destroy(friend.gameObject);
            }

            Object.Destroy(friendEye.gameObject);
            Object.Destroy(lamp);
        }

        /// <summary>A friend's figure doing what the player does, off to one side, with a camera and a lamp of its own.</summary>
        private static Camera FriendEye(PlayerPresence player, out PlayerFigure friend, out FigureReader reader, out GameObject lamp)
        {
            var at = new Vector3(-14f, 400f, 0f);
            reader = new FigureReader(player.gameObject);
            friend = null;
            if (s_pattern != null && s_pattern.Figure != null)
            {
                friend = Object.Instantiate(s_pattern.Figure, at, Quaternion.identity);
                friend.gameObject.SetActive(true);
                friend.Bind(PlayerFigure.Person);
                friend.Colour(new Color(0.45f, 0.12f, 0.1f), CoopAvatar.OwnFace(s_bag.Character));
            }
            else
            {
                Debug.LogWarning("DEEPFALL: film: no friend's figure to be had.");
            }

            lamp = new GameObject("Friend Lamp");
            lamp.transform.position = at + new Vector3(1.6f, 2.8f, 2f);
            var light = lamp.AddComponent<Light>();
            light.range = 12f;
            light.intensity = 10f;

            var eye = new GameObject("Friend Eye").AddComponent<Camera>();
            eye.transform.position = at + new Vector3(1.15f, 1.55f, 2.5f);
            eye.transform.LookAt(at + new Vector3(0f, 1.12f, 0.15f));
            eye.fieldOfView = 46f;
            // -deepfallFilmFriend 40,1.7 looks at the friend from so many degrees round to their left, and so many metres off.
            string[] from = (Argument("-deepfallFilmFriend") ?? string.Empty).Split(',');
            if (from.Length == 2 && float.TryParse(from[0], out float round) && float.TryParse(from[1], out float off))
            {
                eye.transform.position = at + new Vector3(0f, 1.5f, 0f) + Quaternion.Euler(0f, -round, 0f) * Vector3.forward * off;
                eye.transform.LookAt(at + new Vector3(0f, 1.25f, 0.08f));
                lamp.transform.position = at + new Vector3(0f, 2.8f, 0f) + Quaternion.Euler(0f, 25f - round, 0f) * Vector3.forward * 2.2f;
            }

            eye.nearClipPlane = 0.05f;
            eye.targetTexture = new RenderTexture(FriendWide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Camera own = player.GetComponentInChildren<Camera>();
            if (own != null)
            {
                eye.backgroundColor = own.backgroundColor;
                eye.clearFlags = own.clearFlags;
                eye.GetUniversalAdditionalCameraData().renderPostProcessing = own.GetUniversalAdditionalCameraData().renderPostProcessing;
            }

            return eye;
        }

        private static IEnumerator Film(string folder, Camera friendEye, PlayerFigure friend, FigureReader reader)
        {
            var page = new Texture2D(EyesWide + FriendWide, High, TextureFormat.RGB24, false);
            var eyes = new RenderTexture(EyesWide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            FigureGear worn = default;
            bool dressed = false;
            OwnBody ownBody = Object.FindAnyObjectByType<OwnBody>();
            PlayerFigure own = ownBody != null ? ownBody.GetComponentInChildren<PlayerFigure>() : null;
            var joints = new System.Text.StringBuilder("frame,step,progress,lx,ly,lt,rx,ry,rt,px,py,pz,turn,forearm,missed,fx,fy,ft,fpx,fpy,fpz\n");
            Quaternion lastHand = Quaternion.identity, lastArm = Quaternion.identity;
            for (int frame = 0; s_rolling; frame++)
            {
                if (friend != null)
                {
                    FigureGear gear = reader.Gear();
                    if (!dressed || !gear.Equals(worn))
                    {
                        dressed = true;
                        worn = gear;
                        friend.Wear(gear);
                    }

                    friend.Signal(reader.Read(Time.deltaTime), Mathf.DeltaAngle(0f, s_motor.ViewPitch), false, false);
                }

                yield return new WaitForEndOfFrame();
                if (own != null)
                {
                    own.Wrists(out Vector3 wristR, out Vector3 wristL);
                    own.OwnPalms(out _, out Vector3 palm);
                    own.OwnLeftArm(out Quaternion handL, out Quaternion armL);
                    Vector3 friendL = Vector3.zero, friendAt = Vector3.zero;
                    if (friend != null)
                    {
                        friend.Wrists(out _, out friendL);
                        friend.OwnPalms(out _, out friendAt);
                        friendAt = friend.transform.InverseTransformPoint(friendAt);
                    }

                    Quaternion view = Quaternion.Inverse(s_motor.transform.rotation);
                    Vector3 at = view * (palm - s_motor.transform.position);
                    joints.AppendLine(FormattableString.Invariant($"{frame},{(s_gun.IsReloading ? s_gun.ReloadStep.ToString() : "-")},{s_gun.ReloadProgress:0.000},{wristL.x:0},{wristL.y:0},{wristL.z:0},{wristR.x:0},{wristR.y:0},{wristR.z:0},{at.x:0.000},{at.y:0.000},{at.z:0.000},{Quaternion.Angle(lastHand, view * handL):0.0},{Quaternion.Angle(lastArm, view * armL):0.0},{PlayerFigure.ThumbMissed * 1000f:0},{friendL.x:0},{friendL.y:0},{friendL.z:0},{friendAt.x:0.000},{friendAt.y:0.000},{friendAt.z:0.000}"));
                    (lastHand, lastArm) = (view * handL, view * armL);
                }

                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                Graphics.Blit(shot, eyes);
                Object.Destroy(shot);
                RenderTexture.active = eyes;
                page.ReadPixels(new Rect(0, 0, EyesWide, High), 0, 0);
                RenderTexture.active = friendEye.targetTexture;
                page.ReadPixels(new Rect(0, 0, FriendWide, High), EyesWide, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, $"{frame:0000}.jpg"), page.EncodeToJPG(92));
                yield return null;
            }

            File.WriteAllText(Path.Combine(folder, "joints.csv"), joints.ToString());
            Object.Destroy(page);
            Object.Destroy(eyes);
        }

        // ------------------------------------------------------------ What the hands do

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }

        private static void Release()
        {
            InputSystem.QueueStateEvent(s_mouse, new MouseState());
            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
        }

        private static void Press(MouseButton button) => InputSystem.QueueStateEvent(s_mouse, new MouseState().WithButton(button));

        private static IEnumerator Click(MouseButton button)
        {
            Press(button);
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(s_mouse, new MouseState());
        }

        private static IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
        }

        /// <summary>Well, unhurt and holding these, with time enough for the arms to settle.</summary>
        private static IEnumerator Hold(string weapon, string sidearm = null, string thrown = null)
        {
            s_health.GetComponent<Bleeding>().Model.Stop();
            s_health.Heal(500f);
            foreach (EquipSlot slot in new[] { EquipSlot.Weapon, EquipSlot.Sidearm, EquipSlot.Throwable })
            {
                s_bag.Equipment.Unequip(slot);
            }

            if (weapon != null)
            {
                s_bag.Equipment.Equip(new ItemStack(s_items.Find(weapon)) { Loaded = true }, EquipSlot.Weapon);
            }

            if (sidearm != null)
            {
                s_bag.Equipment.Equip(new ItemStack(s_items.Find(sidearm)) { Loaded = true }, EquipSlot.Sidearm);
            }

            if (thrown != null)
            {
                s_bag.Equipment.Equip(new ItemStack(s_items.Find(thrown), 3), EquipSlot.Throwable);
            }

            yield return Wait(4f);
        }

        /// <summary>Six quick blows: the run of three, twice over.</summary>
        private static IEnumerator Combo()
        {
            for (int blow = 0; blow < 6; blow++)
            {
                yield return Click(MouseButton.Left);
                float until = Time.time + 2f;
                while (s_combat.Phase != AttackPhase.Recovery && Time.time < until)
                {
                    yield return null;
                }

                yield return Wait(s_combat.CurrentWeapon.light.recovery * 0.6f);
            }

            yield return Wait(1f);
        }

        private static IEnumerator Heavy()
        {
            Press(MouseButton.Left);
            float until = Time.time + 2.5f;
            while (s_combat.Phase != AttackPhase.Active && Time.time < until)
            {
                yield return null;
            }

            Release();
            yield return Wait(1.6f);
        }

        private static void Strike(float amount)
        {
            Transform body = s_combat.transform;
            s_health.ApplyDamage(new DamageInfo(amount, GameObject.Find("Film Wall"), -body.forward, body.position + Vector3.up, 0.3f));
        }

        private static IEnumerator Counter()
        {
            Press(MouseButton.Right);
            yield return Wait(0.1f);
            Strike(5f);
            yield return Wait(0.3f);
            yield return Click(MouseButton.Left);
            yield return Wait(1.6f);
        }

        /// <summary>Up, struck twice, and down.</summary>
        private static IEnumerator Block()
        {
            Press(MouseButton.Right);
            yield return Wait(0.9f);
            Strike(8f);
            yield return Wait(0.8f);
            Strike(20f);
            yield return Wait(0.8f);
            Release();
            yield return Wait(0.8f);
        }

        /// <summary>A blow struck with a blow taken in the middle of it, a block straight out of a blow, and a heavy called off.</summary>
        private static IEnumerator CutShort()
        {
            yield return Click(MouseButton.Left);
            yield return Wait(0.15f);
            Strike(6f);
            yield return Wait(0.45f);
            Press(MouseButton.Right);
            yield return Wait(0.6f);
            Release();
            yield return Wait(0.4f);
            Press(MouseButton.Left);
            yield return Wait(0.55f);
            Release();
            yield return Wait(0.9f);
        }

        /// <summary>To the other weapon, and back to this one.</summary>
        private static IEnumerator Swap()
        {
            yield return Tap(Key.Q);
            yield return Wait(1.3f);
            yield return Tap(Key.Q);
            yield return Wait(1.3f);
        }

        private static IEnumerator Shot()
        {
            Press(MouseButton.Right);
            yield return Wait(0.6f);
            InputSystem.QueueStateEvent(s_mouse, new MouseState().WithButton(MouseButton.Right).WithButton(MouseButton.Left));
            yield return Wait(0.1f);
            Press(MouseButton.Right);
            yield return Wait(0.9f);
            Release();
            yield return Wait(0.6f);
        }

        /// <summary>The one in the left hand, which the right hand loads.</summary>
        private static IEnumerator PairReload()
        {
            s_bag.Equipment.Get(EquipSlot.Weapon).Loaded = false;
            s_bag.Backpack.TryAdd(new ItemStack(s_items.Find("PowderandShot"), 4));
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.R));
            float until = Time.time + 20f;
            yield return Wait(0.3f);
            while (!s_bag.Equipment.Get(EquipSlot.Weapon).Loaded && Time.time < until)
            {
                yield return null;
            }

            Release();
            yield return Wait(1f);
        }

        private static IEnumerator Reload()
        {
            s_bag.Equipment.Get(EquipSlot.Weapon).Loaded = false;
            s_bag.Backpack.TryAdd(new ItemStack(s_items.Find("PowderandShot"), 4));
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.R));
            float until = Time.time + 20f;
            yield return Wait(0.3f);
            while (!s_gun.IsLoaded && Time.time < until)
            {
                yield return null;
            }

            Release();
            yield return Wait(0.8f);
        }

        /// <summary>Let go of while pouring, struck while ramming, and left for the other weapon while pouring again.</summary>
        private static IEnumerator LoadingCutShort()
        {
            s_bag.Equipment.Get(EquipSlot.Weapon).Loaded = false;
            s_bag.Backpack.TryAdd(new ItemStack(s_items.Find("PowderandShot"), 4));
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.R));
            yield return Wait(1.9f);
            Release();
            yield return Wait(0.6f);
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.R));
            yield return Wait(3.6f);
            Strike(6f);
            yield return Wait(0.3f);
            Release();
            yield return Wait(0.5f);
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.R));
            yield return Wait(1.2f);
            Release();
            yield return Tap(Key.Q);
            yield return Wait(1.2f);
        }

        private static IEnumerator Throw()
        {
            for (int i = 0; i < 2; i++)
            {
                yield return Tap(Key.G);
                yield return Wait(1.6f);
            }
        }

        private static IEnumerator Use(string item)
        {
            if (item == "Whetstone")
            {
                s_bag.Equipment.Get(EquipSlot.Weapon).Condition = 0.4f;
            }
            else
            {
                s_health.ApplyDamage(new DamageInfo(60f, null, Vector3.zero, s_combat.transform.position, 0f));
            }

            if (item == "Cloth")
            {
                s_health.GetComponent<Bleeding>().Model.Begin();
            }

            Take(item);
            yield return Wait(Mathf.Max(1.4f, s_bag.UseSeconds) + 0.5f);
        }

        /// <summary>A blow before the cork is out, an attack on the way to the lips, and a dodge from a bandage half wound.</summary>
        private static IEnumerator HealCutShort()
        {
            s_health.ApplyDamage(new DamageInfo(70f, null, Vector3.zero, s_combat.transform.position, 0f));
            Take("HealthPotion");
            yield return Wait(0.7f);
            s_health.ApplyDamage(new DamageInfo(2f, null, Vector3.forward, s_combat.transform.position, 0f));
            yield return Wait(0.8f);
            Take("HealthPotion");
            yield return Wait(1.2f);
            yield return Click(MouseButton.Left);
            yield return Wait(1f);
            Take("Bandage");
            yield return Wait(0.75f);
            yield return Tap(Key.LeftAlt);
            yield return Wait(1f);
        }

        private static void Take(string item)
        {
            var stack = new ItemStack(s_items.Find(item));
            s_bag.Backpack.TryAdd(stack);
            foreach (GridItem each in s_bag.Backpack.Items)
            {
                if (each.Stack.Definition == stack.Definition)
                {
                    s_bag.Use(each, s_bag.Backpack);
                    break;
                }
            }
        }

        /// <summary>Walking and striking.</summary>
        private static IEnumerator Walk()
        {
            s_motor.Teleport(new Vector3(8f, 400.05f, -14f), Quaternion.identity);
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.W));
            yield return Wait(1f);
            yield return Click(MouseButton.Left);
            yield return Wait(1f);
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(Key.A));
            yield return Click(MouseButton.Left);
            yield return Wait(1f);
        }
    }
}
