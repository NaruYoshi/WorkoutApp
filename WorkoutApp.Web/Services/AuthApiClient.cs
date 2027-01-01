using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WorkoutApp.Web.Services;

/// <summary>
/// ログイン関連のAPI（/api/auth）の呼び出し
/// ※トークンを付ける処理（AuthMessageHandler）を通らない、専用の HttpClient を使う
/// （トークン更新の中でトークン更新が走るのを防ぐため）
/// </summary>
/// <param name="http">APIにつながる HttpClient（トークンなし）</param>
/// <param name="logger">ログ出力先</param>
public sealed class AuthApiClient(HttpClient http, ILogger<AuthApiClient> logger)
{
    #region 公開メソッド

    /// <summary>
    /// ユーザーを登録
    /// </summary>
    /// <param name="email">メールアドレス</param>
    /// <param name="password">パスワード</param>
    /// <returns>結果（入力エラーなら項目ごとのエラー文つき）</returns>
    public async Task<AuthResult> RegisterAsync(string email, string password)
    {
        try
        {
            using HttpResponseMessage response = await http.PostAsJsonAsync("api/auth/register", new CredentialsRequest(email, password));

            if (response.IsSuccessStatusCode)
            {
                return new AuthResult(AuthStatus.Success);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                logger.LogWarning("ユーザー登録で入力エラー（400）");
                return new AuthResult(AuthStatus.ValidationError, Errors: await ReadRegisterErrorsAsync(response));
            }

            logger.LogError("ユーザー登録に失敗（ステータスコード：{StatusCode}）", (int)response.StatusCode);
            return new AuthResult(AuthStatus.Failed);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "ユーザー登録で通信に失敗");
            return new AuthResult(AuthStatus.NetworkError);
        }
    }

    /// <summary>
    /// ログイン
    /// </summary>
    /// <param name="email">メールアドレス</param>
    /// <param name="password">パスワード</param>
    /// <returns>結果（成功ならトークンつき）</returns>
    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        try
        {
            using HttpResponseMessage response = await http.PostAsJsonAsync("api/auth/login", new CredentialsRequest(email, password));

            if (response.IsSuccessStatusCode)
            {
                AccessTokenResponse? tokens = await response.Content.ReadFromJsonAsync<AccessTokenResponse>();
                return tokens is null ? new AuthResult(AuthStatus.Failed) : new AuthResult(AuthStatus.Success, tokens);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                // ロック中は ProblemDetails の detail が "LockedOut" になる
                string? detail = await ReadProblemDetailAsync(response);
                logger.LogWarning("ログインに失敗（401：{Detail}）", detail);
                return new AuthResult(detail == "LockedOut" ? AuthStatus.LockedOut : AuthStatus.InvalidCredentials);
            }

            logger.LogError("ログインに失敗（ステータスコード：{StatusCode}）", (int)response.StatusCode);
            return new AuthResult(AuthStatus.Failed);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "ログインで通信に失敗");
            return new AuthResult(AuthStatus.NetworkError);
        }
    }

    /// <summary>
    /// 更新用トークンで新しいトークンを取得
    /// </summary>
    /// <param name="refreshToken">更新用トークン</param>
    /// <returns>新しいトークン（更新用トークンが切れていた・通信できないなら null）</returns>
    public async Task<AccessTokenResponse?> RefreshAsync(string refreshToken)
    {
        try
        {
            using HttpResponseMessage response = await http.PostAsJsonAsync("api/auth/refresh", new RefreshRequest(refreshToken));

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<AccessTokenResponse>();
            }

            // 14日使わなかった場合など（ログインし直しが必要）
            logger.LogWarning("トークンの更新に失敗（ステータスコード：{StatusCode}）", (int)response.StatusCode);
            return null;
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "トークンの更新で通信に失敗");
            throw;
        }
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 登録APIの 400 から、エラー文を入力欄ごとにまとめて取り出す
    /// ※APIはエラーコード（DuplicateEmail など）ごとに返すため、画面の項目名に振り分け、同じ文は1つにする
    /// </summary>
    /// <param name="response">400 のレスポンス</param>
    /// <returns>項目名とエラー文の辞書</returns>
    private static async Task<IReadOnlyDictionary<string, string[]>> ReadRegisterErrorsAsync(HttpResponseMessage response)
    {
        Dictionary<string, string[]> errors;
        try
        {
            errors = (await response.Content.ReadFromJsonAsync<ValidationProblem>())?.Errors ?? [];
        }
        catch (JsonException)
        {
            errors = [];
        }

        // コードが Password で始まればパスワード欄、それ以外はメールアドレス欄に表示
        return errors
            .GroupBy(e => e.Key.StartsWith("Password", StringComparison.Ordinal) ? "Password" : "Email")
            .ToDictionary(g => g.Key, g => g.SelectMany(e => e.Value).Distinct().ToArray());
    }

    /// <summary>
    /// ProblemDetails の detail を読み取る
    /// </summary>
    /// <param name="response">失敗したレスポンス</param>
    /// <returns>detail（読めなければ null）</returns>
    private static async Task<string?> ReadProblemDetailAsync(HttpResponseMessage response)
    {
        try
        {
            return (await response.Content.ReadFromJsonAsync<ProblemDetail>())?.Detail;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    #endregion

    #region 内部クラス

    /// <summary>
    /// 400 のときに API が返す ValidationProblem のうち、必要な部分だけを受け取る型
    /// </summary>
    /// <param name="Errors">エラーコードとエラー文の辞書</param>
    private sealed record ValidationProblem(Dictionary<string, string[]>? Errors);

    /// <summary>
    /// 401 のときに API が返す ProblemDetails のうち、必要な部分だけを受け取る型
    /// </summary>
    /// <param name="Detail">失敗の理由（"Failed"・"LockedOut" など）</param>
    private sealed record ProblemDetail(string? Detail);

    #endregion
}
