using WorkoutApp.Shared.Display;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Shared;

/// <summary>
/// CalendarDisplay（カレンダーの表示ルール）のテスト
/// </summary>
public class CalendarDisplayTests
{
    #region マークの表示（F-03）

    /// <summary>
    /// マークが4つなら全部表示し、「+n」は出さないこと
    /// </summary>
    [Fact]
    public void GetDayBadges_FourParts_ShowsAll()
    {
        // Arrange（準備）
        BodyPart[] parts = [BodyPart.Chest, BodyPart.Shoulders, BodyPart.Back, BodyPart.Biceps];

        // Act（実行）
        DayBadges badges = CalendarDisplay.GetDayBadges(parts);

        // Assert（検証）
        Assert.Equal(parts, badges.Visible);
        Assert.Equal(0, badges.OverflowCount);
    }

    /// <summary>
    /// マークが5つなら、先頭3つと「+2」になること
    /// </summary>
    [Fact]
    public void GetDayBadges_FiveParts_ShowsThreeAndPlusTwo()
    {
        // Arrange（準備）
        BodyPart[] parts = [BodyPart.Chest, BodyPart.Shoulders, BodyPart.Back, BodyPart.Biceps, BodyPart.Triceps];

        // Act（実行）
        DayBadges badges = CalendarDisplay.GetDayBadges(parts);

        // Assert（検証）
        Assert.Equal([BodyPart.Chest, BodyPart.Shoulders, BodyPart.Back], badges.Visible);
        Assert.Equal(2, badges.OverflowCount);
    }

    /// <summary>
    /// 7部位すべてなら、先頭3つと「+4」になること
    /// </summary>
    [Fact]
    public void GetDayBadges_AllParts_ShowsThreeAndPlusFour()
    {
        // Act（実行）
        DayBadges badges = CalendarDisplay.GetDayBadges(BodyPartDisplay.All);

        // Assert（検証）
        Assert.Equal(3, badges.Visible.Count);
        Assert.Equal(4, badges.OverflowCount);
    }

    #endregion

    #region 月の並び（F-01）

    /// <summary>
    /// 2026年12月は火曜始まりの5週で、前後の空き枠は null になること
    /// </summary>
    [Fact]
    public void BuildMonthWeeks_December2026_StartsOnTuesday()
    {
        // Act（実行）
        IReadOnlyList<IReadOnlyList<DateOnly?>> weeks = CalendarDisplay.BuildMonthWeeks(2026, 12);

        // Assert（検証）
        Assert.Equal(5, weeks.Count);
        Assert.All(weeks, week => Assert.Equal(7, week.Count));

        // 1週目：日・月が空き枠、火曜が1日
        Assert.Null(weeks[0][0]);
        Assert.Null(weeks[0][1]);
        Assert.Equal(new DateOnly(2026, 12, 1), weeks[0][2]);

        // 最終週：木曜が31日、金・土が空き枠
        Assert.Equal(new DateOnly(2026, 12, 31), weeks[4][4]);
        Assert.Null(weeks[4][5]);
        Assert.Null(weeks[4][6]);
    }

    /// <summary>
    /// 日曜始まりで28日の月（2026年2月）は、ちょうど4週になること
    /// </summary>
    [Fact]
    public void BuildMonthWeeks_February2026_IsExactlyFourWeeks()
    {
        // Act（実行）
        IReadOnlyList<IReadOnlyList<DateOnly?>> weeks = CalendarDisplay.BuildMonthWeeks(2026, 2);

        // Assert（検証）
        Assert.Equal(4, weeks.Count);
        Assert.Equal(new DateOnly(2026, 2, 1), weeks[0][0]);
        Assert.Equal(new DateOnly(2026, 2, 28), weeks[3][6]);
    }

    /// <summary>
    /// 土曜始まりで31日の月（2026年8月）は、6週になること
    /// </summary>
    [Fact]
    public void BuildMonthWeeks_August2026_IsSixWeeks()
    {
        // Act（実行）
        IReadOnlyList<IReadOnlyList<DateOnly?>> weeks = CalendarDisplay.BuildMonthWeeks(2026, 8);

        // Assert（検証）
        Assert.Equal(6, weeks.Count);
        Assert.Equal(new DateOnly(2026, 8, 1), weeks[0][6]);
        Assert.Equal(new DateOnly(2026, 8, 31), weeks[5][1]);
    }

    #endregion
}
