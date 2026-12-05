using SpatialStudyRoom.Core;
using Xunit;

public sealed class StudyRoomTests
{
    [Fact]
    public void PauseAndResumeRetainTimeAndProgress()
    {
        var timer = new FocusTimer(10, 5);
        timer.Toggle(25);
        timer.Toggle(29);
        Assert.Equal(6, timer.Remaining(50));
        Assert.Equal(0.4, timer.Progress(50), 6);
        timer.Toggle(50);
        Assert.False(timer.Advance(55));
        Assert.True(timer.Advance(56));
        Assert.Equal(TimerPhase.Break, timer.Phase);
        Assert.Equal(5, timer.Remaining(56));
        Assert.False(timer.Running);
    }

    [Fact]
    public void ACompleteCycleCountsOnlyOneFocus()
    {
        var timer = new FocusTimer();
        var journal = new StudyJournal("2026-12-05");
        timer.Toggle(0);
        if (timer.Advance(1500)) journal.CompleteFocus(timer.FocusSeconds);
        Assert.False(timer.Advance(1500));
        timer.Toggle(1500);
        Assert.False(timer.Advance(1800));
        Assert.Equal(TimerPhase.Focus, timer.Phase);
        Assert.Equal(1, journal.Sessions);
        Assert.Equal(1500, journal.FocusSeconds);
    }

    [Fact]
    public void ResetDoesNotCompleteFocus()
    {
        var timer = new FocusTimer(10, 5);
        timer.Toggle(0);
        timer.Reset();
        Assert.False(timer.Advance(60));
        Assert.Equal(10, timer.Remaining(60));
    }

    [Fact]
    public void CardReviewCanChangeWithoutDoubleCounting()
    {
        var journal = new StudyJournal("2026-12-05");
        journal.Mark(0, CardStatus.Known);
        journal.Mark(0, CardStatus.Known);
        Assert.Equal(1, journal.Count(CardStatus.Known));
        journal.Mark(0, CardStatus.Unknown);
        Assert.Equal(CardStatus.Unknown, journal.CardAt(0));
        Assert.Equal(0, journal.Count(CardStatus.Known));
        Assert.Equal(1, journal.Count(CardStatus.Unknown));
        Assert.Equal(5, journal.Count(CardStatus.Unreviewed));
    }

    [Fact]
    public void RoundTripPreservesStateAndNewDayOnlyResetsTasks()
    {
        var journal = new StudyJournal("2026-12-05") { Ambient = true, Language = StudyLanguage.English };
        journal.ToggleTask(1);
        journal.Mark(3, CardStatus.Unknown);
        journal.CompleteFocus(1500);
        var json = journal.Serialize();
        Assert.True(StudyJournal.Load(json, "2026-12-05").IsTaskDone(1));
        var loaded = StudyJournal.Load(json, "2026-12-06");
        Assert.False(loaded.IsTaskDone(1));
        Assert.Equal(CardStatus.Unknown, loaded.CardAt(3));
        Assert.Equal(1, loaded.Sessions);
        Assert.Equal(1500, loaded.FocusSeconds);
        Assert.Equal(StudyLanguage.English, loaded.Language);
        Assert.True(loaded.Ambient);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not JSON")]
    [InlineData("{\"version\":2}")]
    [InlineData("{\"version\":1,\"tasks\":[],\"cards\":[]}")]
    public void CorruptOrUnsupportedSavesFallBackToDefaults(string json)
    {
        var journal = StudyJournal.Load(json, "2026-12-05");
        Assert.False(journal.IsTaskDone(0));
        Assert.Equal(StudyJournal.CardCount, journal.Count(CardStatus.Unreviewed));
    }

    [Fact]
    public void LocalizationCoversBothDecksAndUsesStableClock()
    {
        Assert.Equal(StudyJournal.CardCount, StudyText.FrontZh.Length);
        Assert.Equal(StudyJournal.CardCount, StudyText.BackZh.Length);
        Assert.Equal(StudyJournal.CardCount, StudyText.FrontEn.Length);
        Assert.Equal(StudyJournal.CardCount, StudyText.BackEn.Length);
        Assert.Equal(StudyJournal.TaskCount, StudyText.TasksZh.Length);
        Assert.Equal(StudyJournal.TaskCount, StudyText.TasksEn.Length);
        Assert.Equal("专注", StudyText.Pick(StudyLanguage.Chinese, "专注", "Focus"));
        Assert.Equal("Focus", StudyText.Pick(StudyLanguage.English, "专注", "Focus"));
        Assert.Equal("25:01", StudyText.Clock(1501));
    }

    [Fact]
    public void PracticePrioritizesUnreviewedThenCyclesBackThroughUnknownCards()
    {
        var journal = new StudyJournal("2026-12-05");
        Assert.Equal(0, journal.NextPracticeCard(-1));
        for (var i = 0; i < StudyJournal.CardCount; i++) journal.Mark(i, CardStatus.Known);
        Assert.Equal(-1, journal.NextPracticeCard(5));
        journal.Mark(1, CardStatus.Unknown);
        journal.Mark(3, CardStatus.Unreviewed);
        Assert.Equal(3, journal.NextPracticeCard(4));
        journal.Mark(3, CardStatus.Known);
        Assert.Equal(1, journal.NextPracticeCard(4));
        Assert.Equal(1, journal.NextPracticeCard(1));
    }

    [Fact]
    public void MalformedPrimaryRecoversBackupAndStillAppliesDayRollover()
    {
        var backup = new StudyJournal("2026-12-05");
        backup.ToggleTask(0);
        backup.Mark(0, CardStatus.Known);
        backup.CompleteFocus(1500);
        var loaded = StudyJournal.Load("broken JSON", "2026-12-06", backup.Serialize());
        Assert.False(loaded.IsTaskDone(0));
        Assert.Equal(CardStatus.Known, loaded.CardAt(0));
        Assert.Equal(1, loaded.Sessions);
    }

    [Fact]
    public void ValidPrimaryTakesPriorityOverBackup()
    {
        var primary = new StudyJournal("2026-12-05");
        var backup = new StudyJournal("2026-12-05");
        backup.ToggleTask(0);
        Assert.False(StudyJournal.Load(primary.Serialize(), "2026-12-05", backup.Serialize()).IsTaskDone(0));
    }

    [Fact]
    public void JournalWithoutValidDateDoesNotMaskBackup()
    {
        var primary = new StudyJournal(null);
        var backup = new StudyJournal("2026-12-05");
        backup.ToggleTask(0);
        Assert.True(StudyJournal.Load(primary.Serialize(), "2026-12-05", backup.Serialize()).IsTaskDone(0));
    }
}
