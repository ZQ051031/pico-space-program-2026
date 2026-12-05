using UnityEngine;

namespace SpatialStudyRoom
{
    public enum StudyAction
    {
        None, Task, Timer, Reset, Card, Known, Unknown, Ambient, Language, Exit, NextCard, ResetLayout,
        TaskMode, TaskPage, AddTask, DeleteTask, DeckPage, AddDeck, RenameDeck, DeleteDeck, CardPage,
        AddCard, EditCard, DeleteCard, TextConfirm, TextCancel, RenameTask, TimerPreset
    }

    public sealed class StudyHit : MonoBehaviour
    {
        public StudyAction Action;
        public int Index;
        public Transform MoveTarget;
    }
}
