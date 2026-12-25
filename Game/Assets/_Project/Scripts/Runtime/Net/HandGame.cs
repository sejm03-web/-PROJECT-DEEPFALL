using System.IO;
using Deepfall.Audio;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Net
{
    /// <summary>
    /// Rock, paper, scissors between two players (0.14.10): asked for from the gesture wheel, looking at a friend. They
    /// answer with Y or N, both choose with J, K or L, and on the count of three every screen shows the hands and who won.
    /// </summary>
    public sealed class HandGame : MonoBehaviour
    {
        public const float Within = 6f;
        private const float Beat = 0.5f;
        private const float ShownFor = 7f;
        private const byte Ask = 0;
        private const byte Yes = 1;
        private const byte No = 2;
        private const byte Pick = 3;

        private HandMatches _matches;
        private HandNews _news;
        private float _since;
        private bool _any;
        private HandShape _mine;
        private int _beats;

        /// <summary>The latest news, for tests of two players.</summary>
        public HandNews News => _news;

        /// <summary>How many results have been shown here.</summary>
        public int Results { get; private set; }

        private void Awake() => _matches = new HandMatches(Spread, most => Random.Range(0, most));

        private void OnEnable() => CoopLink.On(CoopMessage.Hands, OnMessage);

        private void OnDisable() => CoopLink.Off(CoopMessage.Hands, OnMessage);

        /// <summary>The friend being looked at, near enough to play, or null.</summary>
        public static CoopAvatar Facing()
        {
            Camera view = Camera.main;
            CoopAvatar best = null;
            float closest = 25f;
            foreach (CoopAvatar each in CoopAvatar.All)
            {
                if (view == null || each == null || each.OwnerClientId == CoopLink.LocalId || !each.IsStanding)
                {
                    continue;
                }

                Vector3 way = each.transform.position + Vector3.up * 1.2f - view.transform.position;
                float off = Vector3.Angle(view.transform.forward, way);
                if (way.magnitude <= Within && off < closest)
                {
                    (best, closest) = (each, off);
                }
            }

            return best;
        }

        public void Challenge(CoopAvatar friend)
        {
            if (friend != null)
            {
                Say(Ask, friend.OwnerClientId);
            }
        }

        public void Reply(bool yes) => Say(yes ? Yes : No, 0);

        public void Choose(HandShape hand)
        {
            _mine = hand;
            GameAudio.Play2D(Sound.UiClick, 0.6f);
            Say(Pick, (ulong)hand);
        }

        // ------------------------------------------------------------------ To the host, and back to everyone

        private void Say(byte what, ulong about)
        {
            if (!CoopSession.Active)
            {
                return;
            }

            if (CoopSession.IsHost)
            {
                Hear(CoopLink.LocalId, what, about);
                return;
            }

            CoopLink.Send(CoopMessage.Hands, CoopCodec.Write(writer =>
            {
                writer.Write(what);
                writer.Write(about);
            }));
        }

        private void Hear(ulong player, byte what, ulong about)
        {
            float now = Time.unscaledTime;
            switch (what)
            {
                case Ask:
                    CoopAvatar other = CoopAvatar.Of(about);
                    if (other != null && other.IsStanding)
                    {
                        _matches.Ask(player, about, now);
                    }

                    break;
                case Yes:
                case No:
                    _matches.Answer(player, what == Yes, now);
                    break;
                case Pick:
                    _matches.Pick(player, (HandShape)about, now);
                    break;
            }
        }

        private void Spread(HandNews news)
        {
            CoopLink.Send(CoopMessage.Hands, Pack(news));
            Tell(news);
        }

        public static byte[] Pack(HandNews news) => CoopCodec.Write(writer =>
        {
            writer.Write((byte)news.Step);
            writer.Write(news.Asker);
            writer.Write(news.Other);
            writer.Write((byte)news.AskerHand);
            writer.Write((byte)news.OtherHand);
        });

        public static HandNews Unpack(byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            return new HandNews
            {
                Step = (HandStep)reader.ReadByte(),
                Asker = reader.ReadUInt64(),
                Other = reader.ReadUInt64(),
                AskerHand = (HandShape)reader.ReadByte(),
                OtherHand = (HandShape)reader.ReadByte(),
            };
        }

        private void OnMessage(ulong sender, byte[] data)
        {
            if (!CoopSession.IsHost)
            {
                Tell(Unpack(data));
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            Hear(sender, reader.ReadByte(), reader.ReadUInt64());
        }

        private void Tell(HandNews news)
        {
            // Two other players' questions and refusals are their own business; everyone sees the hands.
            if (news.Step != HandStep.Shown && !Playing(news))
            {
                return;
            }

            _news = news;
            _any = true;
            _since = 0f;
            _beats = 0;
            _mine = HandShape.None;
            if (news.Step == HandStep.Asked || news.Step == HandStep.Choose)
            {
                GameAudio.Play2D(Sound.UiClick, 0.8f);
            }

            if (news.Step == HandStep.Shown)
            {
                Results++;
                if (Playing(news))
                {
                    HandShape hand = news.Asker == CoopLink.LocalId ? news.AskerHand : news.OtherHand;
                    CoopAvatar mine = CoopAvatar.Of(CoopLink.LocalId);
                    if (mine != null)
                    {
                        mine.Gesture((FigureAct)((int)FigureAct.ShowRock + (int)hand - 1));
                    }
                }
            }
        }

        private static bool Playing(HandNews news) => news.Asker == CoopLink.LocalId || news.Other == CoopLink.LocalId;

        // ------------------------------------------------------------------ On screen

        private bool Waiting => _any && (_news.Step == HandStep.Asked ? _since < HandMatches.AnswerTime + 1f
            : _news.Step == HandStep.Choose ? _since < HandMatches.ChooseTime + 1f
            : _news.Step == HandStep.Shown ? _since < ShownFor : _since < 4f);

        private void Update()
        {
            if (!CoopSession.Active)
            {
                _any = false;
                return;
            }

            _since += Time.unscaledDeltaTime;
            if (CoopSession.IsHost)
            {
                _matches.Pass(Time.unscaledTime, IsHere);
            }

            if (_any && _news.Step == HandStep.Shown && _beats < 4 && _since >= _beats * Beat)
            {
                _beats++;
                GameAudio.Play2D(_beats < 4 ? Sound.UiClick : HandMatches.Compare(_news.AskerHand, _news.OtherHand) == 0 ? Sound.UiDenied : Sound.Chime, 0.7f);
            }

            Keyboard keys = Keyboard.current;
            if (keys == null || !Waiting || !Playing(_news))
            {
                return;
            }

            if (_news.Step == HandStep.Asked && _news.Other == CoopLink.LocalId)
            {
                if (keys.yKey.wasPressedThisFrame || keys.nKey.wasPressedThisFrame)
                {
                    Reply(keys.yKey.wasPressedThisFrame);
                }
            }
            else if (_news.Step == HandStep.Choose && _mine == HandShape.None)
            {
                if (keys.jKey.wasPressedThisFrame)
                {
                    Choose(HandShape.Rock);
                }
                else if (keys.kKey.wasPressedThisFrame)
                {
                    Choose(HandShape.Paper);
                }
                else if (keys.lKey.wasPressedThisFrame)
                {
                    Choose(HandShape.Scissors);
                }
            }
        }

        private static bool IsHere(ulong player)
        {
            CoopAvatar avatar = CoopAvatar.Of(player);
            return avatar != null && avatar.IsStanding;
        }

        private static string Name(ulong player)
        {
            CoopAvatar avatar = CoopAvatar.Of(player);
            string name = avatar != null ? avatar.PlayerName : "A friend";
            return $"<color=#{ColorUtility.ToHtmlStringRGB(CoopAvatar.BrightFor(player))}>{name}</color>";
        }

        /// <summary>The announcement, such as "Tom's rock beats Ben's scissors." and "Tom wins!".</summary>
        public static (string title, string line) Result(HandNews news, string asker, string other)
        {
            int won = HandMatches.Compare(news.AskerHand, news.OtherHand);
            if (won == 0)
            {
                return ("A draw!", $"{asker} and {other} both chose {news.AskerHand.ToString().ToLowerInvariant()}. Again!");
            }

            (string winner, HandShape best) = won > 0 ? (asker, news.AskerHand) : (other, news.OtherHand);
            (string loser, HandShape worst) = won > 0 ? (other, news.OtherHand) : (asker, news.AskerHand);
            string verb = best == HandShape.Scissors ? "beat" : "beats";
            return ($"{winner} wins!", $"{winner}'s {best.ToString().ToLowerInvariant()} {verb} {loser}'s {worst.ToString().ToLowerInvariant()}.");
        }

        private void LateUpdate()
        {
            if (Waiting)
            {
                (string title, string line) = Words();
                Moments.Banner(title, line);
            }
        }

        private (string, string) Words()
        {
            bool asked = _news.Other == CoopLink.LocalId;
            string friend = Name(asked ? _news.Asker : _news.Other);
            switch (_news.Step)
            {
                case HandStep.Asked:
                    return ("Rock, paper, scissors", asked ? $"{friend} challenges you.   <color=#d9b45a>Y</color> accept   <color=#d9b45a>N</color> decline" : $"Waiting for {friend} to answer...");
                case HandStep.Choose:
                    return ("Choose your hand", _mine == HandShape.None ? "<color=#d9b45a>J</color> rock     <color=#d9b45a>K</color> paper     <color=#d9b45a>L</color> scissors" : $"You chose {_mine.ToString().ToLowerInvariant()}. Waiting for {friend}...");
                case HandStep.Shown:
                    if (_since < Beat * 3f)
                    {
                        return (_since < Beat ? "Rock..." : _since < Beat * 2f ? "Paper..." : "Scissors...", $"{Name(_news.Asker)} against {Name(_news.Other)}");
                    }

                    return Result(_news, Name(_news.Asker), Name(_news.Other));
                case HandStep.Refused:
                    return ("Rock, paper, scissors", asked ? "You declined." : $"{friend} declined.");
                case HandStep.Busy:
                    return ("Rock, paper, scissors", "One of you is already playing.");
                case HandStep.Unanswered:
                    return ("Rock, paper, scissors", asked ? "The challenge has lapsed." : $"{friend} didn't answer.");
                default:
                    return ("Rock, paper, scissors", "The game is off: someone has gone.");
            }
        }
    }
}
