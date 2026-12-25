using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// The left hand throwing (0.15.2): down for the thing, up beside the head with the wrist laid back, then over and
    /// through with the fingers opening. Seen from the eyes; friends' arms turn their hands the same way.
    /// </summary>
    public static class ThrowMotion
    {
        /// <summary>The thing is in the hand from here on, as far through drawing back.</summary>
        public const float Taken = 0.24f;

        private static HandHold Low(ItemGrip grip) => new HandHold
        {
            Place = new Vector3(-0.23f, -0.36f, 0.26f),
            Thumb = grip == ItemGrip.Palm ? new Vector3(0.9f, 0.4f, 0.1f) : grip == ItemGrip.Spear ? new Vector3(0.1f, -0.2f, -1f) : new Vector3(0.25f, 0.9f, 0.2f),
            Along = grip == ItemGrip.Spear ? new Vector3(0.1f, 1f, 0.1f) : new Vector3(0.1f, 0.1f, 1f),
        };

        private static HandHold Back(ItemGrip grip) => new HandHold
        {
            // Something long is held lower, so its head or blade is in sight.
            Place = new Vector3(-0.245f, grip == ItemGrip.Spear ? 0.06f : grip == ItemGrip.Handle ? -0.045f : 0.045f, grip == ItemGrip.Handle ? 0.38f : 0.34f),
            Thumb = grip == ItemGrip.Palm ? new Vector3(1f, 0.1f, -0.15f) : grip == ItemGrip.Spear ? new Vector3(-0.12f, 0.1f, -1f) : new Vector3(0.34f, 0.74f, -0.5f),
            Along = grip == ItemGrip.Palm ? new Vector3(0.12f, 1.9f, -0.55f) : grip == ItemGrip.Spear ? new Vector3(0.2f, 1.6f, 0.1f) : new Vector3(0.1f, 1.1f, 1.5f),
        };

        private static HandHold Gone(ItemGrip grip) => new HandHold
        {
            Place = new Vector3(-0.06f, 0.02f, 0.62f),
            Thumb = grip == ItemGrip.Palm ? new Vector3(1f, 0.15f, 0.05f) : grip == ItemGrip.Spear ? new Vector3(0.35f, 0.75f, -0.55f) : new Vector3(0.45f, 0.9f, 0.1f),
            Along = grip == ItemGrip.Spear ? new Vector3(0.1f, 0.8f, 1.3f) : new Vector3(0.1f, 0.1f, 1.6f),
        };

        private static HandHold Through => new HandHold
        {
            Place = new Vector3(0.05f, -0.2f, 0.5f),
            Thumb = new Vector3(0.75f, 0.45f, 0.5f),
            Along = new Vector3(0.25f, -0.9f, 0.9f),
        };

        /// <summary>When a bomb's fuse is touched to the match, as far through drawing back.</summary>
        public static float LitAt => MoveBook.Find(WeaponVisual.Fists, MoveKind.LightBomb) is Move move ? move.Mark(1) : 0.36f;

        /// <summary>Whether bombs have movements of their own.</summary>
        public static bool IsDrawn => MoveBook.Find(WeaponVisual.Fists, MoveKind.LightBomb) != null && MoveBook.Find(WeaponVisual.Fists, MoveKind.ThrowBomb) != null;

        /// <summary>How much further back friends see the arm drawn, to be read from across a room. The thrower's own has to stay in view.</summary>
        public static Vector3 Larger(bool loose, float t) =>
            new Vector3(-0.07f, 0.05f, -0.3f) * (loose ? 1f - Mathf.SmoothStep(0f, 1f, t / 0.16f) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LitAt, 1f, t)));

        /// <summary>How far the trunk is turned for a bomb, in degrees to the right.</summary>
        public static float Trunk(bool bomb, bool loose, float t) => bomb && MoveBook.Find(WeaponVisual.Fists, loose ? MoveKind.ThrowBomb : MoveKind.LightBomb) is Move move ? move.At(t).trunk : 0f;

        /// <summary>A bomb: down for it, its fuse to the match at the belt, and up behind the head, spitting.</summary>
        private static bool Bomb(MoveKind kind, float t, out HandHold hold, out float sure)
        {
            Move move = MoveBook.Find(WeaponVisual.Fists, kind);
            (hold, sure) = (default, 0f);
            if (move == null)
            {
                return false;
            }

            MoveMoment now = move.At(t);
            hold = new HandHold { Place = now.left, Thumb = now.leftThumb, Along = now.leftAlong, Fist = now.leftFist, Elbow = now.leftElbow, Sure = 1f };
            sure = now.leftSure;
            return true;
        }

        /// <summary>Drawing back, 0 to 1, and how far the hand has left what it was doing.</summary>
        public static HandHold Draw(ItemGrip grip, bool bomb, float t, out float sure)
        {
            if (bomb && Bomb(MoveKind.LightBomb, t, out HandHold lighting, out sure))
            {
                lighting.Thing = HeldThing.Item;
                lighting.Fist = lighting.Fitted = 1f;
                return lighting;
            }

            sure = Mathf.SmoothStep(0f, 1f, t / Taken);
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Taken * 0.8f, 0.92f, t));
            HandHold hold = HandHold.Lerp(Low(grip), Back(grip), up);
            hold.Place += new Vector3(-0.03f, 0f, 0.07f) * Mathf.Sin(up * Mathf.PI);
            hold.Thing = HeldThing.Item;
            hold.Fist = hold.Fitted = 1f;
            return hold;
        }

        public static HandHold Draw(ItemGrip grip, float t, out float sure) => Draw(grip, false, t, out sure);

        public static HandHold Loose(ItemGrip grip, float t, out float sure) => Loose(grip, false, t, out sure);

        /// <summary>From letting go, 0 to 1, to the arm coming back.</summary>
        public static HandHold Loose(ItemGrip grip, bool bomb, float t, out float sure)
        {
            if (bomb && Bomb(MoveKind.ThrowBomb, t, out HandHold thrown, out sure))
            {
                return thrown;
            }

            sure = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t));
            float over = Mathf.InverseLerp(0f, 0.26f, t);
            HandHold hold = HandHold.Lerp(Back(grip), Gone(grip), 1f - (1f - over) * (1f - over));
            hold.Place += new Vector3(0.02f, 0.05f, 0f) * Mathf.Sin(over * Mathf.PI);
            hold = HandHold.Lerp(hold, Through, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.62f, t)));
            // The fingers fly open as it leaves them, and then curl a little again.
            hold.Fist = Mathf.Lerp(Mathf.Lerp(0.7f, 0.1f, Mathf.InverseLerp(0f, 0.12f, t)), 0.36f, Mathf.InverseLerp(0.3f, 0.8f, t));
            return hold;
        }
    }
}
