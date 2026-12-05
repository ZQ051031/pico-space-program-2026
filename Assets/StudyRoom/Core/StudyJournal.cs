using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace SpatialStudyRoom.Core
{
    public enum CardStatus { Unreviewed, Known, Unknown }

    [DataContract]
    public sealed class StudyJournal
    {
        public const int TaskCount = 4;
        public const int CardCount = 6;
        [DataMember(Name = "version")] private int version = 1;
        [DataMember(Name = "day")] private string day;
        [DataMember(Name = "tasks")] private bool[] tasks = new bool[TaskCount];
        [DataMember(Name = "cards")] private CardStatus[] cards = new CardStatus[CardCount];
        [DataMember(Name = "sessions")] private int sessions;
        [DataMember(Name = "focusSeconds")] private int focusSeconds;
        [DataMember(Name = "language")] private StudyLanguage language;
        [DataMember(Name = "ambient")] private bool ambient;

        public StudyJournal(string day) => this.day = day;
        public int Sessions => sessions;
        public int FocusSeconds => focusSeconds;
        public StudyLanguage Language { get => language; set => language = value; }
        public bool Ambient { get => ambient; set => ambient = value; }
        public bool IsTaskDone(int index) => tasks[index];
        public void ToggleTask(int index) => tasks[index] = !tasks[index];
        public CardStatus CardAt(int index) => cards[index];
        public void Mark(int index, CardStatus status) => cards[index] = status;
        public int Count(CardStatus status)
        {
            var count = 0;
            foreach (var card in cards)
                if (card == status) count++;
            return count;
        }

        public int NextPracticeCard(int after)
        {
            foreach (var status in PracticeOrder)
                for (var offset = 1; offset <= cards.Length; offset++)
                {
                    var index = (after + offset) % cards.Length;
                    if (cards[index] == status) return index;
                }
            return -1;
        }

        private static readonly CardStatus[] PracticeOrder = { CardStatus.Unreviewed, CardStatus.Unknown };

        public void CompleteFocus(int seconds)
        {
            if (seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            sessions = (int)Math.Min(int.MaxValue, 1L + sessions);
            focusSeconds = (int)Math.Min(int.MaxValue, (long)focusSeconds + seconds);
        }

        public bool StartDay(string currentDay)
        {
            if (day == currentDay) return false;
            day = currentDay;
            Array.Clear(tasks, 0, tasks.Length);
            return true;
        }

        public string Serialize()
        {
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(StudyJournal)).WriteObject(stream, this);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static StudyJournal Load(string json, string currentDay, string backup = null)
        {
            var journal = Read(json) ?? Read(backup) ?? new StudyJournal(currentDay);
            journal.StartDay(currentDay);
            return journal;
        }

        private static StudyJournal Read(string json)
        {
            if (!string.IsNullOrEmpty(json) && json.Length <= 4096)
            {
                try
                {
                    using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        var loaded = (StudyJournal)new DataContractJsonSerializer(typeof(StudyJournal)).ReadObject(stream);
                        if (loaded != null && loaded.version == 1 &&
                            DateTime.TryParseExact(loaded.day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) &&
                            loaded.tasks?.Length == TaskCount && loaded.cards?.Length == CardCount &&
                            loaded.sessions >= 0 && loaded.focusSeconds >= 0 &&
                            Enum.IsDefined(typeof(StudyLanguage), loaded.language) &&
                            Array.TrueForAll(loaded.cards, value => Enum.IsDefined(typeof(CardStatus), value)))
                            return loaded;
                    }
                }
                catch (SerializationException) { }
            }
            return null;
        }
    }
}
