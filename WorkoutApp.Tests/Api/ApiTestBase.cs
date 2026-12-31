using System.Net.Http.Json;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// APIのテストの共通処理（テストごとにアプリを起動し、HTTPリクエストを送って確認）
/// </summary>
public abstract class ApiTestBase : IDisposable
{
    #region フィールド

    /// <summary>
    /// テスト用のアプリ
    /// </summary>
    private readonly WorkoutApiFactory _factory = new();

    #endregion

    #region プロパティ

    /// <summary>
    /// テスト用のアプリにリクエストを送るクライアント
    /// </summary>
    protected HttpClient Client { get; }

    #endregion

    #region 準備・後片付け

    /// <summary>
    /// テストごとの準備（アプリを起動してクライアントを作成）
    /// </summary>
    protected ApiTestBase()
    {
        Client = _factory.CreateClient();
    }

    /// <summary>
    /// テストごとの後片付け（アプリを終了してDBを破棄）
    /// </summary>
    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }

    #endregion

    #region 共通メソッド

    /// <summary>
    /// 種目を登録（テストの下準備）
    /// </summary>
    /// <param name="body">送るJSONの中身（省略時はフリーのベンチプレス）</param>
    /// <returns>登録した種目</returns>
    protected async Task<ExerciseResponse> PostExerciseAsync(object? body = null)
    {
        body ??= new { name = "ベンチプレス", category = "Free", bodyPart = "Chest", defaultSets = TestSets.Json(3, 10, 60) };

        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/exercises", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ExerciseResponse>())!;
    }

    /// <summary>
    /// 記録を追加（テストの下準備）
    /// </summary>
    /// <param name="date">実施日（yyyy-MM-dd）</param>
    /// <param name="exerciseId">種目ID</param>
    /// <returns>追加した記録の詳細</returns>
    protected async Task<RecordDetailResponse> PostRecordAsync(string date, int exerciseId)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync("/api/records", new { date, exerciseId });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RecordDetailResponse>())!;
    }

    #endregion
}
