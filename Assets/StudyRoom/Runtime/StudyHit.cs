using UnityEngine;

namespace SpatialStudyRoom
{
    public enum StudyAction { None, Task, Timer, Reset, Card, Known, Unknown, Ambient, Language, Exit }

    public sealed class StudyHit : MonoBehaviour
    {
        public StudyAction Action;
        public int Index;
        public Transform MoveTarget;
    }
}
