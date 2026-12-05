using System.Net;
using System.Net.Http.Json;
using WorkoutApp.Api.Models;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// トレーニング記録APIのテスト（HTTPリクエストを送って確認）
/// </summary>
public class WorkoutSetsApiTests : IDisposable
{
    #region フィールド

    /// <summary>
    /// テスト用のアプリ
    /// </summary>
    private readonly WorkoutApiFactory _factory = new();

    /// <summary>
    /// テスト用のアプリにリクエストを送るクライアント
    /// </summary>
    private readonly HttpClient _client;

    #endregion

    #region 準備・後片付け

    /// <summary>
    /// テストごとの準備（アプリを起動してクライアントを作成）
    /// </summary>
    public WorkoutSetsApiTests()
    {
        _client = _factory.CreateClient();
    }

    /// <summary>
    /// テストごとの後片付け（アプリを終了してDBを破棄）
    /// </summary>
    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    #endregion

    #region 登録

    /// <summary>
    /// 正しい内容で登録すると、201と取得先URLが返ること
    /// </summary>
    [Fact]
    public async Task Post_ValidRequest_Returns201WithLocation()
    {
        // Act（実行）
        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/workoutsets",
            new { exerciseName = "ベンチプレス", weight = 60, reps = 10, performedOn = "2026-11-25" });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/workoutsets/1", response.Headers.Location?.AbsolutePath);

        WorkoutSet? created = await response.Content.ReadFromJsonAsync<WorkoutSet>();
        Assert.NotNull(created);
        Assert.Equal(new DateOnly(2026, 11, 25), created.PerformedOn);
    }

    /// <summary>
    /// 不正な内容で登録すると、400が返ること
    /// </summary>
    [Fact]
    public async Task Post_InvalidRequest_Returns400()
    {
        // Act（実行）
        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/workoutsets",
            new { exerciseName = "", weight = -10, reps = 0 });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion

    #region 取得

    /// <summary>
    /// 存在しないIDを取得すると、404が返ること
    /// </summary>
    [Fact]
    public async Task GetById_NonExistentId_Returns404()
    {
        // Act（実行）
        HttpResponseMessage response = await _client.GetAsync("/api/workoutsets/99");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region 更新

    /// <summary>
    /// 実施日なしで更新すると400が返り、実施日が変わらないこと
    /// </summary>
    [Fact]
    public async Task Put_WithoutPerformedOn_Returns400AndKeepsDate()
    {
        // Arrange（準備）
        await _client.PostAsJsonAsync("/api/workoutsets",
            new { exerciseName = "ベンチプレス", weight = 60, reps = 10, performedOn = "2026-11-25" });

        // Act（実行）
        HttpResponseMessage response = await _client.PutAsJsonAsync("/api/workoutsets/1",
            new { exerciseName = "ベンチプレス", weight = 70, reps = 8 });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // 取り直しても、実施日が登録時のままであること
        WorkoutSet? fetched = await _client.GetFromJsonAsync<WorkoutSet>("/api/workoutsets/1");
        Assert.NotNull(fetched);
        Assert.Equal(new DateOnly(2026, 11, 25), fetched.PerformedOn);
    }

    #endregion

    #region 削除

    /// <summary>
    /// 削除すると204が返り、その後の取得で404が返ること
    /// </summary>
    [Fact]
    public async Task Delete_ExistingId_Returns204ThenGetReturns404()
    {
        // Arrange（準備）
        await _client.PostAsJsonAsync("/api/workoutsets",
            new { exerciseName = "ベンチプレス", weight = 60, reps = 10 });

        // Act（実行）
        HttpResponseMessage deleteResponse = await _client.DeleteAsync("/api/workoutsets/1");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // 取り直すと、見つからないこと
        HttpResponseMessage getResponse = await _client.GetAsync("/api/workoutsets/1");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    #endregion
}