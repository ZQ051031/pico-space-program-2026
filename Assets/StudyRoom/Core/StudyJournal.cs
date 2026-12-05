using System;
using System.Collections.Generic;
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
        public const int MaxTasks = 20;
        public const int MaxDecks = 8;
        public const int MaxCards = 24;
        public const int MaxText = 80;
        [DataMember(Name = "version")] private int version = 2;
        [DataMember(Name = "day")] private string day;
        [DataMember(Name = "tasks")] private bool[] tasks = new bool[TaskCount];
        [DataMember(Name = "cards", EmitDefaultValue = false)] private CardStatus[] legacyCards;
        [DataMember(Name = "sessions")] private int sessions;
        [DataMember(Name = "focusSeconds")] private int focusSeconds;
        [DataMember(Name = "language")] private StudyLanguage language;
        [DataMember(Name = "ambient")] private bool ambient;
        [DataMember(Name = "personalTasks")] private List<PersonalTask> personalTasks = new List<PersonalTask>();
        [DataMember(Name = "decks")] private List<StudyDeck> decks = new List<StudyDeck>();
        [DataMember(Name = "timer")] private TimerCheckpoint checkpoint;
        [DataMember(Name = "knownToday", EmitDefaultValue = false)] private int knownToday;
        [DataMember(Name = "againToday", EmitDefaultValue = false)] private int againToday;

        public StudyJournal(string day)
        {
            this.day = day;
            AddStarter(null);
        }

        private void AddStarter(CardStatus[] statuses)
        {
            var deck = new StudyDeck(null);
            for (var i = 0; i < CardCount; i++)
            {
                var card = new StudyCard(i);
                if (statuses != null) card.Migrate(statuses[i]);
                deck.Add(card);
            }
            decks.Add(deck);
        }

        public int Sessions => sessions;
        public int FocusSeconds => focusSeconds;
        public int KnownToday => knownToday;
        public int AgainToday => againToday;
        public StudyLanguage Language { get => language; set => language = value; }
        public bool Ambient { get => ambient; set => ambient = value; }
        public bool IsTaskDone(int index) => tasks[index];
        public void ToggleTask(int index) => tasks[index] = !tasks[index];
        public string Day => day;
        public IReadOnlyList<PersonalTask> PersonalTasks => personalTasks;
        public IReadOnlyList<StudyDeck> Decks => decks;
        internal static bool ValidText(string text) => !string.IsNullOrWhiteSpace(text) && text.Length <= MaxText;

        public bool AddTask(string title)
        {
            title = title?.Trim();
            if (!ValidText(title) || personalTasks.Count >= MaxTasks) return false;
            personalTasks.Add(new PersonalTask(title));
            return true;
        }

        public bool ToggleTask(PersonalTask task)
        {
            if (!personalTasks.Contains(task)) return false;
            task.Toggle();
            return true;
        }

        public bool RenameTask(PersonalTask task, string title)
        {
            title = title?.Trim();
            if (!ValidText(title) || !personalTasks.Contains(task)) return false;
            task.Rename(title);
            return true;
        }

        public bool DeleteTask(PersonalTask task, bool confirmed) => confirmed && personalTasks.Remove(task);

        public StudyDeck CreateDeck(string name)
        {
            name = name?.Trim();
            if (!ValidText(name) || decks.Count >= MaxDecks) return null;
            var deck = new StudyDeck(name);
            decks.Add(deck);
            return deck;
        }

        public bool RenameDeck(StudyDeck deck, string name)
        {
            name = name?.Trim();
            if (!ValidText(name) || !decks.Contains(deck)) return false;
            deck.Rename(name);
            return true;
        }

        public bool DeleteDeck(StudyDeck deck) => decks.Remove(deck);

        public bool AddCard(StudyDeck deck, string front, string back)
        {
            front = front?.Trim();
            back = back?.Trim();
            if (!ValidText(front) || !ValidText(back) || !decks.Contains(deck) || deck.Cards.Count >= MaxCards)
                return false;
            deck.Add(new StudyCard(-1, front, back));
            return true;
        }

        public bool EditCard(StudyDeck deck, StudyCard card, string front, string back)
        {
            front = front?.Trim();
            back = back?.Trim();
            if (!ValidText(front) || !ValidText(back) || !ContainsCard(deck, card)) return false;
            card.Edit(front, back);
            return true;
        }

        private bool ContainsCard(StudyDeck deck, StudyCard card)
        {
            if (!decks.Contains(deck)) return false;
            foreach (var entry in deck.Cards)
                if (entry == card) return true;
            return false;
        }

        public bool DeleteCard(StudyDeck deck, StudyCard card) => decks.Contains(deck) && deck.Delete(card);
        public bool ReviewCard(StudyDeck deck, StudyCard card, bool known, bool answerVisible)
        {
            if (!ContainsCard(deck, card) || !card.Review(known, day, answerVisible)) return false;
            if (known) knownToday = (int)Math.Min(int.MaxValue, knownToday + 1L);
            else againToday = (int)Math.Min(int.MaxValue, againToday + 1L);
            return true;
        }

        public ReviewQueue GetReviewQueue()
        {
            var count = 0;
            var deckIndex = -1;
            StudyCard candidate = null;
            string nextDate = null;
            for (var i = 0; i < decks.Count; i++)
            {
                var deck = decks[i];
                count += deck.DueCount(day);
                var next = deck.NextDue(day);
                if (next != null && next.ComesBefore(candidate))
                {
                    candidate = next;
                    deckIndex = i;
                }
                var date = deck.NextFutureDate(day);
                if (date != null && (nextDate == null || string.CompareOrdinal(date, nextDate) < 0))
                    nextDate = date;
            }
            return new ReviewQueue(count, nextDate, deckIndex, candidate);
        }

        public void SaveTimer(FocusTimer timer, double now, DateTime utc) => checkpoint = timer.Capture(now, utc);

        public void RestoreTimer(FocusTimer timer, double now, DateTime utc)
        {
            if (checkpoint == null) return;
            if (timer.Restore(checkpoint, now, utc)) CompleteFocus(timer.FocusSeconds);
            SaveTimer(timer, now, utc);
        }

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
            knownToday = againToday = 0;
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
            if (!string.IsNullOrEmpty(json) && json.Length <= 262144)
            {
                try
                {
                    using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        var loaded = (StudyJournal)new DataContractJsonSerializer(typeof(StudyJournal)).ReadObject(stream);
                        if (loaded != null && LocalDate.Parse(loaded.day, out _) && loaded.tasks?.Length == TaskCount &&
                            loaded.sessions >= 0 && loaded.focusSeconds >= 0 && loaded.knownToday >= 0 && loaded.againToday >= 0 &&
                            Enum.IsDefined(typeof(StudyLanguage), loaded.language))
                        {
                            if (loaded.version == 1 && loaded.legacyCards?.Length == CardCount &&
                                Array.TrueForAll(loaded.legacyCards, value => Enum.IsDefined(typeof(CardStatus), value)))
                            {
                                loaded.version = 2;
                                loaded.personalTasks = new List<PersonalTask>();
                                loaded.decks = new List<StudyDeck>();
                                loaded.AddStarter(loaded.legacyCards);
                                loaded.legacyCards = null;
                            }
                            if (loaded.version == 2 &&
                                loaded.personalTasks != null && loaded.personalTasks.Count <= MaxTasks &&
                                loaded.personalTasks.TrueForAll(task => task != null && ValidText(task.Title)) &&
                                loaded.decks != null && loaded.decks.Count <= MaxDecks &&
                                loaded.decks.TrueForAll(deck => deck != null && deck.Valid) &&
                                (loaded.checkpoint == null || loaded.checkpoint.Valid))
                                return loaded;
                        }
                    }
                }
                catch (SerializationException) { }
            }
            return null;
        }
    }
}
