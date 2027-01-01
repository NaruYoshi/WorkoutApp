using System.Net;
using System.Net.Http.Headers;

namespace WorkoutApp.Web.Services;

/// <summary>
/// APIを呼ぶたびにアクセストークンを付ける処理
/// ※アクセストークンが切れていたら更新用トークンで取り直し、1回だけ送り直す
/// ※取り直せなければログイン情報を消す（画面はログイン画面へ移る）
/// </summary>
/// <param name="tokenStore">ログイン情報の保存先</param>
/// <param name="authApi">ログイン関連のAPI（トークン更新に使う）</param>
public sealed class AuthMessageHandler(AuthTokenStore tokenStore, AuthApiClient authApi) : DelegatingHandler
{
    #region 定数

    /// <summary>
    /// 有効期限の少し前に更新するための余裕（通信中に切れるのを防ぐ）
    /// </summary>
    private static readonly TimeSpan ExpiryMargin = TimeSpan.FromSeconds(30);

    #endregion

    #region フィールド

    /// <summary>
    /// トークン更新を同時に1つだけ行うための鍵
    /// ※画面が複数のAPIを同時に呼んでも、更新は1回で済ませる
    /// </summary>
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    #endregion

    #region オーバーライド

    /// <summary>
    /// リクエストにアクセストークンを付けて送信
    /// </summary>
    /// <param name="request">送るリクエスト</param>
    /// <param name="cancellationToken">キャンセル通知</param>
    /// <returns>レスポンス</returns>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        AuthTokens? tokens = await tokenStore.GetAsync();

        // 未ログインならトークンなしで送る（API が 401 を返す）
        if (tokens is null)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        // 期限切れが分かっていれば、送る前に取り直す
        if (tokens.ExpiresAt - ExpiryMargin <= DateTimeOffset.UtcNow)
        {
            tokens = await RefreshAsync(tokens.AccessToken);
            if (tokens is null)
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };
            }
        }

        // 送り直しに備え、本文を先に読み込んでおく（送信済みのリクエストは再送できないため）
        byte[]? body = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken);

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        // 401：サーバー側で切れていた場合などは、取り直して1回だけ送り直す
        AuthTokens? refreshed = await RefreshAsync(tokens.AccessToken);
        if (refreshed is null)
        {
            return response;
        }

        response.Dispose();
        using HttpRequestMessage retry = CloneRequest(request, body);
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        return await base.SendAsync(retry, cancellationToken);
    }

    /// <summary>
    /// 後片付け
    /// </summary>
    /// <param name="disposing">破棄中かどうか</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshLock.Dispose();
        }

        base.Dispose(disposing);
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// アクセストークンを取り直す
    /// </summary>
    /// <param name="failedAccessToken">使えなかったアクセストークン</param>
    /// <returns>新しいログイン情報（取り直せなければ null）</returns>
    private async Task<AuthTokens?> RefreshAsync(string failedAccessToken)
    {
        await _refreshLock.WaitAsync();
        try
        {
            // 待っている間にほかのリクエストが取り直していれば、それを使う
            AuthTokens? current = await tokenStore.GetAsync();
            if (current is null)
            {
                return null;
            }

            if (current.AccessToken != failedAccessToken)
            {
                return current;
            }

            // 更新用トークンで取り直し（切れていたらログイン情報を消してログイン画面へ）
            AccessTokenResponse? tokens = await authApi.RefreshAsync(current.RefreshToken);
            if (tokens is null)
            {
                await tokenStore.ClearAsync();
                return null;
            }

            await tokenStore.SaveAsync(tokens);
            return await tokenStore.GetAsync();
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    /// <summary>
    /// 送り直し用にリクエストを複製
    /// </summary>
    /// <param name="original">元のリクエスト</param>
    /// <param name="body">元の本文（なければ null）</param>
    /// <returns>複製したリクエスト</returns>
    private static HttpRequestMessage CloneRequest(HttpRequestMessage original, byte[]? body)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri) { Version = original.Version };

        // ヘッダー（Authorization は呼び出し元で付け直す）
        foreach (KeyValuePair<string, IEnumerable<string>> header in original.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        // 本文と Content-Type などの本文のヘッダー
        if (body is not null && original.Content is not null)
        {
            clone.Content = new ByteArrayContent(body);
            foreach (KeyValuePair<string, IEnumerable<string>> header in original.Content.Headers)
            {
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        // Blazor WebAssembly のブラウザ向け設定（fetch のオプションなど）
        foreach (KeyValuePair<string, object?> option in original.Options)
        {
            ((IDictionary<string, object?>)clone.Options).Add(option.Key, option.Value);
        }

        return clone;
    }

    #endregion
}
