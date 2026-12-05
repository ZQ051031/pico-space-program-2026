using SpatialStudyRoom.Core;
using System;
using Xunit;

public sealed class StudyRoomTests
{
    [Theory]
    [InlineData(false, 0.275f, 0.019f, 0.5055f)]
    [InlineData(true, -0.140f, -0.505f, -0.039f)]
    [InlineData(true, -0.323f, -0.505f, -0.039f)]
    public void DragLanePreservesHomeAndKeepsEntireObjectClearOfToolbars(
        bool card, float homeY, float toolbarBelow, float toolbarAbove)
    {
        var halfHeight = (card ? StudyLayout.CardHeight : StudyLayout.PanelHeight) / 2;
        var lower = StudyLayout.ClampDragHeight(-10f, card);
        var upper = StudyLayout.ClampDragHeight(10f, card);
        Assert.True(lower - halfHeight > toolbarBelow);
        Assert.True(upper + halfHeight < toolbarAbove);
        Assert.Equal(homeY, StudyLayout.ClampDragHeight(homeY, card));
    }

    [Fact]
    public void DailyReviewOutcomesOnlyCountAcceptedGradesAndSurviveDeletionAndReload()
    {
        var journal = new StudyJournal("2026-12-05");
        var first = journal.Decks[0];
        var second = journal.CreateDeck("Second");
        Assert.True(journal.AddCard(second, "Q", "A"));
        var card = first.Cards[0];
        Assert.False(journal.ReviewCard(first, card, true, answerVisible: false));
        Assert.False(journal.ReviewCard(second, card, false, answerVisible: true));
        Assert.True(journal.ReviewCard(first, card, true, answerVisible: true));
        Assert.False(journal.ReviewCard(first, card, false, answerVisible: true));
        Assert.True(journal.ReviewCard(second, second.Cards[0], false, answerVisible: true));
        Assert.True(journal.DeleteDeck(second));
        var loaded = StudyJournal.Load(journal.Serialize(), journal.Day);
        Assert.Equal(1, loaded.KnownToday);
        Assert.Equal(1, loaded.AgainToday);
        Assert.False(loaded.StartDay(journal.Day));
        Assert.Equal(1, loaded.KnownToday);
        Assert.True(loaded.StartDay("2026-12-06"));
        Assert.Equal(0, loaded.KnownToday);
        Assert.Equal(0, loaded.AgainToday);
        Assert.Equal(CardStatus.Known, loaded.Decks[0].Cards[0].Status);
    }

    [Fact]
    public void PresetChangesOnlyBeforeFocusAndCyclesBackToDefault()
    {
        var timer = new FocusTimer();
        Assert.True(timer.CyclePreset());
        Assert.Equal(45 * 60, timer.Remaining(0));
        timer.Toggle(0);
        Assert.False(timer.CyclePreset());
        timer.Toggle(10);
        Assert.False(timer.CyclePreset());
        Assert.Equal(45 * 60 - 10, timer.Remaining(100));
        timer.Toggle(100);
        Assert.True(timer.Advance(2800));
        Assert.Equal(10 * 60, timer.Remaining(2800));
        Assert.False(timer.CyclePreset());
        timer.Toggle(2800);
        Assert.False(timer.Advance(3400));
        Assert.True(timer.CyclePreset());
        Assert.Equal(15 * 60, timer.FocusSeconds);
        Assert.Equal(3 * 60, timer.BreakSeconds);
        Assert.True(timer.CyclePreset());
        Assert.Equal(25 * 60, timer.FocusSeconds);
        Assert.Equal(5 * 60, timer.BreakSeconds);
    }

