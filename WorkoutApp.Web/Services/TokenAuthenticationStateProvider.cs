using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace WorkoutApp.Web.Services;

/// <summary>
/// 画面に「ログインしているかどうか」を伝えるクラス
/// ※保存したトークンでユーザー情報APIを呼び、メールアドレスを取得
/// ※ログイン・ログアウト・ログイン切れのときは、画面に変更を通知（未ログインならログイン画面へ）
/// </summary>
public sealed class TokenAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    #region 定数

    /// <summary>
    /// ログイン状態の種類の名前（空でなければ「ログイン済み」として扱われる）
    /// </summary>
    private const string AuthenticationType = "Bearer";

    #endregion

    #region フィールド

    /// <summary>
    /// 未ログインの状態
    /// </summary>
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    /// <summary>
    /// APIにつながる HttpClient（トークンを付ける処理つき）
    /// </summary>
    private readonly HttpClient _http;

    /// <summary>
    /// ログイン情報の保存先
    /// </summary>
    private readonly AuthTokenStore _tokenStore;

    /// <summary>
    /// ログ出力先
    /// </summary>
    private readonly ILogger<TokenAuthenticationStateProvider> _logger;

    /// <summary>
    /// 確認済みのログイン状態（画面を移るたびにAPIを呼ばないよう保持）
    /// </summary>
    private Task<AuthenticationState>? _current;

    #endregion

    #region 初期化

    /// <summary>
    /// 初期化（ログイン情報が変わったら通知するよう登録）
    /// </summary>
    /// <param name="http">APIにつながる HttpClient（トークンを付ける処理つき）</param>
    /// <param name="tokenStore">ログイン情報の保存先</param>
    /// <param name="logger">ログ出力先</param>
    public TokenAuthenticationStateProvider(HttpClient http, AuthTokenStore tokenStore, ILogger<TokenAuthenticationStateProvider> logger)
    {
        _http = http;
        _tokenStore = tokenStore;
        _logger = logger;
        _tokenStore.Changed += HandleTokensChanged;
    }

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 現在のログイン状態を取得
    /// </summary>
    /// <returns>ログイン状態</returns>
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return _current ??= LoadStateAsync();
    }

    /// <summary>
    /// 後片付け（イベントの登録を解除）
    /// </summary>
    public void Dispose()
    {
        _tokenStore.Changed -= HandleTokensChanged;
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 保存したトークンからログイン状態を作成
    /// </summary>
    /// <returns>ログイン状態</returns>
    private async Task<AuthenticationState> LoadStateAsync()
    {
        AuthTokens? tokens = await _tokenStore.GetAsync();
        if (tokens is null)
        {
            return Anonymous;
        }

        try
        {
            // ユーザー情報を取得（アクセストークンが切れていれば AuthMessageHandler が取り直す）
            using HttpResponseMessage response = await _http.GetAsync("api/auth/manage/info");
            if (response.IsSuccessStatusCode)
            {
                UserInfoResponse? info = await response.Content.ReadFromJsonAsync<UserInfoResponse>();
                if (info is not null)
                {
                    await _tokenStore.SaveEmailAsync(info.Email);
                    return CreateState(info.Email);
                }
            }

            // 401：取り直しもできなかった（ログイン情報は AuthMessageHandler が削除済み）
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return Anonymous;
            }

            _logger.LogError("ユーザー情報の取得に失敗（ステータスコード：{StatusCode}）", (int)response.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            // 通信できないときはログイン済みとして扱う（電波が悪いだけでログアウトさせない）
            _logger.LogWarning(ex, "ユーザー情報の取得で通信に失敗");
        }

        // 確認できなかったときは、保存済みのメールアドレスでログイン済みとして扱う
        return CreateState(tokens.Email);
    }

    /// <summary>
    /// ログイン済みの状態を作成
    /// </summary>
    /// <param name="email">メールアドレス（不明なら null）</param>
    /// <returns>ログイン状態</returns>
    private static AuthenticationState CreateState(string? email)
    {
        var claims = new List<Claim>();
        if (!string.IsNullOrEmpty(email))
        {
            claims.Add(new Claim(ClaimTypes.Name, email));
            claims.Add(new Claim(ClaimTypes.Email, email));
        }

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationType)));
    }

    /// <summary>
    /// ログイン情報が変わったら、状態を確認し直して画面に通知
    /// </summary>
    private void HandleTokensChanged()
    {
        _current = LoadStateAsync();
        NotifyAuthenticationStateChanged(_current);
    }

    #endregion
}
