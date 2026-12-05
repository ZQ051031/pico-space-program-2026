using System;
using System.Globalization;
using SpatialStudyRoom.Core;
using UnityEngine;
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
        public Text[] CardFront;
        public Text[] CardBack;
        public Text[] CardBadges;
        public Transform[] CardFaces;
        public Transform[] RingSegments;
        public AudioSource[] AmbientSources;
        public Text TimerLabel;
        public Text PhaseLabel;
        public Text StartLabel;
        public Text StatsLabel;
        public Text ReviewLabel;
        public Text SelectionLabel;
        public Text NextLabel;
        public Text[] MarkLabels;
        public Text AmbientLabel;

        private StudyJournal journal;
        private string previousSave;
        private readonly FocusTimer timer = new FocusTimer();
        private readonly bool[] reversed = new bool[StudyJournal.CardCount];
        private readonly float[] angles = new float[StudyJournal.CardCount];
        private int selectedCard = -1;
        private int lastSecond = -1;
        private int visibleSegments = -1;
        private double nextDayCheck;

        private static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        private string Say(string zh, string en) => StudyText.Pick(journal.Language, zh, en);

        private void Start()
        {
            journal = StudyJournal.Load(PlayerPrefs.GetString(SaveKey), Today(), PlayerPrefs.GetString(BackupKey));
            previousSave = journal.Serialize();
            ApplyAmbient();
            Refresh();
        }

        private void Update()
        {
            if (journal == null) return;
            var now = Time.realtimeSinceStartupAsDouble;
            Tick(now);
            for (var i = 0; i < angles.Length; i++)
            {
                var target = reversed[i] ? 180f : 0f;
                if (angles[i] == target) continue;
                angles[i] = Mathf.MoveTowards(angles[i], target, 660f * Time.unscaledDeltaTime);
                CardFaces[i].localRotation = Quaternion.Euler(0f, angles[i], 0f);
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
            if (timer.Advance(now))
            {
                journal.CompleteFocus(timer.FocusSeconds);
                Save();
                UpdateSummary();
            }
            if (timer.Phase != previous) UpdateTimerControls();
            UpdateTimer(now);
        }

        public void Act(StudyAction action, int index)
        {
            if (journal == null) return;
            var now = Time.realtimeSinceStartupAsDouble;
            Tick(now);
            switch (action)
            {
                case StudyAction.Task:
                    journal.StartDay(Today());
                    journal.ToggleTask(index);
                    break;
                case StudyAction.Timer:
                    timer.Toggle(now);
                    UpdateTimerControls();
                    return;
                case StudyAction.Reset:
                    timer.Reset();
                    UpdateTimerControls();
                    UpdateTimer(now);
                    return;
                case StudyAction.Card:
                    selectedCard = index;
                    reversed[index] = !reversed[index];
                    UpdateSummary();
                    return;
                case StudyAction.NextCard:
                    var next = journal.NextPracticeCard(selectedCard);
                    if (next < 0) return;
                    selectedCard = next;
                    reversed[next] = false;
                    UpdateSummary();
                    return;
                case StudyAction.Known:
                case StudyAction.Unknown:
                    if (selectedCard < 0) return;
                    journal.Mark(selectedCard, action == StudyAction.Known ? CardStatus.Known : CardStatus.Unknown);
                    break;
                case StudyAction.Ambient:
                    journal.Ambient = !journal.Ambient;
                    ApplyAmbient();
                    break;
                case StudyAction.Language:
                    journal.Language = journal.Language == StudyLanguage.Chinese ? StudyLanguage.English : StudyLanguage.Chinese;
                    break;
                case StudyAction.Exit:
                    Save();
                    Application.Quit();
                    return;
                default:
                    return;
            }
            Save();
            Refresh();
        }

        private void Refresh()
        {
            foreach (var caption in Captions) caption.Label.text = Say(caption.Zh, caption.En);
            for (var i = 0; i < Tasks.Length; i++)
                Tasks[i].text = (journal.IsTaskDone(i) ? "✓   " : "○   ") +
                    Say(StudyText.TasksZh[i], StudyText.TasksEn[i]);
            for (var i = 0; i < CardFront.Length; i++)
            {
                CardFront[i].text = Say(StudyText.FrontZh[i], StudyText.FrontEn[i]);
                CardBack[i].text = Say(StudyText.BackZh[i], StudyText.BackEn[i]);
            }
            AmbientLabel.text = journal.Ambient ? Say("环境声  开", "Ambient  On") : Say("环境声  关", "Ambient  Off");
            UpdateSummary();
            UpdateTimerControls();
            UpdateTimer(Time.realtimeSinceStartupAsDouble);
        }

        private void UpdateSummary()
        {
            var known = journal.Count(CardStatus.Known);
            var unknown = journal.Count(CardStatus.Unknown);
            StatsLabel.text = Say("专注次数  ", "Focus sessions  ") + journal.Sessions +
                "\n" + Say("专注分钟  ", "Focus minutes  ") + (journal.FocusSeconds / 60);
            ReviewLabel.text = Say("已复习 ", "Reviewed ") + (known + unknown) + "/" + StudyJournal.CardCount +
                "  ·  " + Say("已掌握 ", "Known ") + known;
            for (var i = 0; i < CardBadges.Length; i++)
            {
                var status = journal.CardAt(i);
                CardBadges[i].color = i == selectedCard ? new Color32(201, 245, 170, 255) :
                    new Color32(206, 225, 216, 255);
                CardBadges[i].text = (i == selectedCard ? "→ " : "") + MarkText(status);
            }
            NextLabel.text = known == StudyJournal.CardCount ? Say("全部掌握", "All known") :
                Say("下一张", "Next card");
            NextLabel.color = known == StudyJournal.CardCount ? InactiveInk : ActiveInk;
            foreach (var label in MarkLabels) label.color = selectedCard < 0 ? InactiveInk : ActiveInk;
            if (selectedCard < 0)
            {
                SelectionLabel.text = Say("点按卡片开始", "Tap a card to begin");
                return;
            }
            SelectionLabel.text = Say(StudyText.FrontZh[selectedCard], StudyText.FrontEn[selectedCard]) +
                "  ·  " + MarkText(journal.CardAt(selectedCard));
        }

        private static readonly Color32 ActiveInk = new Color32(244, 249, 235, 255);
        private static readonly Color32 InactiveInk = new Color32(161, 185, 178, 255);
        private string MarkText(CardStatus status) => status == CardStatus.Known ? Say("已掌握", "Known") :
            status == CardStatus.Unknown ? Say("待复习", "Review again") : Say("未标记", "Unmarked");

        private void UpdateTimerControls()
        {
            PhaseLabel.text = timer.Phase == TimerPhase.Focus ? Say("专注时段", "Focus time") : Say("休息时段", "Break time");
            StartLabel.text = timer.Running ? Say("暂停", "Pause") : Say("开始", "Start");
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
            if (!paused && journal != null) Tick(Time.realtimeSinceStartupAsDouble);
        }
    }
}
