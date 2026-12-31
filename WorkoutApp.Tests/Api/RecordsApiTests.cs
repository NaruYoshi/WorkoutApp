using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// 記録APIのテスト
/// </summary>
public class RecordsApiTests : ApiTestBase
{
    #region 一覧・取得（F-05）

    /// <summary>
    /// その日の記録だけが、登録順で返ること
    /// </summary>
    [Fact]
    public async Task GetList_ReturnsOnlyThatDayInIdOrder()
    {
        // Arrange（準備）
        ExerciseResponse bench = await PostExerciseAsync();
        ExerciseResponse squat = await PostExerciseAsync(new { name = "スクワット", category = "Free", bodyPart = "Legs", defaultSets = TestSets.Json(5, 5, 80) });
        await PostRecordAsync("2026-12-28", squat.Id);
        await PostRecordAsync("2026-12-27", bench.Id);
        await PostRecordAsync("2026-12-28", bench.Id);

        // Act（実行）
        List<RecordSummaryResponse>? list = await Client.GetFromJsonAsync<List<RecordSummaryResponse>>("/api/records?date=2026-12-28");

        // Assert（検証）
        Assert.NotNull(list);
        Assert.Equal(["スクワット", "ベンチプレス"], list.Select(r => r.ExerciseName));
        Assert.Equal([5, 3], list.Select(r => r.SetCount));
    }

    /// <summary>
    /// 日付がない・日付として読めない場合は、400が返ること
    /// </summary>
    /// <param name="url">リクエストURL</param>
    [Theory]
    [InlineData("/api/records")]
    [InlineData("/api/records?date=2026-13-01")]
    public async Task GetList_MissingOrInvalidDate_Returns400(string url)
    {
        // Act（実行）
        HttpResponseMessage response = await Client.GetAsync(url);

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// 存在しない記録を取得すると、404が返ること
    /// </summary>
    [Fact]
    public async Task GetById_Unknown_Returns404()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.GetAsync("/api/records/99");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region 追加（F-09、F-10）

    /// <summary>
    /// 種目から記録を追加すると、201と取得先URL、セット入りの詳細が返ること
    /// </summary>
    [Fact]
    public async Task Post_ValidRequest_Returns201WithSets()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();

        // Act（実行）
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/records", new { date = "2026-12-28", exerciseId = exercise.Id });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/records/1", response.Headers.Location?.AbsolutePath);
        RecordDetailResponse? created = await response.Content.ReadFromJsonAsync<RecordDetailResponse>();
        Assert.Equal(new DateOnly(2026, 12, 28), created!.Date);
        Assert.Equal(3, created.Sets.Count);
    }

    /// <summary>
    /// 削除済みの種目で記録を追加すると、400が返ること
    /// </summary>
    [Fact]
    public async Task Post_DeletedExercise_Returns400()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        await Client.DeleteAsync($"/api/exercises/{exercise.Id}");

        // Act（実行）
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/records", new { date = "2026-12-28", exerciseId = exercise.Id });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("ExerciseId", problem!.Errors.Keys);
    }

    /// <summary>
    /// 日付や種目IDがないと、400が返ること
    /// </summary>
    [Fact]
    public async Task Post_MissingFields_Returns400()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/records", new { });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion

    #region 更新（F-11〜F-13）

    /// <summary>
    /// 正しい内容で更新すると、204が返り、内容が変わること
    /// </summary>
    [Fact]
    public async Task Put_ValidRequest_Returns204AndUpdates()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        RecordDetailResponse record = await PostRecordAsync("2026-12-28", exercise.Id);

        // Act（実行）
        HttpResponseMessage response = await Client.PutAsJsonAsync($"/api/records/{record.Id}", new
        {
            url = "https://example.com/form",
            memo = "最後は補助あり",
            sets = new[]
            {
                new { setNumber = 1, reps = 10, weight = 60.0 },
                new { setNumber = 2, reps = 8, weight = 62.5 },
            },
        });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        RecordDetailResponse? saved = await Client.GetFromJsonAsync<RecordDetailResponse>($"/api/records/{record.Id}");
        Assert.Equal("最後は補助あり", saved!.Memo);
        Assert.Equal([new SetResponse(1, 10, 60), new SetResponse(2, 8, 62.5)], saved.Sets);
    }

    /// <summary>
    /// セットが0件・11件、SetNumber が飛んでいる、回数0は、すべて400が返ること
    /// </summary>
    /// <param name="setNumbers">送るセットの SetNumber（カンマ区切り、空なら0件）</param>
    /// <param name="reps">各セットの回数</param>
    [Theory]
    [InlineData("", 10)]
    [InlineData("1,2,3,4,5,6,7,8,9,10,11", 10)]
    [InlineData("1,3", 10)]
    [InlineData("1,2", 0)]
    public async Task Put_InvalidSets_Returns400(string setNumbers, int reps)
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        RecordDetailResponse record = await PostRecordAsync("2026-12-28", exercise.Id);
        var sets = setNumbers
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(n => new { setNumber = int.Parse(n), reps, weight = 60.0 })
            .ToArray();

        // Act（実行）
        HttpResponseMessage response = await Client.PutAsJsonAsync($"/api/records/{record.Id}", new { sets });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// 自重以外の種目で重量が空なら、400が返ること
    /// </summary>
    [Fact]
    public async Task Put_MissingWeightForFreeExercise_Returns400()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        RecordDetailResponse record = await PostRecordAsync("2026-12-28", exercise.Id);

        // Act（実行）
        HttpResponseMessage response = await Client.PutAsJsonAsync($"/api/records/{record.Id}",
            new { sets = new[] { new { setNumber = 1, reps = 10, weight = (double?)null } } });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Sets", problem!.Errors.Keys);
    }

    /// <summary>
    /// 自重の種目の記録は、重量が空でも保存できること
    /// </summary>
    [Fact]
    public async Task Put_BodyweightWithoutWeight_Returns204()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync(new { name = "懸垂", category = "Bodyweight", bodyPart = "Back", defaultSets = TestSets.Json(3, 8, null) });
        RecordDetailResponse record = await PostRecordAsync("2026-12-28", exercise.Id);

        // Act（実行）
        HttpResponseMessage response = await Client.PutAsJsonAsync($"/api/records/{record.Id}",
            new { sets = new[] { new { setNumber = 1, reps = 10, weight = (double?)null } } });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    /// <summary>
    /// 存在しない記録を更新すると、404が返ること
    /// </summary>
    [Fact]
    public async Task Put_Unknown_Returns404()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.PutAsJsonAsync("/api/records/99",
            new { sets = new[] { new { setNumber = 1, reps = 10, weight = 60.0 } } });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region 削除（F-14）

    /// <summary>
    /// 削除すると204が返り、取得すると404、もう一度削除しても404になること
    /// </summary>
    [Fact]
    public async Task Delete_Returns204ThenNotFound()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        RecordDetailResponse record = await PostRecordAsync("2026-12-28", exercise.Id);

        // Act（実行）
        HttpResponseMessage response = await Client.DeleteAsync($"/api/records/{record.Id}");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/records/{record.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync($"/api/records/{record.Id}")).StatusCode);
    }

    #endregion
}
