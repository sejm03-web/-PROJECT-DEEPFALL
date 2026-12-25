using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Interaction;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// A chest that bites (0.9.1). Until it is opened or struck it is a chest to look at, but for a slow breath and one
    /// tooth under the lid. Whoever opens it is bitten and held; struck first, it wakes without its bite. In co-op the
    /// host decides who it bit, and everyone sees it.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public sealed class Mimic : MonoBehaviour, IInteractable
    {
        [SerializeField] private EnemyController controller;
        [SerializeField] private EnemyVisuals visuals;
        [SerializeField] private Dressing dressing;
        [Tooltip("Everything that moves: rocks as it hops.")]
        [SerializeField] private Transform shell;
        [Tooltip("Turns with the lid; carries the upper teeth.")]
        [SerializeField] private Transform lid;
        [Tooltip("Teeth, tongue and eyes: hidden while it is a chest.")]
        [SerializeField] private GameObject mouth;
        [SerializeField] private GameObject upperTeeth;

        private const string ArtLid = "Chest_Lid";

        /// <summary>How it holds its arms and tongue, in degrees up and round for each bone from the root out: reaching to seize, and biting.</summary>
        private static readonly Vector2[]
            LeftReach = { new Vector2(14f, 18f), new Vector2(-26f, 0f), new Vector2(-24f, 0f), new Vector2(20f, 0f) }, LeftBite = { new Vector2(0f, 24f), new Vector2(-20f, 0f), Vector2.zero, Vector2.zero },
            RightReach = { new Vector2(20f, -18f), new Vector2(-20f, 0f), Vector2.zero, new Vector2(20f, 0f) }, RightBite = { new Vector2(0f, -24f), new Vector2(-10f, 0f), Vector2.zero, Vector2.zero },
            TongueReach = { new Vector2(4f, 0f), new Vector2(8f, 0f), new Vector2(-12f, 0f), new Vector2(-16f, 0f), new Vector2(-8f, 0f), Vector2.zero },
            TongueIn = { new Vector2(-118f, 0f), new Vector2(120f, 0f), new Vector2(-3f, 0f), new Vector2(117f, 0f), new Vector2(46f, 0f), new Vector2(-68f, 0f) };

        private Transform[] _tongue, _leftArm, _rightArm;
        private float _reach, _bite;
        private Transform _artLid;
        private bool _looked;
        private bool _awake;
        private float _angle;
        private float _snapped = -10f;
        private float _hop;
        private float _flash;
        private Vector3 _last;

        /// <summary>Still passing for a chest.</summary>
        public bool Disguised => !_awake && controller.State == EnemyState.Dormant;

        public EnemyController Controller => controller;

        private void Awake()
        {
            // It neither leans nor topples as a body does: the shell is moved here instead.
            visuals.Released = true;
            _last = transform.position;
            _tongue = Bones("tongue.", 6);
            _leftArm = Bones("arm.L.", 4);
            _rightArm = Bones("arm.R.", 4);
            ShowMouth(false);
        }

        private void Start()
        {
            // Its flesh is all in its mouth: the rest is a chest, and wood doesn't bleed (0.17.5).
            var flesh = new System.Collections.Generic.List<Renderer>(mouth.GetComponentsInChildren<Renderer>(true));
            flesh.AddRange(upperTeeth.GetComponentsInChildren<Renderer>(true));
            EnemyWounds.Attach(gameObject, controller, flesh.ToArray(), false);
        }

        private void OnEnable() => controller.Struck += OnStruck;

        private void OnDisable() => controller.Struck -= OnStruck;

        public string GetPrompt(PlayerInteractor interactor) => "Search Chest";

        public bool CanInteract(PlayerInteractor interactor) => Disguised;

        public void Interact(PlayerInteractor interactor)
        {
            if (CoopHooks.MimicTouched != null)
            {
                CoopHooks.MimicTouched(this);
                return;
            }

            Wake();
            Snap();
            Seize(Players.Local);
        }

        /// <summary>Wakes it, with its jaws full: it holds what it has caught before it attacks again.</summary>
        public void Wake() => controller.AwakenHolding(MimicRules.HoldTime + 0.4f);

        /// <summary>The bite, as everyone sees it.</summary>
        public void Snap()
        {
            _awake = true;
            _snapped = Time.time;
            ShowMouth(true);
            GameAudio.PlayAt(Sound.MimicSnap, transform.position + Vector3.up * 0.5f, 1f, 30f);
        }

        /// <summary>Bites and holds the player whose game this is.</summary>
        public void Seize(PlayerPresence player)
        {
            if (player == null || player.Health == null || player.Health.IsDead)
            {
                return;
            }

            Vector3 way = player.transform.position - transform.position;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            player.Health.ApplyDamage(new DamageInfo(MimicRules.Bite(player.Health.Model.Max), gameObject, way, player.transform.position + Vector3.up * 0.9f, 0.5f)
            {
                Unblockable = true,
            });
            if (!player.Health.IsDead)
            {
                MimicGrip.Take(player, this);
            }
        }

        private void OnStruck(DamageInfo info)
        {
            _flash = 1f;
            // A friend's blow makes it let go; your own arm is what it has hold of.
            if (!Players.IsLocalPlayer(info.Source) && Players.Local != null && Players.Local.TryGetComponent(out MimicGrip grip) && grip.By == this)
            {
                grip.Free();
            }
        }

        private Transform[] Bones(string name, int count)
        {
            var found = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                found[i] = LooseParts.Bone(shell, name + (i + 1));
            }

            return found;
        }

        /// <summary>Its arms reach as it opens and close as it bites, and the tongue is drawn in before the teeth meet (0.20.1).</summary>
        private void Grasp(float reach, float bite, float k)
        {
            _reach = Mathf.Lerp(_reach, reach, k);
            _bite = Mathf.Lerp(_bite, bite, k);
            float inside = Mathf.InverseLerp(26f, 12f, _angle);
            for (int i = 0; i < 4; i++)
            {
                float idle = Mathf.Sin(Time.time * 1.9f + i * 0.8f) * 4f;
                Turn(_leftArm[i], LeftReach[i] * _reach + LeftBite[i] * _bite, idle);
                Turn(_rightArm[i], RightReach[i] * _reach + RightBite[i] * _bite, -idle);
            }

            for (int i = 0; i < 6; i++)
            {
                Turn(_tongue[i], Vector2.Lerp(TongueReach[i] * _reach, TongueIn[i], inside), Mathf.Sin(Time.time * 2.6f - i * 0.7f) * 5f * (1f - inside));
            }
        }

        private static void Turn(Transform bone, Vector2 turn, float sway) => bone.localRotation = Quaternion.Euler(turn.x, turn.y + sway, 0f);

        private void ShowMouth(bool shown)
        {
            mouth.SetActive(shown);
            upperTeeth.SetActive(shown);
        }

        private void FindLid()
        {
            _looked = true;
            foreach (GameObject piece in dressing.Pieces)
            {
                foreach (Transform part in piece.GetComponentsInChildren<Transform>(true))
                {
                    if (part.name == ArtLid)
                    {
                        _artLid = part;
                        lid.position = part.position;

                        // The art is stretched to a chest's size, so its lid doesn't turn as a plain one would. The
                        // teeth go in it while it is shut, and are carried with it.
                        lid.localRotation = Quaternion.identity;
                        part.localRotation = Quaternion.identity;
                        for (int i = lid.childCount - 1; i >= 0; i--)
                        {
                            lid.GetChild(i).SetParent(part, true);
                        }
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (!_looked)
            {
                FindLid();
            }

            EnemyState state = controller.State;
            if (!_awake && state != EnemyState.Dormant && controller.StateTime > 0f)
            {
                _awake = true;
                ShowMouth(true);
            }

            float dt = Time.deltaTime;
            float pace = dt > 0f ? Vector3.Distance(transform.position, _last) / dt : 0f;
            _last = transform.position;
            _hop = pace > 0.4f && state != EnemyState.Dead ? _hop + dt * 9f : Mathf.MoveTowards(_hop, Mathf.Ceil(_hop / Mathf.PI) * Mathf.PI, dt * 9f);
            float up = Mathf.Abs(Mathf.Sin(_hop));
            float lean = 0f, reach = 0f, bite = 0f;
            float wanted;
            float quick = 14f;
            if (!_awake)
            {
                wanted = MimicRules.Breath(Time.time);
            }
            else if (state == EnemyState.Dead)
            {
                wanted = 112f;
                quick = 5f;
            }
            else if (Time.time - _snapped < MimicRules.HoldTime)
            {
                // Open, shut on them, then worrying at what it has.
                float since = Time.time - _snapped;
                wanted = since < 0.12f ? 75f : 16f + 7f * Mathf.Sin(Time.time * 21f);
                lean = since < 0.2f ? 16f : 5f * Mathf.Sin(Time.time * 13f);
                quick = 30f;
                bite = 1f;
            }
            else if (state == EnemyState.Staggered)
            {
                wanted = 95f;
                lean = -14f;
            }
            else
            {
                switch (controller.ShownAttackPhase)
                {
                    case AttackPhase.Windup:
                        wanted = Mathf.Lerp(30f, 88f, controller.ShownAttackProgress);
                        lean = -12f * controller.ShownAttackProgress;
                        reach = controller.ShownAttackProgress;
                        break;
                    case AttackPhase.Active:
                        wanted = 6f;
                        lean = 20f;
                        quick = 34f;
                        bite = 1f;
                        break;
                    default:
                        wanted = 28f + 16f * up;
                        break;
                }
            }

            float k = 1f - Mathf.Exp(-quick * dt);
            _angle = Mathf.Lerp(_angle, wanted, k);
            lid.localRotation = Quaternion.Euler(-_angle, 0f, 0f);
            if (_artLid != null)
            {
                _artLid.localRotation = lid.localRotation;
            }

            if (_awake)
            {
                Grasp(reach, bite, k);
            }

            shell.localPosition = Vector3.up * (0.16f * up);
            shell.localRotation = Quaternion.Slerp(shell.localRotation, Quaternion.Euler(lean + 5f * up, 0f, _awake ? 4f * Mathf.Sin(_hop * 0.5f) : 0f), k);
            if (_flash > 0f)
            {
                _flash = Mathf.MoveTowards(_flash, 0f, dt * 6f);
                dressing.Tint(_flash > 0f ? Color.Lerp(Color.white, new Color(2.4f, 1.1f, 0.9f), _flash) : Color.white);
            }
        }
    }
}
