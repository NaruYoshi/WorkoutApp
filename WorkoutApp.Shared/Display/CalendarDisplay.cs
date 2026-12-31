using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Shared.Display;

/// <summary>
/// 1日の枠に出す部位マークの内容
/// </summary>
/// <param name="Visible">表示するマーク（左上から順）</param>
/// <param name="OverflowCount">表示しきれなかった部位の数（「+n」の n、なければ 0）</param>
public record DayBadges(IReadOnlyList<BodyPart> Visible, int OverflowCount);

/// <summary>
/// カレンダーの表示ルール
/// ※画面の外に出しておくことで、xUnit でテスト可能
/// </summary>
public static class CalendarDisplay
{
    #region 定数

    /// <summary>
    /// 1日の枠に並べられるマークの最大数（2×2）
    /// </summary>
    public const int MaxBadges = 4;

    /// <summary>
    /// 1週間の日数
    /// </summary>
    private const int DaysPerWeek = 7;

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 1日の枠に出すマークを決定
    /// ※4つ以下は全部、5つ以上は先頭3つと「+残りの数」
    /// </summary>
    /// <param name="bodyParts">その日の部位（enum の順）</param>
    /// <returns>表示するマークと「+n」の数</returns>
    public static DayBadges GetDayBadges(IReadOnlyList<BodyPart> bodyParts)
    {
        // 枠に収まる場合は全部表示
        if (bodyParts.Count <= MaxBadges)
        {
            return new DayBadges(bodyParts, 0);
        }

        // 収まらない場合は1枠を「+n」に使うため、先頭3つだけ表示
        int visibleCount = MaxBadges - 1;
        return new DayBadges(bodyParts.Take(visibleCount).ToList(), bodyParts.Count - visibleCount);
    }

    /// <summary>
    /// 月表示の日付の並びを作成（日曜始まり、1行 = 1週間）
    /// ※月の前後の空き枠は null
    /// </summary>
    /// <param name="year">年</param>
    /// <param name="month">月</param>
    /// <returns>週ごとの日付の一覧（4〜6行、各行7枠）</returns>
    public static IReadOnlyList<IReadOnlyList<DateOnly?>> BuildMonthWeeks(int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        int daysInMonth = DateTime.DaysInMonth(year, month);

        // 1日の前の空き枠（日曜 = 0 なので、曜日の数字がそのまま空き枠の数）
        var cells = new List<DateOnly?>();
        cells.AddRange(Enumerable.Repeat<DateOnly?>(null, (int)first.DayOfWeek));

        // 月の日付を順に追加
        for (int day = 0; day < daysInMonth; day++)
        {
            cells.Add(first.AddDays(day));
        }

        // 最終週の残りを空き枠で埋める
        while (cells.Count % DaysPerWeek != 0)
        {
            cells.Add(null);
        }

        // 7枠ずつに区切って週にする
        return cells.Chunk(DaysPerWeek)
            .Select(week => (IReadOnlyList<DateOnly?>)week)
            .ToList();
    }

    #endregion
}
