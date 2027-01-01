namespace WorkoutApp.Shared.Validation;

/// <summary>
/// ログイン後に戻る画面のURL（?returnUrl=）のルール
/// ※?returnUrl= は誰でもURLに書けるため、外部サイトへ飛ばされないよう、アプリ内の相対URLだけを通す
/// ※「危ない形を弾く」方式だと抜け道（タブ文字や \ など）が残るため、「使ってよい文字だけ通す」方式にする
/// </summary>
public static class ReturnUrlRules
{
    #region 定数

    /// <summary>
    /// 戻り先URLの最大文字数（アプリの画面のURLはこれより十分短い）
    /// </summary>
    public const int MaxLength = 200;

    /// <summary>
    /// 戻り先に問題があるときに移る画面（カレンダー）
    /// </summary>
    public const string DefaultUrl = "";

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 戻り先URLを、アプリ内の安全な相対URLにする
    /// </summary>
    /// <param name="returnUrl">クエリの returnUrl（例：records/3、?date=2026-12-28）</param>
    /// <returns>アプリ内の相対URL（使えない値・空ならカレンダー画面の ""）</returns>
    public static string Sanitize(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl) || returnUrl.Length > MaxLength)
        {
            return DefaultUrl;
        }

        // 使ってよい文字（英数字と / ? = & - _ .）以外が1文字でもあれば使わない
        // ※「:」（https: など）・「\」・「%」・空白やタブなどの制御文字はここで弾かれる
        if (!returnUrl.All(IsAllowedChar))
        {
            return DefaultUrl;
        }

        // 「//」で始まるものは別サイト指定（//evil.example）の形のため使わない
        if (returnUrl.StartsWith("//", StringComparison.Ordinal))
        {
            return DefaultUrl;
        }

        // 先頭の「/」を外し、必ず相対URLにする
        string url = returnUrl.TrimStart('/');

        // ログイン・新規登録の画面へは戻さない（ログインし直しの繰り返しを防止）
        if (IsAuthPage(url))
        {
            return DefaultUrl;
        }

        return url;
    }

    #endregion

    #region 非公開メソッド

    /// <summary>
    /// 戻り先URLに使ってよい文字か確認
    /// </summary>
    /// <param name="c">文字</param>
    /// <returns>使ってよければ true</returns>
    private static bool IsAllowedChar(char c)
    {
        return char.IsAsciiLetterOrDigit(c) || c is '/' or '?' or '=' or '&' or '-' or '_' or '.';
    }

    /// <summary>
    /// ログイン・新規登録の画面か確認
    /// </summary>
    /// <param name="url">先頭の「/」を外したURL</param>
    /// <returns>ログイン・新規登録の画面なら true</returns>
    private static bool IsAuthPage(string url)
    {
        // 「login」「login?…」「login/…」の形だけを対象にする（「loginhistory」などは対象外）
        string path = url.Split('?', '/')[0];
        return path.Equals("login", StringComparison.OrdinalIgnoreCase)
            || path.Equals("register", StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}
