using System;

namespace SpatialStudyRoom.Core
{
    public static class StudyLayout
    {
        public const float PanelHeight = 0.44f;
        public const float CardHeight = 0.144f;
        public const float DeckToolbarY = 0.531f;
        public const float ReviewToolbarY = -0.010f;
        public const float GradeToolbarY = -0.54f;

        public static float ClampDragHeight(float centerY, bool card)
        {
            const float gap = 0.006f;
            const float deckToolbarHalfHeight = 0.051f / 2;
            const float reviewToolbarHalfHeight = 0.058f / 2;
            const float gradeToolbarHalfHeight = 0.070f / 2;
            var halfHeight = (card ? CardHeight : PanelHeight) / 2;
            var bottom = card ? GradeToolbarY + gradeToolbarHalfHeight : ReviewToolbarY + reviewToolbarHalfHeight;
            var top = card ? ReviewToolbarY - reviewToolbarHalfHeight : DeckToolbarY - deckToolbarHalfHeight;
            return Math.Max(bottom + gap + halfHeight, Math.Min(top - gap - halfHeight, centerY));
        }
    }
}
