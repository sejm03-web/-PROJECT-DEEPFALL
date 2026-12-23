using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Which model a weapon shows, for the player's own hands, the figure friends see, and what lies on the ground (0.6.16).</summary>
    public static class HeldModel
    {
        /// <summary>Shows one weapon of the kind held, and how well made it is.</summary>
        public static void Show(GameObject held, int look, int grade)
        {
            if (held.TryGetComponent(out PaintedModel painted))
            {
                painted.ShowLook(look);
                painted.ShowGrade(grade);
            }
        }

        /// <summary>Shows how well made an item is, if its model is a painted one.</summary>
        public static void ShowGrade(GameObject shown, int grade)
        {
            PaintedModel painted = shown.GetComponentInChildren<PaintedModel>(true);
            if (painted != null)
            {
                painted.ShowGrade(grade);
            }
        }
    }
}
