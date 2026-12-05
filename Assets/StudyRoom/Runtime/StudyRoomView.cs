using System;
using System.Globalization;
using SpatialStudyRoom.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpatialStudyRoom
{
    public sealed class StudyRoomView : MonoBehaviour
    {
        [Serializable]
        public sealed class Caption
        {
            public Text Label;
            public string Zh;
            public string En;
        }

        private const string SaveKey = "study-room-journal-v1";
        private const string BackupKey = SaveKey + "-backup";
        public Caption[] Captions;
        public Text[] Tasks;
        public Text[] TaskRenameLabels;
        public Text[] TaskDeleteLabels;
        public Text TaskModeLabel;
        public Text TaskPageLabel;
        public Text[] CardFront;
        public Text[] CardBack;
        public Text[] CardBadges;
        public Transform[] CardFaces;
        public Transform[] RingSegments;
        public AudioSource[] AmbientSources;
        public Text TimerLabel;
        public Text PhaseLabel;
        public Text StartLabel;
        public Text PresetLabel;
        public Text StatsLabel;
        public Text ReviewLabel;
        public Text SelectionLabel;
        public Text NextLabel;
        public Text DeckLabel;
        public Text CardPageLabel;
        public Text[] MarkLabels;
        public Text AmbientLabel;
        public GameObject TextDialog;
        public Text DialogTitle;
        public Text DialogValue;

        private StudyJournal journal;
        private string previousSave;
        private readonly FocusTimer timer = new FocusTimer();
        private readonly bool[] reversed = new bool[StudyJournal.CardCount];
        private readonly float[] angles = new float[StudyJournal.CardCount];
        private StudyCard selectedCard;
        private int selectedSlot = -1;
        private bool AnswerVisible => selectedSlot >= 0 && reversed[selectedSlot] && angles[selectedSlot] == 180f;
        private StudyDeck Deck => deckIndex < journal.Decks.Count ? journal.Decks[deckIndex] : null;
        private int deckIndex;
        private int cardPage;
        private int taskPage;
        private bool personal;
        private PersonalTask editingTask;
        private StudyAction editing;
        private string entry;
        private string draftFront;
        private bool enteringBack;
        private TouchScreenKeyboard nativeKeyboard;
        private Keyboard physicalKeyboard;
        private bool ConfirmingDelete => editing == StudyAction.DeleteDeck || editing == StudyAction.DeleteCard ||
            editing == StudyAction.DeleteTask;
        private int lastSecond = -1;
        private int visibleSegments = -1;
        private double nextDayCheck;

        private static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        private string Say(string zh, string en) => StudyText.Pick(journal.Language, zh, en);

        private void Start()
        {
            journal = StudyJournal.Load(PlayerPrefs.GetString(SaveKey), Today(), PlayerPrefs.GetString(BackupKey));
            previousSave = journal.Serialize();
            journal.RestoreTimer(timer, Time.realtimeSinceStartupAsDouble, DateTime.UtcNow);
            TextDialog.SetActive(false);
            Save();
            ApplyAmbient();
            Refresh();
        }

        private void Update()
        {
            if (journal == null) return;
            var now = Time.realtimeSinceStartupAsDouble;
            Tick(now);
            UpdateEntry();
            for (var i = 0; i < angles.Length; i++)
            {
                var target = reversed[i] ? 180f : 0f;
                if (angles[i] == target) continue;
                angles[i] = Mathf.MoveTowards(angles[i], target, 660f * Time.unscaledDeltaTime);
                CardFaces[i].localRotation = Quaternion.Euler(0f, angles[i], 0f);
                if (i == selectedSlot && angles[i] == 180f) UpdateGradeControls();
            }
            if (now < nextDayCheck) return;
            nextDayCheck = now + 15;
            if (journal.StartDay(Today()))
            {
                Save();
                Refresh();
            }
        }

        private void Tick(double now)
        {
            var previous = timer.Phase;
            if (timer.Advance(now)) journal.CompleteFocus(timer.FocusSeconds);
            if (timer.Phase != previous)
            {
                SaveTimer(now);
                UpdateSummary();
                UpdateTimerControls();
            }
            UpdateTimer(now);
        }

        public void Act(StudyAction action, int index)
        {
            if (!Allows(action, index)) return;
            var now = Time.realtimeSinceStartupAsDouble;
            Tick(now);
            switch (action)
            {
                case StudyAction.Task:
                    journal.StartDay(Today());
                    if (personal) journal.ToggleTask(journal.PersonalTasks[taskPage * Tasks.Length + index]);
                    else journal.ToggleTask(index);
                    break;
                case StudyAction.TaskMode:
                    personal = !personal;
                    taskPage = 0;
                    break;
                case StudyAction.TaskPage:
                    taskPage = (taskPage + 1) % TaskPages;
                    break;
                case StudyAction.DeleteTask:
                case StudyAction.RenameTask:
                    editingTask = journal.PersonalTasks[taskPage * Tasks.Length + index];
                    BeginEntry(action);
                    return;
                case StudyAction.Timer:
                    timer.Toggle(now);
                    SaveTimer(now);
                    UpdateTimerControls();
                    return;
                case StudyAction.Reset:
                    timer.Reset();
                    SaveTimer(now);
                    UpdateTimerControls();
                    UpdateTimer(now);
                    return;
                case StudyAction.TimerPreset:
                    if (!timer.CyclePreset()) return;
                    SaveTimer(now);
                    UpdateTimerControls();
                    UpdateTimer(now);
                    return;
                case StudyAction.Card:
                    selectedCard = CardInSlot(index);
                    selectedSlot = index;
                    reversed[index] = !reversed[index];
                    UpdateSummary();
                    return;
                case StudyAction.NextCard:
                    journal.StartDay(Today());
                    var queue = journal.GetReviewQueue();
                    if (queue.Card != null)
                    {
                        deckIndex = queue.DeckIndex;
                        selectedCard = queue.Card;
                        for (var i = 0; i < Deck.Cards.Count; i++)
                            if (Deck.Cards[i] == selectedCard)
                            {
                                cardPage = i / CardFront.Length;
                                selectedSlot = i % CardFront.Length;
                                break;
                            }
                        ClearFlips();
                    }
                    break;
                case StudyAction.DeckPage:
                    deckIndex = (deckIndex + 1) % journal.Decks.Count;
                    ResetCardPage(0);
                    break;
                case StudyAction.CardPage:
                    ResetCardPage((cardPage + 1) % CardPages);
                    break;
                case StudyAction.Known:
                case StudyAction.Unknown:
                    journal.StartDay(Today());
                    journal.ReviewCard(Deck, selectedCard, action == StudyAction.Known, AnswerVisible);
                    break;
                case StudyAction.AddTask:
                case StudyAction.AddDeck:
                case StudyAction.RenameDeck:
                case StudyAction.AddCard:
                case StudyAction.EditCard:
                case StudyAction.DeleteDeck:
                case StudyAction.DeleteCard:
                    BeginEntry(action);
                    return;
                case StudyAction.TextConfirm:
                    ConfirmEntry();
                    return;
                case StudyAction.TextCancel:
                    EndEntry();
                    return;
                case StudyAction.Ambient:
                    journal.Ambient = !journal.Ambient;
                    ApplyAmbient();
                    break;
                case StudyAction.Language:
                    journal.Language = journal.Language == StudyLanguage.Chinese ? StudyLanguage.English : StudyLanguage.Chinese;
                    break;
                case StudyAction.Exit:
                    SaveTimer(now);
                    Application.Quit();
                    return;
                default:
                    return;
            }
            Save();
            Refresh();
        }

        public bool Allows(StudyAction action, int index)
        {
            if (journal == null) return false;
            if (editing != StudyAction.None) return action == StudyAction.TextConfirm || action == StudyAction.TextCancel;
            switch (action)
            {
                case StudyAction.Task: return !personal || taskPage * Tasks.Length + index < journal.PersonalTasks.Count;
                case StudyAction.DeleteTask:
                case StudyAction.RenameTask: return personal && taskPage * Tasks.Length + index < journal.PersonalTasks.Count;
                case StudyAction.AddTask: return journal.PersonalTasks.Count < StudyJournal.MaxTasks;
                case StudyAction.AddDeck: return journal.Decks.Count < StudyJournal.MaxDecks;
                case StudyAction.TimerPreset: return timer.CanChangePreset;
                case StudyAction.DeckPage: return journal.Decks.Count > 1;
                case StudyAction.Card: return CardInSlot(index) != null;
                case StudyAction.CardPage: return CardPages > 1;
                case StudyAction.NextCard: return journal.Decks.Count != 0;
                case StudyAction.DeleteDeck:
                case StudyAction.RenameDeck: return Deck != null;
                case StudyAction.AddCard: return Deck != null && Deck.Cards.Count < StudyJournal.MaxCards;
                case StudyAction.EditCard:
                case StudyAction.DeleteCard: return selectedCard != null;
                case StudyAction.Known:
                case StudyAction.Unknown: return selectedCard?.CanGrade(journal.Day, AnswerVisible) == true;
                case StudyAction.TextConfirm:
                case StudyAction.TextCancel: return false;
                default: return true;
            }
        }

        private int TaskPages => personal ? Math.Max(1, (journal.PersonalTasks.Count + Tasks.Length - 1) / Tasks.Length) : 1;
        private int CardPages => Math.Max(1, ((Deck?.Cards.Count ?? 0) + CardFront.Length - 1) / CardFront.Length);

        private StudyCard CardInSlot(int slot)
        {
            var index = cardPage * CardFront.Length + slot;
            return Deck != null && index < Deck.Cards.Count ? Deck.Cards[index] : null;
        }

        private void ClearFlips()
        {
            Array.Clear(reversed, 0, reversed.Length);
            Array.Clear(angles, 0, angles.Length);
            foreach (var face in CardFaces) face.localRotation = Quaternion.identity;
        }

        private void ResetCardPage(int page)
        {
            cardPage = page;
            selectedCard = null;
            selectedSlot = -1;
            ClearFlips();
        }

        private void BeginEntry(StudyAction action)
        {
            editing = action;
            enteringBack = false;
            entry = action == StudyAction.RenameTask ? editingTask.Title :
                action == StudyAction.RenameDeck ? Deck.Name(journal.Language) :
                action == StudyAction.EditCard ? selectedCard.Front(journal.Language) : "";
            TextDialog.SetActive(true);
            OpenEntry();
        }

        private void OpenEntry()
        {
            switch (editing)
            {
                case StudyAction.AddTask:
                case StudyAction.RenameTask: DialogTitle.text = Say("任务名称", "Task name"); break;
                case StudyAction.DeleteTask: DialogTitle.text = Say("删除这项任务？", "Delete this task?"); break;
                case StudyAction.AddDeck:
                case StudyAction.RenameDeck: DialogTitle.text = Say("卡组名称", "Deck name"); break;
                case StudyAction.DeleteDeck: DialogTitle.text = Say("删除此卡组及所有卡片？", "Delete this deck and all its cards?"); break;
                case StudyAction.DeleteCard: DialogTitle.text = Say("删除这张卡片？", "Delete this card?"); break;
                default: DialogTitle.text = enteringBack ? Say("背面答案", "Back answer") : Say("正面题目", "Front prompt"); break;
            }
            if (!ConfirmingDelete && TouchScreenKeyboard.isSupported)
                nativeKeyboard = TouchScreenKeyboard.Open(entry, TouchScreenKeyboardType.Default,
                    false, false, false, false, "", StudyJournal.MaxText);
            ShowEntry();
        }

        private void UpdateEntry()
        {
            if (editing == StudyAction.None || ConfirmingDelete) return;
            if (nativeKeyboard != null)
            {
                if (entry != nativeKeyboard.text) { entry = nativeKeyboard.text; ShowEntry(); }
                switch (nativeKeyboard.status)
                {
                    case TouchScreenKeyboard.Status.Done: ConfirmEntry(); break;
                    case TouchScreenKeyboard.Status.Canceled: EndEntry(); break;
                    case TouchScreenKeyboard.Status.LostFocus:
                        CloseKeyboard();
                        ShowEntry();
                        break;
                }
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard != physicalKeyboard)
            {
                CloseKeyboard();
                physicalKeyboard = keyboard;
                if (physicalKeyboard != null) physicalKeyboard.onTextInput += ReceiveCharacter;
            }
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) EndEntry();
            else if (keyboard.enterKey.wasPressedThisFrame) ConfirmEntry();
            else if (keyboard.backspaceKey.wasPressedThisFrame && entry.Length != 0)
            {
                var end = entry.Length - 1;
                if (end > 0 && char.IsSurrogatePair(entry[end - 1], entry[end])) end--;
                entry = entry.Substring(0, end);
                ShowEntry();
            }
        }

        private void ReceiveCharacter(char value)
        {
            if (char.IsControl(value) || entry.Length >= StudyJournal.MaxText) return;
            entry += value;
            ShowEntry();
        }

        private void ShowEntry()
        {
            DialogValue.text = ConfirmingDelete ? editingTask?.Title ?? "" : string.IsNullOrEmpty(entry) ?
                Say("可使用实体键盘", "A physical keyboard also works") : entry;
        }

        private void ConfirmEntry()
        {
            if (!ConfirmingDelete)
            {
                if (nativeKeyboard != null) entry = nativeKeyboard.text;
                entry = entry?.Trim() ?? "";
                if (entry.Length == 0 || entry.Length > StudyJournal.MaxText)
                {
                    CloseKeyboard();
                    OpenEntry();
                    DialogValue.text = Say("请输入一至八十个字符", "Enter 1 to 80 characters");
                    return;
                }
            }
            switch (editing)
            {
                case StudyAction.RenameTask:
                    journal.RenameTask(editingTask, entry);
                    break;
                case StudyAction.DeleteTask:
                    journal.DeleteTask(editingTask, confirmed: true);
                    taskPage = Math.Min(taskPage, TaskPages - 1);
                    break;
                case StudyAction.AddTask:
                    if (journal.AddTask(entry))
                    {
                        personal = true;
                        taskPage = TaskPages - 1;
                    }
                    break;
                case StudyAction.AddDeck:
                    if (journal.CreateDeck(entry) != null)
                    {
                        deckIndex = journal.Decks.Count - 1;
                        ResetCardPage(0);
                    }
                    break;
                case StudyAction.RenameDeck:
                    journal.RenameDeck(Deck, entry);
                    break;
                case StudyAction.DeleteDeck:
                    journal.DeleteDeck(Deck);
                    deckIndex = Math.Max(0, Math.Min(deckIndex, journal.Decks.Count - 1));
                    ResetCardPage(0);
                    break;
                case StudyAction.DeleteCard:
                    journal.DeleteCard(Deck, selectedCard);
                    ResetCardPage(Math.Min(cardPage, CardPages - 1));
                    break;
                case StudyAction.AddCard:
                case StudyAction.EditCard:
                    if (!enteringBack)
                    {
                        draftFront = entry;
                        enteringBack = true;
                        entry = editing == StudyAction.EditCard ? selectedCard.Back(journal.Language) : "";
                        CloseKeyboard();
                        OpenEntry();
                        return;
                    }
                    if (editing == StudyAction.AddCard)
                    {
                        if (journal.AddCard(Deck, draftFront, entry)) ResetCardPage(CardPages - 1);
                    }
                    else if (journal.EditCard(Deck, selectedCard, draftFront, entry))
                    {
                        ClearFlips();
                    }
                    break;
            }
            EndEntry();
            Save();
            Refresh();
        }

        private void CloseKeyboard()
        {
            if (nativeKeyboard != null) nativeKeyboard.active = false;
            nativeKeyboard = null;
            if (physicalKeyboard != null) physicalKeyboard.onTextInput -= ReceiveCharacter;
            physicalKeyboard = null;
        }

        private void EndEntry()
        {
            CloseKeyboard();
            editingTask = null;
            editing = StudyAction.None;
            TextDialog.SetActive(false);
        }

        private void OnDisable()
        {
            if (editing != StudyAction.None) EndEntry();
        }

        private void Refresh()
        {
            foreach (var caption in Captions) caption.Label.text = Say(caption.Zh, caption.En);
            TaskModeLabel.text = personal ? Say("我的任务", "My tasks") : Say("每日清单", "Daily checklist");
            TaskPageLabel.text = (taskPage + 1) + "/" + TaskPages;
            for (var i = 0; i < Tasks.Length; i++)
            {
                var index = taskPage * Tasks.Length + i;
                var editable = personal && index < journal.PersonalTasks.Count;
                TaskRenameLabels[i].text = editable ? Say("改名", "Edit") : "";
                TaskDeleteLabels[i].text = editable ? "×" : "";
                Tasks[i].text = !personal ? (journal.IsTaskDone(i) ? "✓  " : "○  ") +
                    Say(StudyText.TasksZh[i], StudyText.TasksEn[i]) : index < journal.PersonalTasks.Count ?
                    (journal.PersonalTasks[index].Done ? "✓  " : "○  ") + journal.PersonalTasks[index].Title :
                    i == 0 ? Say("添加一项任务", "Add a task") : "";
            }
            DeckLabel.text = Deck?.Name(journal.Language) ?? Say("还没有卡组", "No decks yet");
            CardPageLabel.text = (cardPage + 1) + "/" + CardPages;
            for (var i = 0; i < CardFront.Length; i++)
            {
                var card = CardInSlot(i);
                CardFront[i].text = card?.Front(journal.Language) ?? "";
                CardBack[i].text = card?.Back(journal.Language) ?? "";
            }
            AmbientLabel.text = journal.Ambient ? Say("环境声  开", "Ambient  On") : Say("环境声  关", "Ambient  Off");
            UpdateSummary();
            UpdateTimerControls();
            UpdateTimer(Time.realtimeSinceStartupAsDouble);
        }

        private void UpdateSummary()
        {
            var queue = journal.GetReviewQueue();
            var total = Deck?.Cards.Count ?? 0;
            var known = 0;
            for (var i = 0; i < total; i++)
                if (Deck.Cards[i].Status == CardStatus.Known) known++;
            StatsLabel.text = Say("专注次数  ", "Focus sessions  ") + journal.Sessions +
                "\n" + Say("专注分钟  ", "Focus minutes  ") + (journal.FocusSeconds / 60) +
                "\n" + Say("今日复习：", "Today: ") + journal.KnownToday + Say(" 掌握 · ", " known · ") +
                journal.AgainToday + Say(" 待复习", " again");
            ReviewLabel.text = Say("全局到期 ", "Due across decks ") + queue.DueCount +
                "  ·  " + Say("本组掌握 ", "Known here ") + known + "/" + total +
                (queue.NextFutureDate == null ? "" : "\n" + Say("下次 ", "Next ") + queue.NextFutureDate);
            for (var i = 0; i < CardBadges.Length; i++)
            {
                var card = CardInSlot(i);
                var selected = card != null && card == selectedCard;
                CardBadges[i].color = selected ? new Color32(201, 245, 170, 255) :
                    new Color32(206, 225, 216, 255);
                CardBadges[i].text = card == null ? "" : (selected ? "→ " : "") + MarkText(card.Status);
            }
            NextLabel.text = queue.DueCount == 0 ? Say("暂无到期", "None due") : Say("跨组复习", "Review all decks");
            NextLabel.color = queue.DueCount == 0 ? InactiveInk : ActiveInk;
            UpdateGradeControls();
        }

        private void UpdateGradeControls()
        {
            var canGrade = selectedCard?.CanGrade(journal.Day, AnswerVisible) == true;
            foreach (var label in MarkLabels) label.color = canGrade ? ActiveInk : InactiveInk;
            SelectionLabel.text = (Deck?.Cards.Count ?? 0) == 0 ? Say("新增卡片开始", "Add a card to begin") :
                selectedCard == null ? Say("选择卡片或开始复习", "Select a card or review") :
                selectedCard.Front(journal.Language) + "  ·  " + (selectedCard.IsDue(journal.Day) ?
                    canGrade ? Say("请选择评分", "Choose a grade") : Say("翻面后评分", "Flip to grade") : selectedCard.DueDate);
        }

        private static readonly Color32 ActiveInk = new Color32(244, 249, 235, 255);
        private static readonly Color32 InactiveInk = new Color32(161, 185, 178, 255);
        private string MarkText(CardStatus status) => status == CardStatus.Known ? Say("已掌握", "Known") :
            status == CardStatus.Unknown ? Say("待复习", "Review again") : Say("未标记", "Unmarked");

        private void UpdateTimerControls()
        {
            PhaseLabel.text = timer.Phase == TimerPhase.Focus ? Say("专注时段", "Focus time") : Say("休息时段", "Break time");
            StartLabel.text = timer.Running ? Say("暂停", "Pause") : Say("开始", "Start");
            PresetLabel.text = Say("专注/休息 ", "Focus/break ") + timer.FocusSeconds / 60 + "/" +
                timer.BreakSeconds / 60 + Say(" 分", " min");
            PresetLabel.color = timer.CanChangePreset ? ActiveInk : InactiveInk;
        }

        private void UpdateTimer(double now)
        {
            var seconds = (int)Math.Ceiling(timer.Remaining(now));
            if (seconds != lastSecond)
            {
                lastSecond = seconds;
                TimerLabel.text = StudyText.Clock(seconds);
            }
            var count = (int)(timer.Progress(now) * RingSegments.Length);
            if (count == visibleSegments) return;
            for (var i = 0; i < RingSegments.Length; i++)
            {
                var segment = RingSegments[i];
                segment.localScale = i < count ? Vector3.one : Vector3.zero;
            }
            visibleSegments = count;
        }

        private void ApplyAmbient()
        {
            foreach (var emitter in AmbientSources)
            {
                if (journal.Ambient) emitter.Play();
                else emitter.Stop();
            }
        }

        private void Save()
        {
            if (journal == null) return;
            var json = journal.Serialize();
            if (json == previousSave) return;
            PlayerPrefs.SetString(BackupKey, previousSave);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
            previousSave = json;
        }

        private void OnApplicationPause(bool paused)
        {
            if (journal == null) return;
            var now = Time.realtimeSinceStartupAsDouble;
            Tick(now);
            if (paused) SaveTimer(now);
        }

        private void OnApplicationQuit()
        {
            if (journal != null) SaveTimer(Time.realtimeSinceStartupAsDouble);
        }

        private void SaveTimer(double now)
        {
            journal.SaveTimer(timer, now, DateTime.UtcNow);
            Save();
        }
    }
}
