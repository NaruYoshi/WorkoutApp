using System.Net;
using System.Net.Http.Json;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// カレンダーAPIのテスト
/// </summary>
public class CalendarApiTests : ApiTestBase
{
    #region 取得（F-01〜F-03）

    /// <summary>
    /// 年と月を指定すると、200とその月の集計が返ること
    /// </summary>
    [Fact]
    public async Task Get_ValidMonth_Returns200WithDays()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        await PostRecordAsync("2026-12-28", exercise.Id);

        // Act（実行）
        CalendarMonthResponse? month = await Client.GetFromJsonAsync<CalendarMonthResponse>("/api/calendar?year=2026&month=12");

        // Assert（検証）
        Assert.NotNull(month);
        Assert.Equal(1, month.TrainingDays);
        CalendarDayResponse day = Assert.Single(month.Days);
        Assert.Equal(new DateOnly(2026, 12, 28), day.Date);
        Assert.Equal([BodyPart.Chest], day.BodyParts);
    }

    /// <summary>
    /// 日付は yyyy-MM-dd、部位は文字列の JSON で返ること
    /// </summary>
    [Fact]
    public async Task Get_ReturnsDateAndEnumAsStrings()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        await PostRecordAsync("2026-12-28", exercise.Id);

        // Act（実行）
        string json = await Client.GetStringAsync("/api/calendar?year=2026&month=12");

        // Assert（検証）
        Assert.Contains("\"date\":\"2026-12-28\"", json);
        Assert.Contains("\"bodyParts\":[\"Chest\"]", json);
    }

    /// <summary>
    /// 月が範囲外、年や月がない場合は、400が返ること
    /// </summary>
    /// <param name="url">リクエストURL</param>
    [Theory]
    [InlineData("/api/calendar?year=2026&month=13")]
    [InlineData("/api/calendar?year=2026&month=0")]
    [InlineData("/api/calendar?month=12")]
    [InlineData("/api/calendar?year=2026")]
    public async Task Get_InvalidQuery_Returns400(string url)
    {
        // Act（実行）
        HttpResponseMessage response = await Client.GetAsync(url);

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion
}
