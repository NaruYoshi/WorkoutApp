namespace WorkoutApp.Shared.Display;

/// <summary>
/// 日付の表示ルール
/// ※端末の言語設定に左右されないよう、曜日は自前の対応表で表示
/// </summary>
public static class DateDisplay
{
    #region 定数

    /// <summary>
    /// 曜日の表示名（DayOfWeek の順 = 日曜始まり）
    /// </summary>
    private static readonly string[] WeekdayNames = ["日", "月", "火", "水", "木", "金", "土"];

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 月日と曜日の文字にする（例：12月28日（月））
    /// </summary>
    /// <param name="date">日付</param>
    /// <returns>表示用の文字</returns>
    public static string FormatMonthDay(DateOnly date)
    {
        return $"{date.Month}月{date.Day}日（{WeekdayNames[(int)date.DayOfWeek]}）";
    }

    /// <summary>
    /// 年月日と曜日の文字にする（例：2026年12月28日（月））
    /// </summary>
    /// <param name="date">日付</param>
    /// <returns>表示用の文字</returns>
    public static string FormatFull(DateOnly date)
    {
        return $"{date.Year}年{FormatMonthDay(date)}";
    }

    #endregion
}
