using System.Net.Http.Headers;
using System.Net.Http.Json;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// APIのテストの共通処理（テストごとにアプリを起動し、HTTPリクエストを送って確認）
/// </summary>
public abstract class ApiTestBase : IAsyncLifetime
{
    #region フィールド

    /// <summary>
    /// テスト用のアプリ
    /// </summary>
    private readonly WorkoutApiFactory _factory = new();

    #endregion

    #region 定数

    /// <summary>
    /// テストで使うパスワード（8文字以上・英字と数字を含む）
    /// </summary>
    protected const string TestPassword = "password1";

    #endregion

    #region プロパティ

    /// <summary>
    /// テスト用のアプリにリクエストを送るクライアント（ログイン済み）
    /// </summary>
    protected HttpClient Client { get; private set; } = null!;

    #endregion

    #region 準備・後片付け

    /// <summary>
    /// テストごとの準備（アプリを起動し、ユーザーを登録してログインしたクライアントを作成）
    /// </summary>
    /// <returns>非同期処理</returns>
    public async Task InitializeAsync()
    {
        Client = await CreateClientForAsync("user@example.com");
    }

    /// <summary>
    /// テストごとの後片付け（アプリを終了してDBを破棄）
    /// </summary>
    /// <returns>非同期処理</returns>
    public Task DisposeAsync()
    {
        Client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }

    #endregion

    #region ログイン

    /// <summary>
    /// 未ログインのクライアントを作成
    /// </summary>
    /// <returns>トークンを持たないクライアント</returns>
    protected HttpClient CreateAnonymousClient()
    {
        return _factory.CreateClient();
    }

    /// <summary>
    /// ユーザーを登録してログインしたクライアントを作成
    /// </summary>
    /// <param name="email">メールアドレス</param>
    /// <returns>アクセストークンを付けて送るクライアント</returns>
    protected async Task<HttpClient> CreateClientForAsync(string email)
    {
        HttpClient client = _factory.CreateClient();

        // ユーザー登録
        HttpResponseMessage register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = TestPassword });
        register.EnsureSuccessStatusCode();

        // ログインしてアクセストークンを取得
        HttpResponseMessage login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = TestPassword });
        login.EnsureSuccessStatusCode();
        TokenResponse token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;

        // 以後のリクエストにアクセストークンを付ける
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return client;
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

    #region 型

    /// <summary>
    /// ログインAPIが返すトークン（テストで使う項目だけ）
    /// </summary>
    /// <param name="TokenType">トークンの種類（"Bearer"）</param>
    /// <param name="AccessToken">アクセストークン</param>
    /// <param name="ExpiresIn">アクセストークンの有効秒数</param>
    /// <param name="RefreshToken">更新用トークン</param>
    protected record TokenResponse(string TokenType, string AccessToken, long ExpiresIn, string RefreshToken);

    #endregion
}
