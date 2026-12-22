using System.Collections;
using Deepfall.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Deepfall.Player
{
    /// <summary>
    /// Testing (part of -deepfallUiShots): works the movement keys on the roof of the level, where there is open
    /// space, and logs what the player did (0.6.7).
    /// </summary>
    public static class MovementTrial
    {
        public static IEnumerator Run()
        {
            PlayerMotor motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (motor == null)
            {
                yield break;
            }

            // A clear, flat floor of its own, high above everything.
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, 199.5f, 0f);
            floor.transform.localScale = new Vector3(200f, 1f, 200f);
            var start = new Vector3(0f, 200.05f, 0f);
            Vector3 home = motor.transform.position;
            Quaternion facing = motor.transform.rotation;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard keys = InputSystem.AddDevice<Keyboard>();
            Physics.SyncTransforms();
            motor.Teleport(start, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);

            yield return Hold(keys, 1f, Key.W);
            Report("walk forward", motor);
            yield return Hold(keys, 1f, Key.S);
            Report("walk backward", motor);
            yield return Hold(keys, 1f, Key.D);
            Report("walk sideways", motor);
            yield return Hold(keys, 1f);
            Report("stopped", motor);

            yield return Hold(keys, 0.6f, Key.W);
            float began = Time.time;
            while (motor.Velocity.magnitude < 5.4f && Time.time - began < 3f)
            {
                yield return Hold(keys, 0f, Key.W, Key.LeftShift);
            }

            Debug.Log($"DEEPFALL: movement: walk to sprint in {Time.time - began:0.00}s, sprinting {motor.IsSprinting}.");
            Vector3 from = motor.transform.position;
            yield return Hold(keys, 0.1f, Key.W, Key.LeftShift, Key.LeftCtrl, Key.C);
            bool slid = motor.IsSliding;
            while (motor.IsSliding)
            {
                yield return null;
            }

            Debug.Log($"DEEPFALL: movement: slid {slid}, {Vector3.Distance(from, motor.transform.position):0.0} m.");
            yield return Hold(keys, 1f);

            Health health = Players.Local.Health;
            foreach (float height in new[] { 1f, 2f, 4f })
            {
                float before = health.Model.Current;
                motor.Teleport(start + Vector3.up * height, Quaternion.identity);
                yield return new WaitForSeconds(1.2f);
                Debug.Log($"DEEPFALL: movement: fell {height:0} m, lost {before - health.Model.Current:0} health.");
            }

            health.Heal(100f);
            InputSystem.RemoveDevice(keys);
            motor.Teleport(home, facing);
            Object.Destroy(floor);
        }

        private static IEnumerator Hold(Keyboard keys, float seconds, params Key[] held)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(held));
            yield return null;
            if (seconds > 0f)
            {
                yield return new WaitForSeconds(seconds);
            }
        }

        private static void Report(string what, PlayerMotor motor)
        {
            Vector3 velocity = motor.Velocity;
            velocity.y = 0f;
            Debug.Log($"DEEPFALL: movement: {what} {velocity.magnitude:0.00} m/s, grounded {motor.IsGrounded}.");
        }
    }
}