    [Fact]
    public void ExistingCheckpointWithoutDurationsKeepsTheDefaultPreset()
    {
        var utc = DateTime.UnixEpoch;
        var journal = new StudyJournal("2026-12-05");
        var timer = new FocusTimer();
        timer.Toggle(0);
        journal.SaveTimer(timer, 60, utc);
        var json = journal.Serialize().Replace("\"BreakDuration\":300,", "").Replace("\"FocusDuration\":1500,", "");
        Assert.DoesNotContain("Duration", json);
        var reopened = new FocusTimer();
        StudyJournal.Load(json, journal.Day).RestoreTimer(reopened, 0, utc.AddMinutes(1));
        Assert.True(reopened.Running);
        Assert.Equal(23 * 60, reopened.Remaining(0));
        Assert.Equal(5 * 60, reopened.BreakSeconds);
    }

    [Fact]
    public void RestoredPresetCreditsItsOwnDurationAndRestoresItsBreak()
    {
        var utc = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);
        var timer = new FocusTimer();
        timer.CyclePreset();
        var journal = new StudyJournal("2026-12-05");
        journal.SaveTimer(timer, 0, utc);
        var ready = StudyJournal.Load(journal.Serialize(), journal.Day);
        var restored = new FocusTimer();
        ready.RestoreTimer(restored, 0, utc);
        Assert.Equal(45 * 60, restored.Remaining(0));
        restored.Toggle(0);
        ready.SaveTimer(restored, 0, utc);
        var expired = StudyJournal.Load(ready.Serialize(), ready.Day);
        var after = new FocusTimer();
        expired.RestoreTimer(after, 0, utc.AddMinutes(46));
        Assert.Equal(45 * 60, expired.FocusSeconds);
        Assert.Equal(1, expired.Sessions);
        Assert.Equal(TimerPhase.Break, after.Phase);
        Assert.Equal(10 * 60, after.Remaining(0));
    }

    [Theory]
    [InlineData(true, CardStatus.Known)]
    [InlineData(false, CardStatus.Unknown)]
    public void HiddenAnswerCannotChangeScheduleOrStatus(bool known, CardStatus expected)
    {
        var journal = new StudyJournal("2026-12-05");
        var deck = journal.Decks[0];
        var card = deck.Cards[0];
        Assert.False(card.CanGrade(journal.Day, answerVisible: false));
        Assert.False(journal.ReviewCard(deck, card, known, answerVisible: false));
        Assert.Equal(CardStatus.Unreviewed, card.Status);
        Assert.Null(card.DueDate);
        Assert.True(card.CanGrade(journal.Day, answerVisible: true));
        Assert.True(journal.ReviewCard(deck, card, known, answerVisible: true));
        Assert.Equal(expected, card.Status);
        Assert.Equal("2026-12-06", card.DueDate);
        Assert.False(card.CanGrade(journal.Day, answerVisible: true));
    }

    [Fact]
    public void RenamingCompletedTaskPreservesCompletionAndSurvivesReload()
    {
        var journal = new StudyJournal("2026-12-05");
        Assert.True(journal.AddTask("Read notes"));
        var task = Assert.Single(journal.PersonalTasks);
        Assert.True(journal.ToggleTask(task));
        Assert.False(journal.RenameTask(task, " "));
        Assert.Equal("Read notes", task.Title);
        Assert.True(journal.RenameTask(task, "  Review notes  "));
        var loaded = Assert.Single(StudyJournal.Load(journal.Serialize(), journal.Day).PersonalTasks);
        Assert.Equal("Review notes", loaded.Title);
        Assert.True(loaded.Done);
    }

    [Fact]
    public void CancelingTaskDeletionPreservesExactTargetAndStaleEditsAreRejected()
    {
        var journal = new StudyJournal("2026-12-05");
        journal.AddTask("Same title");
        journal.AddTask("Same title");
        var first = journal.PersonalTasks[0];
        var second = journal.PersonalTasks[1];
        Assert.False(journal.DeleteTask(second, confirmed: false));
        Assert.Same(second, journal.PersonalTasks[1]);
        Assert.True(journal.DeleteTask(second, confirmed: true));
        Assert.Same(first, Assert.Single(journal.PersonalTasks));
        Assert.False(journal.RenameTask(second, "Stale rename"));
        Assert.Equal("Same title", first.Title);
    }

    [Fact]
    public void RoomQueueFindsOldestDueInAnotherDeckBeforeNewCards()
    {
        var journal = new StudyJournal("2026-12-05");
        var other = journal.CreateDeck("Physics");
        journal.AddCard(other, "Prompt", "Answer");
        journal.ReviewCard(other, other.Cards[0], true, answerVisible: true);
        journal.StartDay("2026-12-07");
        var queue = journal.GetReviewQueue();
        Assert.Equal(7, queue.DueCount);
        Assert.Equal(1, queue.DeckIndex);
        Assert.Same(other.Cards[0], queue.Card);
        journal.ReviewCard(other, queue.Card, true, answerVisible: true);
        queue = journal.GetReviewQueue();
        Assert.Equal(6, queue.DueCount);
        Assert.Equal(0, queue.DeckIndex);
        Assert.Equal("2026-12-10", queue.NextFutureDate);
    }

    [Fact]
    public void RoomQueueReportsEarliestFutureDateAndNoCandidateWhenCaughtUp()
    {
        var journal = new StudyJournal("2026-12-05");
        journal.DeleteDeck(journal.Decks[0]);
        Assert.Equal(-1, journal.GetReviewQueue().DeckIndex);
        var first = journal.CreateDeck("First");
        var second = journal.CreateDeck("Second");
        journal.AddCard(first, "One", "1");
        journal.AddCard(second, "Two", "2");
        journal.ReviewCard(first, first.Cards[0], true, answerVisible: true);
        journal.ReviewCard(second, second.Cards[0], true, answerVisible: true);
        journal.StartDay("2026-12-06");
        Assert.Equal(0, journal.GetReviewQueue().DeckIndex);
        journal.ReviewCard(first, first.Cards[0], true, answerVisible: true);
        journal.ReviewCard(second, second.Cards[0], false, answerVisible: true);
        var queue = journal.GetReviewQueue();
        Assert.Equal(0, queue.DueCount);
        Assert.Null(queue.Card);
        Assert.Equal(-1, queue.DeckIndex);
        Assert.Equal("2026-12-07", queue.NextFutureDate);
    }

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
        var deck = journal.Decks[0];
        var card = deck.Cards[0];
        Assert.True(journal.ReviewCard(deck, card, true, answerVisible: true));
        Assert.False(journal.ReviewCard(deck, card, true, answerVisible: true));
        Assert.Equal(5, deck.DueCount(journal.Day));
        journal.StartDay("2026-12-06");
        Assert.True(journal.ReviewCard(deck, card, false, answerVisible: true));
        Assert.Equal(CardStatus.Unknown, card.Status);
        Assert.Equal(5, deck.DueCount(journal.Day));
    }

    [Fact]
    public void RoundTripPreservesStateAndNewDayOnlyResetsTasks()
    {
        var journal = new StudyJournal("2026-12-05") { Ambient = true, Language = StudyLanguage.English };
        journal.ToggleTask(1);
        journal.ReviewCard(journal.Decks[0], journal.Decks[0].Cards[3], false, answerVisible: true);
        journal.CompleteFocus(1500);
        var json = journal.Serialize();
        Assert.True(StudyJournal.Load(json, "2026-12-05").IsTaskDone(1));
        var loaded = StudyJournal.Load(json, "2026-12-06");
        Assert.False(loaded.IsTaskDone(1));
        Assert.Equal(CardStatus.Unknown, loaded.Decks[0].Cards[3].Status);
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
        Assert.Equal(StudyJournal.CardCount, journal.Decks[0].DueCount(journal.Day));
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
    public void PracticePrioritizesOverdueCardsAndDoesNotServeFutureCards()
    {
        var journal = new StudyJournal("2026-12-05");
        var deck = journal.Decks[0];
        Assert.Same(deck.Cards[0], deck.NextDue(journal.Day));
        Assert.True(journal.ReviewCard(deck, deck.Cards[1], false, answerVisible: true));
        Assert.Equal("2026-12-06", deck.NextFutureDate(journal.Day));
        Assert.Same(deck.Cards[0], deck.NextDue(journal.Day));
        journal.StartDay("2026-12-07");
        Assert.Same(deck.Cards[1], deck.NextDue(journal.Day));
    }

    [Fact]
    public void MalformedPrimaryRecoversBackupAndStillAppliesDayRollover()
    {
        var backup = new StudyJournal("2026-12-05");
        backup.ToggleTask(0);
        backup.ReviewCard(backup.Decks[0], backup.Decks[0].Cards[0], true, answerVisible: true);
        backup.CompleteFocus(1500);
        var loaded = StudyJournal.Load("broken JSON", "2026-12-06", backup.Serialize());
        Assert.False(loaded.IsTaskDone(0));
        Assert.Equal(CardStatus.Known, loaded.Decks[0].Cards[0].Status);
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

    [Fact]
    public void VersionOneMigratesStarterStateWithoutGuessingReviewDates()
    {
        const string v1 = "{\"version\":1,\"day\":\"2026-12-05\",\"tasks\":[true,false,false,false]," +
            "\"cards\":[1,2,0,0,0,0],\"sessions\":2,\"focusSeconds\":3000,\"language\":1,\"ambient\":true}";
        var journal = StudyJournal.Load(v1, "2026-12-05");
        Assert.True(journal.IsTaskDone(0));
        Assert.Equal(2, journal.Sessions);
        Assert.Equal(StudyLanguage.English, journal.Language);
        Assert.True(journal.Ambient);
        var starter = journal.Decks[0];
        Assert.Equal(CardStatus.Known, starter.Cards[0].Status);
        Assert.Equal(CardStatus.Unknown, starter.Cards[1].Status);
        Assert.Equal(StudyJournal.CardCount, starter.DueCount(journal.Day));
        Assert.Contains("\"version\":2", journal.Serialize());
    }

    [Fact]
    public void PersonalTasksRoundTripStayCompleteAcrossDatesAndCanBeDeleted()
    {
        var journal = new StudyJournal("2026-12-05");
        Assert.False(journal.AddTask("  "));
        Assert.True(journal.AddTask("  复习物理  "));
        Assert.True(journal.ToggleTask(journal.PersonalTasks[0]));
        var loaded = StudyJournal.Load(journal.Serialize(), "2026-12-06");
        var task = Assert.Single(loaded.PersonalTasks);
        Assert.Equal("复习物理", task.Title);
        Assert.True(task.Done);
        Assert.True(loaded.DeleteTask(task, confirmed: true));
        Assert.Empty(StudyJournal.Load(loaded.Serialize(), loaded.Day).PersonalTasks);
    }

    [Fact]
    public void DeckCrudRoundTripsAndDeletedSelectionCannotBeReviewed()
    {
        var journal = new StudyJournal("2026-12-05");
        var deck = journal.CreateDeck("物理");
        Assert.Null(deck.NextDue(journal.Day));
        Assert.Null(deck.NextFutureDate(journal.Day));
        Assert.True(journal.RenameDeck(deck, "数学"));
        Assert.True(journal.AddCard(deck, "提示", "答案"));
        Assert.True(journal.EditCard(deck, deck.Cards[0], "改题", "改答案"));
        var loaded = StudyJournal.Load(journal.Serialize(), journal.Day);
        deck = loaded.Decks[1];
        Assert.Equal("数学", deck.Name(StudyLanguage.English));
        var card = Assert.Single(deck.Cards);
        Assert.Equal("改题", card.Front(StudyLanguage.English));
        Assert.Equal("改答案", card.Back(StudyLanguage.Chinese));
        Assert.True(loaded.DeleteCard(deck, card));
        Assert.False(loaded.ReviewCard(deck, card, true, answerVisible: true));
        Assert.Null(deck.NextDue(loaded.Day));
        Assert.True(loaded.DeleteDeck(deck));
        Assert.Single(StudyJournal.Load(loaded.Serialize(), loaded.Day).Decks);
    }

    [Fact]
    public void SpacedDatesProgressAcrossMonthAndUnknownResetsInterval()
    {
        var journal = new StudyJournal("2026-12-31");
        var deck = journal.Decks[0];
        var card = deck.Cards[0];
        Assert.True(journal.ReviewCard(deck, card, true, answerVisible: true));
        Assert.Equal("2027-01-01", card.DueDate);
        journal.StartDay("2027-01-01");
        Assert.True(journal.ReviewCard(deck, card, true, answerVisible: true));
        Assert.Equal("2027-01-04", card.DueDate);
        journal.StartDay("2027-01-04");
        Assert.True(journal.ReviewCard(deck, card, true, answerVisible: true));
        Assert.Equal("2027-01-11", card.DueDate);
        journal.StartDay("2027-01-11");
        Assert.True(journal.ReviewCard(deck, card, false, answerVisible: true));
        journal.StartDay("2027-01-12");
        Assert.True(journal.ReviewCard(deck, card, true, answerVisible: true));
        Assert.Equal("2027-01-13", card.DueDate);
    }

    private static readonly DateTime Utc = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(30, 60)]
    [InlineData(-300, 90)]
    public void RunningTimerRestoresElapsedTimeAndClampsBackwardClock(int away, int remaining)
    {
        var journal = new StudyJournal("2026-12-05");
        var timer = new FocusTimer(100, 30);
        timer.Toggle(0);
        journal.SaveTimer(timer, 10, Utc);
        var loaded = StudyJournal.Load(journal.Serialize(), journal.Day);
        var reopened = new FocusTimer(100, 30);
        loaded.RestoreTimer(reopened, 2, Utc.AddSeconds(away));
        Assert.True(reopened.Running);
        Assert.Equal(remaining, reopened.Remaining(2));
        Assert.Equal(0, loaded.Sessions);
    }

    [Fact]
    public void PausedTimerKeepsRemainingTimeAfterRestart()
    {
        var journal = new StudyJournal("2026-12-05");
        var timer = new FocusTimer(100, 30);
        timer.Toggle(0);
        timer.Toggle(25);
        journal.SaveTimer(timer, 25, Utc);
        var reopened = new FocusTimer(100, 30);
        StudyJournal.Load(journal.Serialize(), journal.Day).RestoreTimer(reopened, 3, Utc.AddDays(1));
        Assert.False(reopened.Running);
        Assert.Equal(75, reopened.Remaining(3));
    }

    [Fact]
    public void ExpiredFocusIsCreditedOnceAndExpiredBreakDoesNotCredit()
    {
        var journal = new StudyJournal("2026-12-05");
        var timer = new FocusTimer(100, 30);
        timer.Toggle(0);
        journal.SaveTimer(timer, 10, Utc);
        journal = StudyJournal.Load(journal.Serialize(), journal.Day);
        journal.RestoreTimer(timer, 0, Utc.AddSeconds(100));
        Assert.Equal(1, journal.Sessions);
        Assert.Equal(100, journal.FocusSeconds);
        Assert.Equal(TimerPhase.Break, timer.Phase);
        Assert.False(timer.Running);
        journal = StudyJournal.Load(journal.Serialize(), journal.Day);
        journal.RestoreTimer(timer, 0, Utc.AddSeconds(200));
        Assert.Equal(1, journal.Sessions);
        timer.Toggle(0);
        journal.SaveTimer(timer, 0, Utc.AddSeconds(200));
        journal = StudyJournal.Load(journal.Serialize(), journal.Day);
        journal.RestoreTimer(timer, 0, Utc.AddSeconds(230));
        Assert.Equal(TimerPhase.Focus, timer.Phase);
        Assert.Equal(1, journal.Sessions);
    }
}
