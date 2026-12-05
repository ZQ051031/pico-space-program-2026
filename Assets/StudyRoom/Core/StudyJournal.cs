using System;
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
        public int Count(CardStatus status) => Array.FindAll(cards, c => c == status).Length;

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

        public static StudyJournal Load(string json, string currentDay)
        {
            if (!string.IsNullOrEmpty(json) && json.Length <= 4096)
            {
                try
                {
                    using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        var loaded = (StudyJournal)new DataContractJsonSerializer(typeof(StudyJournal)).ReadObject(stream);
                        if (loaded != null && loaded.version == 1 &&
                            loaded.tasks?.Length == TaskCount && loaded.cards?.Length == CardCount &&
                            loaded.sessions >= 0 && loaded.focusSeconds >= 0 &&
                            Enum.IsDefined(typeof(StudyLanguage), loaded.language) &&
                            Array.TrueForAll(loaded.cards, value => Enum.IsDefined(typeof(CardStatus), value)))
                        {
                            loaded.StartDay(currentDay);
                            return loaded;
                        }
                    }
                }
                catch (SerializationException) { }
            }
            return new StudyJournal(currentDay);
        }
    }
}
