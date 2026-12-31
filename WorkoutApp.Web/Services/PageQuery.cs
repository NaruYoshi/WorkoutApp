using System.Globalization;
using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Web.Services;

/// <summary>
/// URLのクエリ（?date=2026-12-28 や ?category=Free）と値の変換
/// ※画面の状態をURLに持たせ、別の画面から戻っても同じ状態で表示するため
/// </summary>
public static class PageQuery
{
    #region 定数

    /// <summary>
    /// クエリでの日付の形式
    /// </summary>
    private const string DateFormat = "yyyy-MM-dd";

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 今日の日付を取得
    /// ※ブラウザの現地時刻で決める（API側では「今日」を使わない）
    /// </summary>
    /// <returns>今日の日付</returns>
    public static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.Now);
    }

    /// <summary>
    /// 日付をクエリの形式（yyyy-MM-dd）にする
    /// </summary>
    /// <param name="date">日付</param>
    /// <returns>クエリ用の文字列</returns>
    public static string Format(DateOnly date)
    {
        return date.ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// クエリの日付を読み取る
    /// </summary>
    /// <param name="text">クエリの値</param>
    /// <returns>日付（ない・読めなければ null）</returns>
    public static DateOnly? ParseDate(string? text)
    {
        return DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date
            : null;
    }

    /// <summary>
    /// クエリの区分を読み取る
    /// </summary>
    /// <param name="text">クエリの値（例：Free）</param>
    /// <returns>区分（ない・読めなければ null）</returns>
    public static Category? ParseCategory(string? text)
    {
        // 数字の文字列（"5" など）は enum にない値になり得るため、IsDefined でも確認
        return Enum.TryParse(text, ignoreCase: true, out Category category) && Enum.IsDefined(category) && !int.TryParse(text, out _)
            ? category
            : null;
    }

    #endregion
}
