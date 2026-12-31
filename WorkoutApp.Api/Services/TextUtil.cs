namespace WorkoutApp.Api.Services;

/// <summary>
/// 文字列の整形処理
/// </summary>
internal static class TextUtil
{
    #region 公開メソッド

    /// <summary>
    /// 前後の空白を除き、空なら null にする
    /// ※任意項目の「未入力」を DB 上で null に統一するため
    /// </summary>
    /// <param name="text">元の文字列</param>
    /// <returns>整形した文字列（空なら null）</returns>
    public static string? EmptyToNull(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    #endregion
}
