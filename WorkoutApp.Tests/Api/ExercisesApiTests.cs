using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// 種目APIのテスト
/// </summary>
public class ExercisesApiTests : ApiTestBase
{
    #region 登録（F-07）

    /// <summary>
    /// 正しい内容で登録すると、201と取得先URLが返り、enum は文字列で返ること
    /// </summary>
    [Fact]
    public async Task Post_ValidRequest_Returns201WithLocation()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/exercises",
            new { name = "ベンチプレス", category = "Free", bodyPart = "Chest", defaultSets = TestSets.Json(3, 10, 60) });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/exercises/1", response.Headers.Location?.AbsolutePath);

        string json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"category\":\"Free\"", json);
        Assert.Contains("\"bodyPart\":\"Chest\"", json);
    }

    /// <summary>
    /// 名前が空・セット数11・回数0は、それぞれ400と項目ごとのエラーが返ること
    /// </summary>
    /// <param name="field">エラーになるはずの項目名</param>
    /// <param name="name">種目名</param>
    /// <param name="setCount">セット数</param>
    /// <param name="reps">回数</param>
    [Theory]
    [InlineData("Name", "", 3, 10)]
    [InlineData("DefaultSets", "ベンチプレス", 11, 10)]
    [InlineData("DefaultSets[0].Reps", "ベンチプレス", 3, 0)]
    public async Task Post_InvalidValue_Returns400WithFieldError(string field, string name, int setCount, int reps)
    {
        // Act（実行）
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/exercises",
            new { name, category = "Free", bodyPart = "Chest", defaultSets = TestSets.Json(setCount, reps, 60) });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(field, problem.Errors.Keys);
    }

    /// <summary>
    /// 自重の種目は、重量が空でも登録できること
    /// </summary>
    [Fact]
    public async Task Post_BodyweightWithoutWeight_Returns201()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/exercises",
            new { name = "懸垂", category = "Bodyweight", bodyPart = "Back", defaultSets = TestSets.Json(3, 8, null) });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    /// <summary>
    /// フリーの種目で重量が空なら、400が返ること
    /// </summary>
    [Fact]
    public async Task Post_FreeWithoutWeight_Returns400()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/exercises",
            new { name = "ベンチプレス", category = "Free", bodyPart = "Chest", defaultSets = TestSets.Json(3, 10, null) });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("DefaultSets[0].Weight", problem!.Errors.Keys);
    }

    /// <summary>
    /// enum にない区分（数字を含む）や、http・https 以外のURLは400が返ること
    /// </summary>
    /// <param name="category">区分（JSONの値）</param>
    /// <param name="url">URL</param>
    [Theory]
    [InlineData("\"Cardio\"", null)]
    [InlineData("99", null)]
    [InlineData("\"Free\"", "ftp://example.com")]
    public async Task Post_InvalidCategoryOrUrl_Returns400(string category, string? url)
    {
        // Arrange（準備）（区分を文字列・数字のどちらでも送れるよう、JSONを直接組み立てる）
        string urlJson = url is null ? "null" : $"\"{url}\"";
        string json = $$"""
            {"name":"ベンチプレス","category":{{category}},"bodyPart":"Chest","defaultSets":[{"setNumber":1,"reps":10,"weight":60}],"url":{{urlJson}}}
            """;

        // Act（実行）
        HttpResponseMessage response = await Client.PostAsync("/api/exercises",
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion

    #region 取得・一覧（F-06）

    /// <summary>
    /// 区分を指定すると、その区分の種目だけが返ること
    /// </summary>
    [Fact]
    public async Task GetList_WithCategory_ReturnsOnlyThatCategory()
    {
        // Arrange（準備）
        await PostExerciseAsync();
        await PostExerciseAsync(new { name = "チェストプレス", category = "Machine", bodyPart = "Chest", defaultSets = TestSets.Json(3, 12, 40) });

        // Act（実行）
        List<ExerciseResponse>? list = await Client.GetFromJsonAsync<List<ExerciseResponse>>("/api/exercises?category=Machine");

        // Assert（検証）
        ExerciseResponse only = Assert.Single(list!);
        Assert.Equal("チェストプレス", only.Name);
        Assert.Equal(Category.Machine, only.Category);
    }

    /// <summary>
    /// enum にない区分で一覧を取得すると、400が返ること
    /// </summary>
    [Fact]
    public async Task GetList_UnknownCategory_Returns400()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.GetAsync("/api/exercises?category=Cardio");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// 存在しない種目を取得すると、404が返ること
    /// </summary>
    [Fact]
    public async Task GetById_Unknown_Returns404()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.GetAsync("/api/exercises/99");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region 更新（F-08）

    /// <summary>
    /// 更新すると204が返り、取得すると更新後の内容になること
    /// </summary>
    [Fact]
    public async Task Put_ValidRequest_Returns204AndUpdates()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();

        // Act（実行）
        HttpResponseMessage response = await Client.PutAsJsonAsync($"/api/exercises/{exercise.Id}",
            new { name = "インクラインベンチプレス", category = "Free", bodyPart = "Shoulders", defaultSets = TestSets.Json(4, 8, 50) });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        ExerciseResponse? updated = await Client.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{exercise.Id}");
        Assert.Equal("インクラインベンチプレス", updated!.Name);
        Assert.Equal(BodyPart.Shoulders, updated.BodyPart);
        Assert.Equal(4, updated.DefaultSets.Count);
    }

    /// <summary>
    /// 存在しない種目を更新すると、404が返ること
    /// </summary>
    [Fact]
    public async Task Put_Unknown_Returns404()
    {
        // Act（実行）
        HttpResponseMessage response = await Client.PutAsJsonAsync("/api/exercises/99",
            new { name = "ベンチプレス", category = "Free", bodyPart = "Chest", defaultSets = TestSets.Json(3, 10, 60) });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region 削除（F-09）

    /// <summary>
    /// 削除すると204が返り、一覧に出ず、取得すると404になること
    /// </summary>
    [Fact]
    public async Task Delete_Returns204AndHidesExercise()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();

        // Act（実行）
        HttpResponseMessage response = await Client.DeleteAsync($"/api/exercises/{exercise.Id}");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/exercises/{exercise.Id}")).StatusCode);
        Assert.Empty((await Client.GetFromJsonAsync<List<ExerciseResponse>>("/api/exercises?category=Free"))!);
    }

    /// <summary>
    /// 削除済みの種目をもう一度削除すると、404が返ること
    /// </summary>
    [Fact]
    public async Task Delete_AlreadyDeleted_Returns404()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        await Client.DeleteAsync($"/api/exercises/{exercise.Id}");

        // Act（実行）
        HttpResponseMessage response = await Client.DeleteAsync($"/api/exercises/{exercise.Id}");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion
}
