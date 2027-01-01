using System.Text.Json;
using Microsoft.JSInterop;

namespace WorkoutApp.Web.Services;

/// <summary>
/// ログイン情報（トークン）をブラウザの localStorage に保存するクラス
/// ※アプリを閉じても次に開いたときにログインしたままにするため
/// </summary>
/// <param name="js">JavaScript の呼び出し（localStorage の読み書きに使う）</param>
public sealed class AuthTokenStore(IJSRuntime js)
{
    #region 定数

    /// <summary>
    /// localStorage に保存するときの名前
    /// </summary>
    private const string StorageKey = "kinlog.auth";

    #endregion

    #region フィールド

    /// <summary>
    /// 読み込んだログイン情報（毎回 localStorage を読まないよう保持）
    /// </summary>
    private AuthTokens? _cache;

    /// <summary>
    /// localStorage を読み込み済みかどうか
    /// </summary>
    private bool _loaded;

    #endregion

    #region イベント

    /// <summary>
    /// ログイン情報が変わったとき（ログイン・ログアウト・ログイン切れ）に発生
    /// </summary>
    public event Action? Changed;

    #endregion

    #region 公開メソッド

    /// <summary>
    /// ログイン情報を取得
    /// </summary>
    /// <returns>ログイン情報（未ログインなら null）</returns>
    public async Task<AuthTokens?> GetAsync()
    {
        if (_loaded)
        {
            return _cache;
        }

        // 初回だけ localStorage から読み込み（壊れていたら未ログイン扱い）
        string? json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        try
        {
            _cache = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<AuthTokens>(json);
        }
        catch (JsonException)
        {
            _cache = null;
        }

        _loaded = true;
        return _cache;
    }

    /// <summary>
    /// ログイン・トークン更新で受け取ったトークンを保存
    /// </summary>
    /// <param name="tokens">APIが返したトークン</param>
    /// <param name="email">メールアドレス（null なら保存済みの値を引き継ぐ）</param>
    /// <returns>非同期処理</returns>
    public async Task SaveAsync(AccessTokenResponse tokens, string? email = null)
    {
        AuthTokens? current = await GetAsync();

        // 有効期限は「今＋有効秒数」で計算
        var saved = new AuthTokens(
            tokens.AccessToken,
            tokens.RefreshToken,
            DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn),
            email ?? current?.Email);

        // ログインしたとき（メールアドレスを渡されたとき・未ログインからの保存）だけ通知
        // ※トークン更新（ログイン中→ログイン中）は画面に関係ないため通知しない
        await WriteAsync(saved, notify: email is not null || current is null);
    }

    /// <summary>
    /// メールアドレスだけ更新（ユーザー情報を取得できたとき）
    /// </summary>
    /// <param name="email">メールアドレス</param>
    /// <returns>非同期処理</returns>
    public async Task SaveEmailAsync(string email)
    {
        AuthTokens? current = await GetAsync();
        if (current is null || current.Email == email)
        {
            return;
        }

        // 表示用の値だけなので、変わったことは通知しない
        _cache = current with { Email = email };
        await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(_cache));
    }

    /// <summary>
    /// ログイン情報を削除（ログアウト・ログイン切れ）
    /// </summary>
    /// <returns>非同期処理</returns>
    public async Task ClearAsync()
    {
        _cache = null;
        _loaded = true;
        await js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
        Changed?.Invoke();
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// ログイン情報を保存
    /// </summary>
    /// <param name="tokens">保存するログイン情報</param>
    /// <param name="notify">変わったことを通知するかどうか</param>
    /// <returns>非同期処理</returns>
    private async Task WriteAsync(AuthTokens tokens, bool notify)
    {
        _cache = tokens;
        _loaded = true;
        await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(tokens));

        if (notify)
        {
            Changed?.Invoke();
        }
    }

    #endregion
}
