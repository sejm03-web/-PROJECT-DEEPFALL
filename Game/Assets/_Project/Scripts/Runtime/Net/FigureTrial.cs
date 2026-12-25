using System;
using System.Collections;
using System.IO;
using Deepfall.Combat;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Testing (0.6.10): a joined copy started with -deepfallFigureActs runs its figure through every act and stance;
    /// a host started with -deepfallFigureTrial pictures that figure as it arrives over the network, then quits.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FigureTrial : MonoBehaviour
    {
        private const float Beat = 1.2f;

        public static readonly bool Acting = Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallFigureActs") >= 0;
        public static readonly bool Watching = Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallFigureTrial") >= 0;

        private static readonly (FigureAct act, float seconds, FigureStance stance, float speed, byte state)[] Script =
        {
            (FigureAct.None, 1f, 0, 0f, 0),
            (FigureAct.None, 1f, 0, 2.6f, 0),
            (FigureAct.None, 1f, FigureStance.Sprinting, 5.5f, 0),
            (FigureAct.None, 1f, FigureStance.Crouching, 1.5f, 0),
            (FigureAct.None, 1f, FigureStance.Sliding, 5f, 0),
            (FigureAct.HeavyWindUp, 0.6f, 0, 0f, 0),
            (FigureAct.HeavyStrike, 0.2f, 0, 0f, 0),
            (FigureAct.Block, 1f, 0, 0f, 0),
            (FigureAct.Search, 1f, 0, 0f, 0),
            (FigureAct.FireLeft, 0.45f, 0, 0f, 0),
            (FigureAct.ReloadLeft, 1f, 0, 0f, 0),
            (FigureAct.ThrowDraw, 0.3f, 0, 0f, 0),
            (FigureAct.Wave, 2f, 0, 0f, 0),
            (FigureAct.None, 1f, 0, 0f, CoopAvatar.StateDown),
            (FigureAct.None, 1f, 0, 0f, CoopAvatar.StateDead),
        };

        private static int _beat = -1;
        private static float _started = -1f;
        private static float _round;
        private static FigureSignal _signal;

        /// <summary>The acting copy: what to send instead of what its idle player is doing.</summary>
        public static void Act(Transform figure, ref FigureSignal signal, ref FigureGear gear, ref byte state)
        {
            if (_started < 0f)
            {
                _started = Time.time;
            }

            int beat = (int)((Time.time - _started) / Beat) % Script.Length;
            (FigureAct act, float seconds, FigureStance stance, float speed, byte state) now = Script[beat];
            if (beat != _beat)
            {
                _beat = beat;
                _signal.Step = (byte)ReloadAction.Powder;
                _signal.Item = (ushort)(now.act == FigureAct.ThrowDraw ? Deepfall.World.DressingCatalogue.Active.NumberOf("Model/Firebomb") : 0);
                _signal.Begin(now.act, now.seconds);
            }

            _signal.Stance = now.stance;
            signal = _signal;
            state = now.state;
            gear = new FigureGear
            {
                Head = 4, Chest = 4, Hands = 1, Legs = 4, Boots = 1, Grades = 0x1B1,
                Weapon = (byte)WeaponVisual.Cutlass,
            };
            // Whole, then close to breaking, then broken, and round again (0.20.4).
            foreach (FigurePart part in Enum.GetValues(typeof(FigurePart)))
            {
                gear.SetDamage(part, (beat % 3) switch { 1 => 0.1f, 2 => 0f, _ => 1f });
            }

            if (now.act == FigureAct.FireLeft || now.act == FigureAct.ReloadLeft)
            {
                gear.Weapon = (byte)WeaponVisual.Pistol;
                gear.Pair = 1;
                gear.LeftModel = 1;
                gear.LeftGrade = 3;
            }

            // Round a small circle, facing the way it goes.
            _round += now.speed * Time.deltaTime / 1.5f;
            figure.position += new Vector3(Mathf.Cos(_round), 0f, Mathf.Sin(_round)) * 1.5f;
            figure.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(_round), 0f, Mathf.Cos(_round)));
        }

        /// <summary>A place to watch from with no wall in the way, from the front if there is one.</summary>
        private static Vector3 ClearView(Transform figure)
        {
            Vector3 chest = figure.position + Vector3.up * 1.1f;
            var views = new[] { new Vector3(1.9f, 1.5f, 2.3f), new Vector3(-1.9f, 1.5f, 2.3f), new Vector3(2.8f, 1.5f, -0.9f), new Vector3(-2.8f, 1.5f, -0.9f) };
            foreach (Vector3 view in views)
            {
                Vector3 place = figure.position + figure.rotation * view;
                Vector3 way = place - chest;
                bool blocked = false;
                foreach (RaycastHit hit in Physics.RaycastAll(chest, way.normalized, way.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore))
                {
                    blocked |= !hit.transform.IsChildOf(figure);
                }

                if (!blocked)
                {
                    return place;
                }
            }

            return figure.position + figure.rotation * views[0];
        }

        private IEnumerator Start()
        {
            if (!Watching)
            {
                yield break;
            }

            CoopAvatar other = null;
            while (other == null)
            {
                foreach (CoopAvatar avatar in CoopAvatar.All)
                {
                    other = avatar != null && !avatar.IsOwner && avatar.Figure.IsBound ? avatar : other;
                }

                yield return null;
            }

            var camera = new GameObject("FigureCamera").AddComponent<Camera>();
            DontDestroyOnLoad(camera.gameObject);
            camera.depth = 50f;
            camera.fieldOfView = 42f;
            var lamp = camera.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 6f;
            string folder = Path.Combine(Application.dataPath, "..", "UiShots");
            Directory.CreateDirectory(folder);
            int taken = 0;
            byte serial = other.Doing.Serial;
            while (taken < Script.Length)
            {
                float wait = 0f;
                while (other.Doing.Serial == serial && wait < 4f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }

                serial = other.Doing.Serial;
                float time = 0f;
                float until = other.State == CoopAvatar.StateDead ? 1f : 0.62f;
                while (time < until)
                {
                    time += Time.deltaTime;
                    Transform figure = other.transform;
                    camera.transform.position = ClearView(figure);
                    camera.transform.LookAt(figure.position + Vector3.up * 0.85f);
                    yield return null;
                }

                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"figure_{taken:00}.png"));
                Debug.Log($"DEEPFALL: figure {taken}: {other.Doing.Act}, {other.Doing.Stance}, state {other.State}, hips {other.Figure.Hips.y - other.transform.position.y:0.00} m, a person {other.Figure.IsPerson}, limp {other.Figure.IsLimp}.");
                taken++;
            }

            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
