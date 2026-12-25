using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Interaction;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// What you see of yourself in play: health and stamina at the bottom left, the interaction prompt, the held weapon at
    /// the bottom right, a red flash when hurt and a death message. It is built here from the interface's shared parts
    /// (0.19.1), and each part fades when it doesn't matter.
    /// </summary>
    public sealed class PlayerHud : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] private Health health;
        [SerializeField] private Stamina stamina;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private Bleeding bleeding;
        [Optional]
        [SerializeField] private PlayerFirearm firearm;
        [Tooltip("Optional: shows the held weapon's condition and when gear breaks.")]
        [SerializeField] private Deepfall.Items.PlayerInventory inventory;

        private RectTransform _hud;
        private CanvasGroup _vitals;
        private CanvasGroup _play;
        private UiBar _healthBar;
        private UiBar _staminaBar;
        private UiBar _guardBar;
        private Text _ailment;
        private Text _blockText;
        private Text _weaponText;
        private Text _weaponStatus;
        private CanvasGroup _weaponGroup;
        private CanvasGroup _promptGroup;
        private RectTransform _promptPlate;
        private KeySign _prompt;
        private Image _damageFlash;

        [Header("Fading (0.6.13)")]
        [Tooltip("How strongly health shows when nothing is happening.")]
        [SerializeField, Range(0f, 1f)] private float healthRest = 0.33f;
        [SerializeField, Range(0f, 1f)] private float weaponRest = 0.3f;
        [Tooltip("At or below this share of health the bar stays in full view.")]
        [SerializeField, Range(0f, 1f)] private float lowHealth = 0.4f;
        [Tooltip("With this few charges of powder and shot left, the weapon panel stays in full view.")]
        [SerializeField, Min(0)] private int lowAmmunition = 3;

        private UiFade _healthFade;
        private UiFade _staminaFade;
        private UiFade _guardFade;
        private UiFade _weaponFade;
        private UiFade _promptFade;
        private float _lastHealth = -1f;
        private float _lost;
        private float _lostWait;
        private float _knock;
        private string _weaponSays;

        private static readonly Color Tired = new Color(0.24f, 0.4f, 0.3f);
        private static readonly Color GuardSpent = new Color(0.38f, 0.43f, 0.5f);
        private static readonly Color BleedingColour = new Color(1f, 0.1f, 0.08f);
        private static readonly Color PoisonedColour = new Color(0.52f, 0.86f, 0.16f);
        private static readonly Color PerfectBlockColour = new Color(1f, 0.86f, 0.45f);
        private static readonly Color BlockedColour = new Color(0.75f, 0.78f, 0.82f);
        private static readonly Color GuardBrokenColour = new Color(0.85f, 0.25f, 0.2f);

        [Header("Hurt")]
        [SerializeField, Range(0f, 1f)] private float maxFlashAlpha = 0.45f;

        private float _flash;
        private float _blockTextTime = -10f;
        private bool _shownBleeding;
        private bool _shownPoisoned;
        private int _shownHealth = -1;
        private int _shownMaxHealth = -1;
        private int _shownStamina = -1;
        private int _shownMaxStamina = -1;
        private bool _shownExhausted;
        private int _shownGuard = -1;
        private bool _shownGuardExhausted;
        private float _brokeUntil;
        private string _brokeName;

        private Image _weaponPlate;
        private int _sizedFor;

        private void Awake()
        {
            _hud = (RectTransform)transform;
            UiKit.Fit(GetComponent<Canvas>());

            // The red flash when hurt lies under everything else.
            _damageFlash = UiKit.Fill(_hud, "DamageFlash", new Color(0.6f, 0f, 0f, 0f));
            UiKit.Stretch(_damageFlash.rectTransform);
            _vitals = Group("Vitals");
            _play = Group("Play");

            _healthBar = Bar("Health", "Heart", 106f, 20, UiKit.Health);
            _staminaBar = Bar("Stamina", "Bolt", 69f, 14, UiKit.Stamina);
            _guardBar = Bar("Guard", "Shield", 146f, 14, UiKit.Guard);
            _ailment = UiKit.Shaded(UiKit.Words(_healthBar.Rect, "Ailment", 20, TextAnchor.MiddleLeft, UiTheme.Hex(0xf07a60)));
            _ailment.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(_ailment.rectTransform, 326f, -4f, 10f, 28f);

            Middle(UiKit.Picture(_play.transform, "Dot").rectTransform, 0f, new Vector2(14f, 14f));

            // The prompt under the crosshair, on a plate as wide as its words.
            _promptPlate = UiKit.Slip(_play.transform, "Prompt");
            _promptGroup = _promptPlate.gameObject.AddComponent<CanvasGroup>();
            _prompt = new KeySign(_promptPlate, 23);
            _promptPlate.gameObject.SetActive(false);

            _blockText = UiKit.Shaded(UiKit.Words(_play.transform, "BlockMessage", 30, TextAnchor.MiddleCenter, Color.clear, true));
            Middle(_blockText.rectTransform, -136f, new Vector2(800f, 50f));

            // The weapon in hand, at the bottom right.
            RectTransform weapon = UiKit.Rect("Weapon", _play.transform);
            weapon.anchorMin = weapon.anchorMax = weapon.pivot = new Vector2(1f, 0f);
            weapon.anchoredPosition = new Vector2(-48f, 44f);
            weapon.sizeDelta = new Vector2(620f, 120f);
            _weaponGroup = weapon.gameObject.AddComponent<CanvasGroup>();
            _weaponPlate = UiKit.Plate(weapon);
            _weaponText = UiKit.Shaded(UiKit.Words(weapon, "Name", 25, TextAnchor.LowerRight, UiTheme.Parchment, true));
            _weaponStatus = UiKit.Shaded(UiKit.Words(weapon, "State", 20, TextAnchor.LowerRight, UiKit.Soft));
            UiKit.Stretch(_weaponStatus.rectTransform);
        }

        private CanvasGroup Group(string name) => UiKit.Stretch(UiKit.Rect(name, _hud)).gameObject.AddComponent<CanvasGroup>();

        private static void Middle(RectTransform rect, float up, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, up);
            rect.sizeDelta = size;
        }

        /// <summary>A bar at the bottom left with its sign before it, its middle this far up.</summary>
        private UiBar Bar(string name, string sign, float up, int high, Color colour)
        {
            var bar = new UiBar(_vitals.transform, name, 300f, high, colour);
            bar.Rect.anchorMin = bar.Rect.anchorMax = Vector2.zero;
            bar.Rect.pivot = new Vector2(0f, 0.5f);
            bar.Rect.anchoredPosition = new Vector2(100f, up);
            UiKit.Sign(bar.Rect, sign, -39f, high * 0.5f, 0.8f);
            return bar;
        }

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
            combat.BlockResolved += OnBlockResolved;
            combat.BlockFailed += OnBlockFailed;
            if (inventory != null)
            {
                inventory.GearBroke += OnGearBroke;
            }
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
            combat.BlockResolved -= OnBlockResolved;
            combat.BlockFailed -= OnBlockFailed;
            if (inventory != null)
            {
                inventory.GearBroke -= OnGearBroke;
            }
        }

        private void OnGearBroke(Deepfall.Items.ItemStack stack)
        {
            _brokeName = stack.Definition.displayName;
            _brokeUntil = Time.time + 4f;
        }

        private void Update()
        {
            Show(_vitals, health.IsDead || Screens.HideHealth(input) ? 0f : 1f);
            Show(_play, health.IsDead || Screens.HidePlay(input) ? 0f : 1f);
            _healthBar.Share(health.Model.Normalised);
            // A bleeding health bar pulses brighter red.
            _healthBar.Tint(Poisoned.Is(bleeding)
                ? Color.Lerp(UiKit.Health, PoisonedColour, 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f))
                : bleeding.IsBleeding
                ? Color.Lerp(UiKit.Health, BleedingColour, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f))
                : UiKit.Health);
            _staminaBar.Share(stamina.Model.Normalised);
            _staminaBar.Tint(stamina.Model.IsExhausted ? Tired : UiKit.Stamina);

            float guard = combat.GuardMeter.Normalised;
            bool showGuard = combat.IsBlocking || guard < 0.999f;
            FadeBars(showGuard, Time.unscaledDeltaTime);
            _guardBar.Share(guard);
            _guardBar.Tint(combat.GuardMeter.IsExhausted ? GuardSpent : UiKit.Guard);
            UpdateNumbers();

            string prompt = interactor.CurrentPrompt;
            bool prompted = !string.IsNullOrEmpty(prompt);
            if (prompted)
            {
                // Kept while it fades out.
                _prompt.Say(input.InteractBindingDisplay, prompt);
                var size = new Vector2(_prompt.Wide + 48f, _prompt.High + 20f);
                if (_promptPlate.sizeDelta != size)
                {
                    Middle(_promptPlate, -78f, size);
                    _prompt.At(24f, 10f);
                }
            }

            float promptLevel = _promptFade.Step(prompted, 0f, Time.unscaledDeltaTime * (prompted ? 1f : 4f));
            Show(_promptGroup, promptLevel);
            if (_promptPlate.gameObject.activeSelf != promptLevel > 0f)
            {
                _promptPlate.gameObject.SetActive(promptLevel > 0f);
            }

            Deepfall.Items.ItemStack held = inventory != null ? inventory.HeldWeapon : null;
            string weaponName = held != null ? held.Name : combat.CurrentWeapon.displayName;
            if (combat.IsGuardBroken)
            {
                weaponName += "  (guard broken)";
            }

            if (held != null && held.Broken)
            {
                weaponName += "  <color=#e06050>(broken)</color>";
            }
            else if (held != null && held.Condition < 0.995f)
            {
                weaponName += $"  <size={Reading.Of(19)}><color=#9a9188>{Mathf.RoundToInt(held.Condition * 100f)}%</color></size>";
            }

            if (firearm != null && firearm.Paired)
            {
                weaponName = "Pair of Pistols";
            }

            string broke = inventory != null && Time.time < _brokeUntil ? $"\n<color=#e06050>{_brokeName} broke: have it repaired in the hub</color>" : string.Empty;
            string status = (FirearmStatus() + broke).TrimStart('\n');
            FadeWeapon(weaponName + status, Time.unscaledDeltaTime);
            if (_weaponText.text != weaponName || _weaponStatus.text != status || _sizedFor != Reading.Version)
            {
                _sizedFor = Reading.Version;
                _weaponText.text = weaponName;
                _weaponStatus.text = status;
                // The name stands on however many lines the state takes.
                float under = status.Length > 0 ? _weaponStatus.preferredHeight + 2f : 0f;
                UiKit.Stretch(_weaponText.rectTransform);
                _weaponText.rectTransform.offsetMin = new Vector2(0f, under);
                RectTransform plate = _weaponPlate.rectTransform;
                plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(1f, 0f);
                plate.anchoredPosition = new Vector2(16f, -8f);
                plate.sizeDelta = new Vector2(Mathf.Max(_weaponText.preferredWidth, _weaponStatus.preferredWidth) + 32f, under + Reading.Of(25) + 18f);
            }

            _flash = Mathf.MoveTowards(_flash, 0f, Time.unscaledDeltaTime * 1.5f);
            Color flashColour = _damageFlash.color;
            flashColour.a = _flash;
            _damageFlash.color = flashColour;
            _damageFlash.enabled = _flash > 0f;

            // Block message: holds, then fades.
            float blockAge = Time.unscaledTime - _blockTextTime;
            Color blockColour = _blockText.color;
            blockColour.a = Mathf.Clamp01(1f - (blockAge - 0.5f) / 0.4f);
            _blockText.color = blockColour;
        }

        /// <summary>
        /// Health rests faint and comes up when it changes, is low or you're bleeding; stamina and guard show only while
        /// in use or refilling. A blow leaves the health it took behind for a moment, and knocks the bar.
        /// </summary>
        private void FadeBars(bool showGuard, float dt)
        {
            float now = health.Model.Normalised;
            if (_lastHealth < 0f)
            {
                _lastHealth = _lost = now;
                _healthFade.Wake(4f);
            }

            if (Mathf.Abs(now - _lastHealth) > 0.0001f)
            {
                _healthFade.Wake(4f);
                if (now < _lastHealth - 0.02f)
                {
                    _lostWait = 0.45f;
                    _knock = 1f;
                }

                _lastHealth = now;
            }

            _lostWait -= dt;
            _lost = now >= _lost ? now : _lostWait > 0f ? _lost : Mathf.MoveTowards(_lost, now, dt * 0.6f);
            _healthBar.Lost(now, _lost);
            _knock = Mathf.MoveTowards(_knock, 0f, dt * 4f);
            Show(_healthBar.Group, _healthFade.Step(bleeding.IsBleeding || Poisoned.Is(bleeding) || now <= lowHealth, healthRest, dt));
            _healthBar.Rect.localScale = Vector3.one * (1f + 0.05f * _knock);
            Show(_staminaBar.Group, _staminaFade.Step(stamina.Model.Normalised < 0.999f, 0f, dt));
            Show(_guardBar.Group, _guardFade.Step(showGuard, 0f, dt));
        }

        /// <summary>Faint until what it says changes, or while the gun needs loading or powder is low.</summary>
        private void FadeWeapon(string says, float dt)
        {
            if (says != _weaponSays)
            {
                _weaponSays = says;
                _weaponFade.Wake(4f);
            }

            bool needed = firearm != null && firearm.Active && (!firearm.IsLoaded || firearm.AmmunitionCarried <= lowAmmunition);
            Show(_weaponGroup, _weaponFade.Step(needed, weaponRest, dt));
        }

        private static void Show(CanvasGroup group, float level)
        {
            if (group.alpha != level)
            {
                group.alpha = level;
            }
        }

        /// <summary>One pistol of a pair: loaded, being loaded or empty.</summary>
        private string PairSide(bool left)
        {
            int rounds = firearm.RoundsIn(left);
            string state = rounds > 1 ? $"<color=#b8e08a>loaded ({rounds} shots)</color>" : rounds > 0 ? "<color=#b8e08a>loaded</color>"
                : firearm.IsReloading && firearm.LoadingLeft == left ? "<color=#e0c88a>loading</color>" : "<color=#e08a7a>empty</color>";
            Deepfall.Items.ItemStack gun = left ? inventory.Equipment.LeftHand : inventory.HeldWeapon;
            if (gun != null && gun.Broken)
            {
                state = "<color=#e06050>broken</color>";
            }
            else if (gun != null && gun.Condition < 0.995f)
            {
                state += $" <color=#9a9188>{Mathf.RoundToInt(gun.Condition * 100f)}%</color>";
            }

            return (left ? "Left " : "Right ") + state;
        }

        // Text is only rebuilt when a shown number changes, to avoid making garbage every frame.
        private string FirearmStatus()
        {
            if (firearm == null || !firearm.Active)
            {
                return string.Empty;
            }

            string state;
            if (firearm.Paired)
            {
                state = $"{PairSide(true)}   {PairSide(false)}\n<color=#9a9188>Powder and shot</color> {firearm.AmmunitionCarried}";
                return "\n" + state + (firearm.Notice != null ? $"    {firearm.Notice}" : string.Empty);
            }
            else if (firearm.IsLoaded)
            {
                state = firearm.Rounds > 1 ? $"<color=#b8e08a>Loaded ({firearm.Rounds} shots)</color>" : "<color=#b8e08a>Loaded</color>";
            }
            else if (firearm.CurrentStageName != null && (firearm.IsReloading || firearm.Reload.InProgress))
            {
                int stage = firearm.Reload.Stage + 1;
                state = $"<color=#e0c88a>{firearm.CurrentStageName} ({stage}/{firearm.Reload.StageCount})</color>";
            }
            else
            {
                state = firearm.AmmunitionCarried > 0 || firearm.Reload.InProgress ? $"<color=#e08a7a>Empty: hold {ControlKeys.Name("Reload")} to reload</color>" : "<color=#e08a7a>Empty</color>";
            }

            string line = $"\n{state}    <color=#9a9188>Powder and shot</color> {firearm.AmmunitionCarried}";
            string notice = firearm.Notice;
            return notice != null ? line + $"\n{notice}" : line;
        }

        private void UpdateNumbers()
        {
            // Rounded up, so any health left never reads as 0.
            int current = Mathf.CeilToInt(health.Model.Current);
            int max = Mathf.RoundToInt(health.Model.Max);
            bool bleedingNow = bleeding.IsBleeding, poisonedNow = Poisoned.Is(bleeding);
            if (current != _shownHealth || max != _shownMaxHealth || bleedingNow != _shownBleeding || poisonedNow != _shownPoisoned)
            {
                _shownHealth = current;
                _shownMaxHealth = max;
                _shownBleeding = bleedingNow;
                _shownPoisoned = poisonedNow;
                // What is wrong, and what helps, beside the bar rather than on it.
                _ailment.text = bleedingNow && poisonedNow ? "Bleeding and poisoned: use a bandage" : bleedingNow ? "Bleeding: use a bandage"
                    : poisonedNow ? "Poisoned: a bandage or potion cures it" : string.Empty;
                _healthBar.Words.text = $"{current} / {max}";
            }

            int energy = Mathf.FloorToInt(stamina.Model.Current);
            int maxEnergy = Mathf.RoundToInt(stamina.Model.Max);
            bool exhausted = stamina.Model.IsExhausted;
            if (energy != _shownStamina || maxEnergy != _shownMaxStamina || exhausted != _shownExhausted)
            {
                _shownStamina = energy;
                _shownMaxStamina = maxEnergy;
                _shownExhausted = exhausted;
                _staminaBar.Words.text = exhausted ? "Out of breath" : string.Empty;
            }

            int guard = Mathf.FloorToInt(combat.GuardMeter.Normalised * 100f);
            bool guardExhausted = combat.GuardMeter.IsExhausted;
            if (guard != _shownGuard || guardExhausted != _shownGuardExhausted)
            {
                _shownGuard = guard;
                _shownGuardExhausted = guardExhausted;
                _guardBar.Words.text = guardExhausted ? "Guard recovering" : string.Empty;
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            if (info.Amount > 0f)
            {
                _flash = Mathf.Min(maxFlashAlpha, Mathf.Max(_flash, 0.12f + info.Amount / 60f));
            }
        }

        private void OnBlockResolved(BlockOutcome outcome)
        {
            switch (outcome)
            {
                case BlockOutcome.PerfectBlock:
                    ShowBlockText("PERFECT BLOCK", PerfectBlockColour, 34);
                    break;
                case BlockOutcome.Blocked:
                    ShowBlockText("Blocked", BlockedColour, 24);
                    break;
                case BlockOutcome.GuardBroken:
                    ShowBlockText("Guard broken", GuardBrokenColour, 26);
                    break;
            }
        }

        /// <summary>Why a block failed, in a word or two (0.17.2). Comes after what became of the block, and takes its place.</summary>
        private void OnBlockFailed(BlockFault fault)
        {
            if (GameSettings.FightCues)
            {
                ShowBlockText(CounterRules.Words(fault), fault == BlockFault.JustEarly ? BlockedColour : GuardBrokenColour, 24);
            }
        }

        private void ShowBlockText(string text, Color colour, int size)
        {
            _blockText.text = text;
            _blockText.fontSize = Reading.Of(size);
            _blockText.color = colour;
            _blockTextTime = Time.unscaledTime;
        }
    }
}
