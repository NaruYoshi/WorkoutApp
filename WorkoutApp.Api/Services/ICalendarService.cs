using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Api.Services;

/// <summary>
/// カレンダーの集計機能
/// </summary>
public interface ICalendarService
{
    /// <summary>
    /// 1か月分のトレーニング日数と、日ごとの部位を集計
    /// </summary>
    /// <param name="userId">ログイン中のユーザーID</param>
    /// <param name="year">年（1〜9999）</param>
    /// <param name="month">月（1〜12）</param>
    /// <returns>その月のカレンダー情報</returns>
    Task<CalendarMonthResponse> GetMonthAsync(string userId, int year, int month);
}
