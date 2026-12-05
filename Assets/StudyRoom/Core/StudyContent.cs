using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;

namespace SpatialStudyRoom.Core
{
    internal static class LocalDate
    {
        internal static string Key(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        internal static bool Parse(string value, out DateTime date) =>
            DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    [DataContract]
    public sealed class PersonalTask
    {
        [DataMember] public string Title { get; private set; }
        [DataMember] public bool Done { get; private set; }

        internal PersonalTask(string title) => Title = title;
        internal void Toggle() => Done = !Done;
        internal void Rename(string title) => Title = title;
    }

    [DataContract]
    public sealed class StudyCard
    {
        private static readonly int[] Intervals = { 1, 3, 7, 14, 30 };
        [DataMember] private int templateIndex;
        [DataMember] private string front;
        [DataMember] private string back;
        [DataMember] private int level;
        [DataMember] private string due;
        [DataMember] public CardStatus Status { get; private set; }

        internal StudyCard(int templateIndex, string front = null, string back = null)
        {
            this.templateIndex = templateIndex;
            this.front = front;
            this.back = back;
        }

        public string Front(StudyLanguage language) => front ??
            StudyText.Pick(language, StudyText.FrontZh[templateIndex], StudyText.FrontEn[templateIndex]);
        public string Back(StudyLanguage language) => back ??
            StudyText.Pick(language, StudyText.BackZh[templateIndex], StudyText.BackEn[templateIndex]);
        public string DueDate => due;
        public bool IsDue(string today) => due == null || string.CompareOrdinal(due, today) <= 0;
        public bool CanGrade(string today, bool answerVisible) => answerVisible && IsDue(today);

        internal bool ComesBefore(StudyCard other) => other == null || due != null &&
            (other.due == null || string.CompareOrdinal(due, other.due) < 0);

        internal bool Valid => (templateIndex >= 0 && templateIndex < StudyJournal.CardCount && front == null && back == null ||
            templateIndex == -1 && StudyJournal.ValidText(front) && StudyJournal.ValidText(back)) &&
            Enum.IsDefined(typeof(CardStatus), Status) && level >= 0 && level <= Intervals.Length &&
            (due == null || LocalDate.Parse(due, out _));

        internal void Edit(string newFront, string newBack)
        {
            templateIndex = -1;
            front = newFront;
            back = newBack;
            Status = CardStatus.Unreviewed;
            due = null;
            level = 0;
        }

        internal void Migrate(CardStatus status) => Status = status;

        internal bool Review(bool known, string today, bool answerVisible)
        {
            if (!CanGrade(today, answerVisible) || !LocalDate.Parse(today, out var date)) return false;
            var interval = known ? Intervals[Math.Min(level, Intervals.Length - 1)] : 1;
            level = known ? Math.Min(level + 1, Intervals.Length) : 0;
            Status = known ? CardStatus.Known : CardStatus.Unknown;
            due = LocalDate.Key(date.AddDays(Math.Min(interval, (DateTime.MaxValue.Date - date).Days)));
            return true;
        }
    }

    [DataContract]
    public sealed class StudyDeck
    {
        [DataMember] private string name;
        [DataMember] private List<StudyCard> cards = new List<StudyCard>();
        internal StudyDeck(string name) => this.name = name;
        public string Name(StudyLanguage language) => name ?? StudyText.Pick(language, "入门卡组", "Starter deck");
        public IReadOnlyList<StudyCard> Cards => cards;
        internal bool Valid => (name == null || StudyJournal.ValidText(name)) && cards != null &&
            cards.Count <= StudyJournal.MaxCards && cards.TrueForAll(card => card != null && card.Valid);

        internal void Rename(string title) => name = title;
        internal void Add(StudyCard card) => cards.Add(card);
        internal bool Delete(StudyCard card) => cards.Remove(card);
        public int DueCount(string day)
        {
            var count = 0;
            foreach (var card in cards)
                if (card.IsDue(day)) count++;
            return count;
        }

        public StudyCard NextDue(string day)
        {
            StudyCard next = null;
            foreach (var card in cards)
                if (card.IsDue(day) && card.ComesBefore(next))
                    next = card;
            return next;
        }

        public string NextFutureDate(string day)
        {
            string earliest = null;
            foreach (var card in cards)
                if (!card.IsDue(day) && (earliest == null || string.CompareOrdinal(card.DueDate, earliest) < 0))
                    earliest = card.DueDate;
            return earliest;
        }
    }

    public readonly struct ReviewQueue
    {
        public int DueCount { get; }
        public string NextFutureDate { get; }
        public int DeckIndex { get; }
        public StudyCard Card { get; }

        internal ReviewQueue(int dueCount, string nextFutureDate, int deckIndex, StudyCard card)
        {
            DueCount = dueCount;
            NextFutureDate = nextFutureDate;
            DeckIndex = deckIndex;
            Card = card;
        }
    }
}
