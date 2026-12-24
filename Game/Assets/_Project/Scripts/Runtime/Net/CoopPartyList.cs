using System.Collections.Generic;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// The party list (5.6): everyone in the session down the left of the screen, in their own colour, with their
    /// health, or whether they are down, dead, or somewhere else (in the hub while you are below, or the other way).
    /// </summary>
    public sealed class CoopPartyList : MonoBehaviour
    {
        private const float Width = 230f;
        private const float RowHeight = 34f;

        private readonly List<CoopAvatar> _rows = new List<CoopAvatar>();
        private GUIStyle _name;
        private GUIStyle _status;

        /// <summary>What to show beside a player instead of their health, or null to show their health.</summary>
        public static string StatusOf(bool here, int place, byte state)
        {
            if (!here)
            {
                return place == CoopPlace.Hub ? "in the hub" : "below";
            }

            return state == CoopAvatar.StateDown ? "DOWN"
                : state == CoopAvatar.StateDead ? "dead"
                : null;
        }

        private void OnGUI()
        {
            if (!CoopSession.Active || CoopAvatar.All.Count == 0)
            {
                return;
            }

            _name ??= new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(15, UiTheme.Unit), fontStyle = FontStyle.Bold };
            _status ??= new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(13, UiTheme.Unit), alignment = TextAnchor.MiddleRight };

            _rows.Clear();
            foreach (CoopAvatar avatar in CoopAvatar.All)
            {
                if (avatar != null)
                {
                    _rows.Add(avatar);
                }
            }

            _rows.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            float x = UiTheme.SafeMargin;
            float y = Screen.height * 0.3f;
            UiTheme.Plate(new Rect(x - UiTheme.U(8f), y - UiTheme.U(8f), UiTheme.U(Width) + UiTheme.U(16f), _rows.Count * UiTheme.U(RowHeight) + UiTheme.U(12f)));
            foreach (CoopAvatar avatar in _rows)
            {
                Color colour = CoopAvatar.ColourFor(avatar.OwnerClientId);
                GUI.color = colour;
                GUI.DrawTexture(new Rect(x, y + UiTheme.U(3f), UiTheme.U(6f), UiTheme.U(RowHeight) - UiTheme.U(10f)), Texture2D.whiteTexture);
                GUI.color = Color.Lerp(colour, Color.white, 0.6f);
                string name = string.IsNullOrEmpty(avatar.PlayerName) ? "Player" : avatar.PlayerName;
                GUI.Label(new Rect(x + UiTheme.U(12f), y, UiTheme.U(Width) - UiTheme.U(12f), UiTheme.U(20f)), avatar.IsOwner ? $"{name} (you)" : name, _name);

                bool here = avatar.IsOwner || avatar.IsHere;
                string status = StatusOf(here, avatar.Place, avatar.State);
                if (status != null)
                {
                    GUI.color = avatar.State == CoopAvatar.StateDown && here ? new Color(1f, 0.45f, 0.35f) : new Color(0.8f, 0.8f, 0.8f);
                    GUI.Label(new Rect(x + UiTheme.U(12f), y, UiTheme.U(Width) - UiTheme.U(12f), UiTheme.U(20f)), status, _status);
                }
                else
                {
                    float share = avatar.HealthShare;
                    GUI.color = new Color(0f, 0f, 0f, 0.6f);
                    GUI.DrawTexture(new Rect(x + UiTheme.U(12f), y + UiTheme.U(21f), UiTheme.U(Width) - UiTheme.U(12f), UiTheme.U(6f)), Texture2D.whiteTexture);
                    GUI.color = Color.Lerp(new Color(0.75f, 0.15f, 0.12f), new Color(0.35f, 0.75f, 0.3f), share);
                    GUI.DrawTexture(new Rect(x + UiTheme.U(12f), y + UiTheme.U(21f), (UiTheme.U(Width) - UiTheme.U(12f)) * share, UiTheme.U(6f)), Texture2D.whiteTexture);
                }

                CoopAvatar.BlessingMarks(new Vector2(x + UiTheme.U(Width) + UiTheme.U(14f), y + UiTheme.U(12f)), avatar.Blessings, false);
                y += UiTheme.U(RowHeight);
            }

            GUI.color = Color.white;
        }
    }
}
