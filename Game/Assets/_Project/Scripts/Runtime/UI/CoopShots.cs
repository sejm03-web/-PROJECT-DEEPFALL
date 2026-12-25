using System;
using System.Collections;
using System.IO;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// Testing (-deepfallCoopShots, in two copies of the game, one hosting and one joining): the two meet in the hub, play a
    /// hand, set out, help each other up and watch each other die, and each photographs what it sees (0.19.9).
    /// </summary>
    public sealed class CoopShots : MonoBehaviour
    {
        private string _who;
        private CoopAvatar _friend;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallCoopShots") >= 0 && Deepfall.Persistence.SaveSystem.UsesTestSave)
            {
                Application.runInBackground = true;
                DontDestroyOnLoad(new GameObject("Co-op shots", typeof(CoopShots)));
            }
        }

        /// <summary>Both start from saves with nothing in them, or the last trial's end lies over the hub.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Clear()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallCoopShots") >= 0 && Deepfall.Persistence.SaveSystem.UsesTestSave)
            {
                Deepfall.Persistence.SaveSystem.Delete(Deepfall.Persistence.SaveSystem.SlotPath(1));
            }
        }

        private static PlayerPresence Me => Players.Local;

        private IEnumerator Start()
        {
            yield return Until(() => CoopSession.Active && CoopAvatar.All.Count > 1 && Me != null, 60f, "both are in");
            bool host = CoopSession.IsHost;
            _who = host ? "host" : "join";
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallLargest") >= 0)
            {
                Reading.Use(2, true);
                _who += "_largest";
            }

            foreach (CoopAvatar each in CoopAvatar.All)
            {
                _friend = each.IsOwner ? _friend : each;
            }

            yield return new WaitForSecondsRealtime(2f);
            yield return Meet(host);
            if (!host)
            {
                FindAnyObjectByType<CoopPings>().Point(Me.transform.position + Me.transform.right * 1.6f + Vector3.up * 0.8f, "Healing Draught");
            }

            yield return Shot("a_hub");
            yield return Hands(host);
            if (host)
            {
                StartCoroutine(For(1.4f, () => Moments.Wheel($"Rock, paper, scissors\nwith {_friend.PlayerName}", 1)));
                yield return Shot("c_wheel");
                CoopDirector.HostSetOut(ExpeditionRules.Shallows, 1, 3);
            }

            yield return Until(() => CoopDirector.SettingOut, 20f, "the host sets out");
            yield return Shot("d_countdown");
            yield return Until(() => Screens.Runner != null && !LoadingScreen.Showing && Me != null, 40f, "both are below");
            yield return new WaitForSecondsRealtime(6f);
            Blessed.Held = BlessingRules.With(BlessingRules.With(0, Blessing.Embers), Blessing.Stoneskin);
            yield return Until(() => _friend.IsHere, 20f, "the friend is on the same floor");
            yield return Meet(host);
            yield return Shot("e_floor");

            // The one who joined goes down, is helped up, then goes down for good.
            if (host)
            {
                yield return Until(() => _friend.IsDowned, 30f, "the friend is down");
                yield return Shot("f_friend_down");
                CoopReviver reviver = Me.GetComponent<CoopReviver>();
                (reviver != null ? reviver : Me.gameObject.AddComponent<CoopReviver>()).Begin(_friend);
                yield return Shot("g_helping");
                yield return Until(() => _friend.IsStanding, 20f, "the friend is up again");
                yield return Until(() => _friend.State == CoopAvatar.StateDead, 40f, "the friend is dead");
                yield return Shot("i_friend_dead");
                yield return new WaitForSecondsRealtime(4f);
                Me.Health.ApplyDamage(9999f);
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot("j_death");
            }
            else
            {
                yield return new WaitForSecondsRealtime(2f);
                Me.Health.ApplyDamage(9999f);
                yield return Shot("f_down");
                yield return Until(() => PlayerDowned.Local.IsHelped, 20f, "being helped");
                yield return Shot("g_helped");
                yield return Until(() => !PlayerDowned.Local.IsDown, 20f, "up again");
                yield return new WaitForSecondsRealtime(2f);
                Me.Health.ApplyDamage(9999f);
                yield return new WaitForSecondsRealtime(0.5f);
                PlayerDowned.Local.BleedOut();
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot("h_death");
                yield return new WaitForSecondsRealtime(2f);
                yield return Shot("i_watching");
            }

            yield return new WaitForSecondsRealtime(8f);
            yield return Shot("k_home");
            Debug.Log($"DEEPFALL: co-op pictures: the {_who} is done.");
            yield return new WaitForSecondsRealtime(host ? 4f : 1f);
            Application.Quit();
        }

        /// <summary>The one who joined comes to stand before the host, face to face.</summary>
        private IEnumerator Meet(bool host)
        {
            yield return new WaitForSecondsRealtime(0.6f);
            if (!host)
            {
                Transform to = _friend.transform;
                Me.GetComponent<PlayerMotor>().Teleport(to.position + to.forward * 2.2f + Vector3.up * 0.05f, Quaternion.LookRotation(-to.forward));
            }

            yield return new WaitForSecondsRealtime(1.4f);
        }

        private IEnumerator Hands(bool host)
        {
            HandGame game = FindAnyObjectByType<HandGame>();
            if (host)
            {
                game.Challenge(_friend);
            }

            yield return Until(() => game.News.Step == HandStep.Asked, 10f, "a challenge");
            yield return Shot("b_hands_asked");
            if (!host)
            {
                game.Reply(true);
            }

            yield return Until(() => game.News.Step == HandStep.Choose, 10f, "a hand to choose");
            yield return Shot("b_hands_choose");
            game.Choose(host ? HandShape.Rock : HandShape.Scissors);
            yield return Until(() => game.News.Step == HandStep.Shown, 10f, "the hands are shown");
            yield return new WaitForSecondsRealtime(1.8f);
            yield return Shot("b_hands_won");
        }

        private static IEnumerator For(float seconds, Action each)
        {
            for (float end = Time.unscaledTime + seconds; Time.unscaledTime < end;)
            {
                each();
                yield return null;
            }
        }

        private static IEnumerator Until(Func<bool> done, float most, string what)
        {
            float end = Time.unscaledTime + most;
            while (!done() && Time.unscaledTime < end)
            {
                yield return null;
            }

            Debug.Log($"DEEPFALL: co-op pictures: {(done() ? "ok" : "WRONG")}: {what}.");
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(0.7f);
            yield return new WaitForEndOfFrame();
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "UiShots");
            Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{Screen.height}p_11{name}_{_who}.png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
