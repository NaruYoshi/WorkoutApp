namespace WorkoutApp.Web.Services;

#region APIとやり取りする型

/// <summary>
/// 登録・ログインAPIに送る内容
/// ※Identity の型は WebAssembly では使えないため、同じ形の型を画面側で定義
/// </summary>
/// <param name="Email">メールアドレス</param>
/// <param name="Password">パスワード</param>
public sealed record CredentialsRequest(string Email, string Password);

/// <summary>
/// トークン更新APIに送る内容
/// </summary>
/// <param name="RefreshToken">更新用トークン</param>
public sealed record RefreshRequest(string RefreshToken);

/// <summary>
/// ログイン・トークン更新APIが返すトークン
/// </summary>
/// <param name="TokenType">トークンの種類（"Bearer"）</param>
/// <param name="AccessToken">アクセストークン（APIを呼ぶときに付ける）</param>
/// <param name="ExpiresIn">アクセストークンの有効秒数</param>
/// <param name="RefreshToken">更新用トークン（アクセストークンが切れたら、これで取り直す）</param>
public sealed record AccessTokenResponse(string TokenType, string AccessToken, long ExpiresIn, string RefreshToken);

/// <summary>
/// ユーザー情報APIが返す内容（使う項目だけ）
/// </summary>
/// <param name="Email">メールアドレス</param>
public sealed record UserInfoResponse(string Email);

#endregion

#region 画面側で保存する型

/// <summary>
/// ブラウザに保存するログイン情報
/// </summary>
/// <param name="AccessToken">アクセストークン</param>
/// <param name="RefreshToken">更新用トークン</param>
/// <param name="ExpiresAt">アクセストークンの有効期限</param>
/// <param name="Email">ログイン中のメールアドレス（通信できないときの表示用）</param>
public sealed record AuthTokens(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt, string? Email);

#endregion

#region 結果

/// <summary>
/// 登録・ログインの結果の種類
/// </summary>
public enum AuthStatus
{
    /// <summary>
    /// 成功
    /// </summary>
    Success,

    /// <summary>
    /// メールアドレスかパスワードが違う（ログイン）
    /// </summary>
    InvalidCredentials,

    /// <summary>
    /// 続けて間違えたため一時的にロック中（ログイン）
    /// </summary>
    LockedOut,

    /// <summary>
    /// 入力エラー（登録）
    /// </summary>
    ValidationError,

    /// <summary>
    /// 通信できない
    /// </summary>
    NetworkError,

    /// <summary>
    /// その他の失敗
    /// </summary>
    Failed,
}

/// <summary>
/// 登録・ログインの結果
/// </summary>
/// <param name="Status">結果の種類</param>
/// <param name="Tokens">ログインできたときのトークン</param>
/// <param name="Errors">入力エラーのときの、項目名とエラー文の辞書</param>
public sealed record AuthResult(
    AuthStatus Status,
    AccessTokenResponse? Tokens = null,
    IReadOnlyDictionary<string, string[]>? Errors = null);

#endregion
