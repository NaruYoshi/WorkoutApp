using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WorkoutApp.Shared.Dtos;
using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Tests.Api;

/// <summary>
/// ログイン関連のAPI（/api/auth）と、ユーザーごとのデータ分離のテスト
/// </summary>
public class AuthApiTests : ApiTestBase
{
    #region 未ログイン（F-18）

    /// <summary>
    /// 未ログインでは種目一覧を取得できず 401 になること
    /// </summary>
    [Fact]
    public async Task GetExercises_WithoutLogin_Returns401()
    {
        // Arrange（準備）
        using HttpClient anonymous = CreateAnonymousClient();

        // Act（実行）
        HttpResponseMessage response = await anonymous.GetAsync("/api/exercises");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    #endregion

    #region 新規登録・ログイン（F-18、F-19）

    /// <summary>
    /// 登録したメールアドレスとパスワードでログインでき、トークンが返ること
    /// </summary>
    [Fact]
    public async Task Register_ThenLogin_ReturnsTokens()
    {
        // Arrange（準備）
        using HttpClient anonymous = CreateAnonymousClient();
        var body = new { email = "new@example.com", password = TestPassword };
        (await anonymous.PostAsJsonAsync("/api/auth/register", body)).EnsureSuccessStatusCode();

        // Act（実行）
        HttpResponseMessage response = await anonymous.PostAsJsonAsync("/api/auth/login", body);

        // Assert（検証）
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        TokenResponse token = (await response.Content.ReadFromJsonAsync<TokenResponse>())!;
        Assert.Equal("Bearer", token.TokenType);
        Assert.False(string.IsNullOrEmpty(token.AccessToken));
        Assert.False(string.IsNullOrEmpty(token.RefreshToken));
        Assert.Equal(3600, token.ExpiresIn);
    }

    /// <summary>
    /// 登録済みのメールアドレスでは登録できず、日本語のエラーが返ること
    /// </summary>
    [Fact]
    public async Task Register_DuplicateEmail_ReturnsJapaneseError()
    {
        // Arrange（準備）
        using HttpClient anonymous = CreateAnonymousClient();

        // Act（実行）
        // ※ApiTestBase の準備で user@example.com は登録済み
        HttpResponseMessage response = await anonymous.PostAsJsonAsync("/api/auth/register",
            new { email = "user@example.com", password = TestPassword });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(AccountRules.DuplicateEmailMessage, await ReadErrorMessagesAsync(response));
    }

    /// <summary>
    /// ルールに合わないパスワードでは登録できず、日本語のエラーが返ること
    /// </summary>
    [Fact]
    public async Task Register_WeakPassword_ReturnsJapaneseErrors()
    {
        // Arrange（準備）
        using HttpClient anonymous = CreateAnonymousClient();

        // Act（実行）
        // ※7文字・数字なし・英字なし
        HttpResponseMessage response = await anonymous.PostAsJsonAsync("/api/auth/register",
            new { email = "weak@example.com", password = "あいうえおかき" });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        List<string> messages = await ReadErrorMessagesAsync(response);
        Assert.Contains(AccountRules.PasswordTooShortMessage, messages);
        Assert.Contains(AccountRules.PasswordRequiresDigitMessage, messages);
        Assert.Contains(AccountRules.PasswordRequiresLetterMessage, messages);
    }

    /// <summary>
    /// パスワードが違うとログインできず 401 になること
    /// </summary>
    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        // Arrange（準備）
        using HttpClient anonymous = CreateAnonymousClient();

        // Act（実行）
        HttpResponseMessage response = await anonymous.PostAsJsonAsync("/api/auth/login",
            new { email = "user@example.com", password = "wrongpass1" });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    #endregion

    #region ログイン状態の維持（F-20）

    /// <summary>
    /// 更新用トークンで新しいトークンを取得できること
    /// </summary>
    [Fact]
    public async Task Refresh_ValidToken_ReturnsNewTokens()
    {
        // Arrange（準備）
        using HttpClient anonymous = CreateAnonymousClient();
        var body = new { email = "refresh@example.com", password = TestPassword };
        (await anonymous.PostAsJsonAsync("/api/auth/register", body)).EnsureSuccessStatusCode();
        HttpResponseMessage login = await anonymous.PostAsJsonAsync("/api/auth/login", body);
        TokenResponse first = (await login.Content.ReadFromJsonAsync<TokenResponse>())!;

        // Act（実行）
        HttpResponseMessage response = await anonymous.PostAsJsonAsync("/api/auth/refresh",
            new { refreshToken = first.RefreshToken });

        // Assert（検証）
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        TokenResponse second = (await response.Content.ReadFromJsonAsync<TokenResponse>())!;
        Assert.False(string.IsNullOrEmpty(second.AccessToken));
    }

    #endregion

    #region ユーザーごとの分離（F-21）

    /// <summary>
    /// ほかのユーザーの種目は取得できず 404 になり、一覧にも出ないこと
    /// </summary>
    [Fact]
    public async Task GetExercise_OtherUsersExercise_Returns404()
    {
        // Arrange（準備）
        ExerciseResponse exercise = await PostExerciseAsync();
        using HttpClient other = await CreateClientForAsync("other@example.com");

        // Act（実行）
        HttpResponseMessage response = await other.GetAsync($"/api/exercises/{exercise.Id}");
        List<ExerciseResponse>? list = await other.GetFromJsonAsync<List<ExerciseResponse>>("/api/exercises");

        // Assert（検証）
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(list!);
    }

    #endregion

    #region 共通メソッド

    /// <summary>
    /// 登録APIのエラー応答（ValidationProblem）からメッセージをすべて取り出す
    /// </summary>
    /// <param name="response">エラー応答</param>
    /// <returns>メッセージの一覧</returns>
    private static async Task<List<string>> ReadErrorMessagesAsync(HttpResponseMessage response)
    {
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // errors は { "エラーコード": ["メッセージ", ...] } の形
        return json.RootElement.GetProperty("errors")
            .EnumerateObject()
            .SelectMany(p => p.Value.EnumerateArray())
            .Select(m => m.GetString() ?? "")
            .ToList();
    }

    #endregion
}
