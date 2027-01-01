using Microsoft.EntityFrameworkCore;
using WorkoutApp.Api.Data;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Api.Services;

/// <summary>
/// DBの記録からカレンダーを集計するクラス
/// ※削除済みの種目を使った記録も集計に含める
/// </summary>
/// <param name="db">トレーニング記録DBへのアクセス (DIで自動的に渡される)</param>
public class CalendarService(WorkoutDbContext db) : ICalendarService
{
    #region 公開メソッド

    /// <inheritdoc />
    public async Task<CalendarMonthResponse> GetMonthAsync(string userId, int year, int month)
    {
        // 月初と月末の日付
        var first = new DateOnly(year, month, 1);
        var last = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

        // ログイン中のユーザーの、その月の記録から「日付と部位の組み合わせ」を重複なしで取得
        // ※同じ日に胸の記録が2件あっても、(日付, 胸) は1行だけになる
        var rows = await db.WorkoutRecords
            .Where(r => r.Exercise.UserId == userId && r.Date >= first && r.Date <= last)
            .Select(r => new { r.Date, r.Exercise.BodyPart })
            .Distinct()
            .ToListAsync();

        // 日付ごとにまとめ、部位を enum の順に並べる
        List<CalendarDayResponse> days = rows
            .GroupBy(r => r.Date)
            .OrderBy(g => g.Key)
            .Select(g => new CalendarDayResponse(g.Key, g.Select(x => x.BodyPart).Order().ToList()))
            .ToList();

        // まとめた日の数がトレーニング日数（同じ日に何件あっても1日）
        return new CalendarMonthResponse(year, month, days.Count, days);
    }

    #endregion
}
