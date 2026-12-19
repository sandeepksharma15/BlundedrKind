using BlunderKind.Application;
using Xunit;

namespace BlunderKind.Training.Tests;

public sealed class PersonalPuzzleTrainingTests
{
    [Fact]
    public void Schedule_RecallExtendsIntervalsAndLapseResetsThem()
    {
        DateTimeOffset now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        PersonalPuzzleSchedule initial = PersonalPuzzleSchedule.New(now);
        PersonalPuzzleSchedule first = PersonalPuzzleTraining.Schedule(initial, true, now);
        Assert.Equal(new(2.6, 1, 1, now.AddDays(1)), first);

        PersonalPuzzleSchedule second = PersonalPuzzleTraining.Schedule(first, true, first.DueAt);
        Assert.Equal(6, second.IntervalDays);
        Assert.Equal(now.AddDays(7), second.DueAt);
        PersonalPuzzleSchedule third = PersonalPuzzleTraining.Schedule(second, true, second.DueAt);
        Assert.Equal(16, third.IntervalDays);

        PersonalPuzzleSchedule lapse = PersonalPuzzleTraining.Schedule(third, false, third.DueAt);
        Assert.Equal(0, lapse.Repetitions);
        Assert.Equal(0, lapse.IntervalDays);
        Assert.True(lapse.EaseFactor < third.EaseFactor);
        Assert.Equal(third.DueAt.AddMinutes(10), lapse.DueAt);
        Assert.Equal(1, PersonalPuzzleTraining.Schedule(lapse, true, lapse.DueAt).IntervalDays);
    }
}
