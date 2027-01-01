using WorkoutApp.Api.Data;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Services;

/// <summary>
/// CalendarService のテスト
/// </summary>
public class CalendarServiceTests : SqliteServiceTestBase
{
    #region 集計（F-01〜F-03）

    /// <summary>
    /// 前月末と翌月初の記録は、その月の集計に入らないこと
    /// </summary>
    [Fact]
    public async Task GetMonth_ExcludesRecordsOutsideTheMonth()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();
        await CreateRecordAsync(new DateOnly(2026, 11, 30), exercise.Id);
        await CreateRecordAsync(new DateOnly(2026, 12, 1), exercise.Id);
        await CreateRecordAsync(new DateOnly(2026, 12, 31), exercise.Id);
        await CreateRecordAsync(new DateOnly(2027, 1, 1), exercise.Id);

        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        Assert.Equal(2, month.TrainingDays);
        Assert.Equal([new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)], month.Days.Select(d => d.Date));
    }

    /// <summary>
    /// 同じ日に記録が2件あっても、トレーニング日数は1日であること
    /// </summary>
    [Fact]
    public async Task GetMonth_TwoRecordsOnSameDay_CountsAsOneDay()
    {
        // Arrange（準備）
        ExerciseResponse bench = await CreateExerciseAsync("ベンチプレス", bodyPart: BodyPart.Chest);
        ExerciseResponse squat = await CreateExerciseAsync("スクワット", bodyPart: BodyPart.Legs);
        await CreateRecordAsync(new DateOnly(2026, 12, 28), bench.Id);
        await CreateRecordAsync(new DateOnly(2026, 12, 28), squat.Id);

        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        Assert.Equal(1, month.TrainingDays);
    }

    /// <summary>
    /// 同じ部位の記録が2件あっても部位は1つだけで、部位は enum の順に並ぶこと
    /// </summary>
    [Fact]
    public async Task GetMonth_BodyPartsAreDistinctAndInEnumOrder()
    {
        // Arrange（準備）（わざと enum と違う順に登録）
        ExerciseResponse squat = await CreateExerciseAsync("スクワット", bodyPart: BodyPart.Legs);
        ExerciseResponse bench = await CreateExerciseAsync("ベンチプレス", bodyPart: BodyPart.Chest);
        ExerciseResponse dumbbell = await CreateExerciseAsync("ダンベルプレス", bodyPart: BodyPart.Chest);
        ExerciseResponse row = await CreateExerciseAsync("ローイング", bodyPart: BodyPart.Back);
        var day = new DateOnly(2026, 12, 28);
        await CreateRecordAsync(day, squat.Id);
        await CreateRecordAsync(day, bench.Id);
        await CreateRecordAsync(day, dumbbell.Id);
        await CreateRecordAsync(day, row.Id);

        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        CalendarDayResponse result = Assert.Single(month.Days);
        Assert.Equal([BodyPart.Chest, BodyPart.Back, BodyPart.Legs], result.BodyParts);
    }

    /// <summary>
    /// 記録がない月は、日数 0 で空の一覧になること
    /// </summary>
    [Fact]
    public async Task GetMonth_NoRecords_ReturnsZeroDays()
    {
        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        Assert.Equal(2026, month.Year);
        Assert.Equal(12, month.Month);
        Assert.Equal(0, month.TrainingDays);
        Assert.Empty(month.Days);
    }

    #endregion

    #region 種目・記録の変更との関係（F-08、F-09、F-14）

    /// <summary>
    /// 種目の部位を更新すると、カレンダーの部位も変わること
    /// </summary>
    [Fact]
    public async Task GetMonth_ReflectsExerciseBodyPartChange()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(bodyPart: BodyPart.Chest);
        await CreateRecordAsync(new DateOnly(2026, 12, 28), exercise.Id);
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new ExerciseService(db).UpdateAsync(UserA, exercise.Id, new SaveExerciseRequest
            {
                Name = exercise.Name,
                Category = exercise.Category,
                BodyPart = BodyPart.Shoulders,
                DefaultSets = TestSets.Create(3, 10, 60),
            });
        }

        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        Assert.Equal([BodyPart.Shoulders], Assert.Single(month.Days).BodyParts);
    }

    /// <summary>
    /// 削除した種目を使った記録も、カレンダーに出続けること
    /// </summary>
    [Fact]
    public async Task GetMonth_IncludesRecordsOfDeletedExercise()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();
        await CreateRecordAsync(new DateOnly(2026, 12, 28), exercise.Id);
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new ExerciseService(db).DeleteAsync(UserA, exercise.Id);
        }

        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        Assert.Equal(1, month.TrainingDays);
    }

    /// <summary>
    /// 記録を削除すると、カレンダーの集計からも消えること
    /// </summary>
    [Fact]
    public async Task GetMonth_ExcludesDeletedRecords()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync();
        RecordDetailResponse record = await CreateRecordAsync(new DateOnly(2026, 12, 28), exercise.Id);
        using (WorkoutDbContext db = CreateDbContext())
        {
            await new RecordService(db).DeleteAsync(UserA, record.Id);
        }

        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        Assert.Equal(0, month.TrainingDays);
        Assert.Empty(month.Days);
    }

    #endregion

    #region ユーザーごとの分離（F-21）

    /// <summary>
    /// ほかのユーザーの記録はカレンダーの集計に入らないこと
    /// </summary>
    [Fact]
    public async Task GetMonth_ExcludesOtherUsersRecords()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await CreateExerciseAsync(userId: UserB);
        await CreateRecordAsync(new DateOnly(2026, 12, 28), exercise.Id, UserB);

        // Act（実行）
        CalendarMonthResponse month = await GetMonthAsync(2026, 12);

        // Assert（検証）
        Assert.Equal(0, month.TrainingDays);
        Assert.Empty(month.Days);
    }

    #endregion

    #region 共通メソッド

    /// <summary>
    /// 新しい DbContext でカレンダーを集計
    /// </summary>
    /// <param name="year">年</param>
    /// <param name="month">月</param>
    /// <returns>集計結果</returns>
    private async Task<CalendarMonthResponse> GetMonthAsync(int year, int month)
    {
        using WorkoutDbContext db = CreateDbContext();
        return await new CalendarService(db).GetMonthAsync(UserA, year, month);
    }

    #endregion
}
