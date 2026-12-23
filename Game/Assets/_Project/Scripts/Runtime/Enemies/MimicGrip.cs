using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// The local player is caught in a Mimic's jaws (0.9.1): rooted until it tires, they pull free (interact or jump,
    /// over and over), a friend strikes it, or it dies.
    /// </summary>
    public sealed class MimicGrip : MonoBehaviour
    {
        private const string Caught = "It has you! Press Interact or Jump, again and again, to pull free.";

        private PlayerMotor _motor;
        private Deepfall.Dungeon.DungeonRunner _runner;
        private PlayerInputHandler _input;
        private float _left;
        private int _began;

        public Mimic By { get; private set; }

        /// <summary>How long the last hold lasted, in seconds.</summary>
        public float Lasted { get; private set; }

        public bool Holding => By != null;

        public static void Take(PlayerPresence player, Mimic mimic)
        {
            if (!player.TryGetComponent(out MimicGrip grip))
            {
                grip = player.gameObject.AddComponent<MimicGrip>();
            }

            grip._motor = player.GetComponent<PlayerMotor>();
            grip._input = player.GetComponentInChildren<PlayerInputHandler>();
            grip._left = MimicRules.HoldTime;
            grip._began = Time.frameCount;
            grip.Lasted = 0f;
            grip.By = mimic;
            grip.enabled = true;
            grip._motor.Held = true;
            grip._runner = FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>();
            if (grip._runner != null)
            {
                grip._runner.Notice(Caught);
            }
        }

        /// <summary>One pull against its jaws.</summary>
        public void Pull() => _left -= MimicRules.PullWorth;

        public void Free()
        {
            By = null;
            _motor.Held = false;
            enabled = false;
        }

        private void OnDisable()
        {
            if (_runner != null)
            {
                _runner.EndNotice(Caught);
            }

            if (_motor != null)
            {
                _motor.Held = false;
            }

            By = null;
        }

        private void Update()
        {
            if (By == null)
            {
                Free();
                return;
            }

            Lasted += Time.deltaTime;
            _left -= Time.deltaTime;
            if (Time.frameCount > _began + 1 && (_input.InteractPressed || _input.JumpPressed))
            {
                Pull();
            }

            bool parted = (By.transform.position - transform.position).sqrMagnitude > 16f;
            if (_left <= 0f || parted || _motor.Downed || By.Controller.State == EnemyState.Dead || By.Controller.State == EnemyState.Staggered)
            {
                Free();
            }
        }
    }
}
