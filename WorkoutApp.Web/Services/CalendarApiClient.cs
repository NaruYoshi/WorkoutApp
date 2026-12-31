using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Web.Services;

/// <summary>
/// カレンダーAPIの呼び出し（/api/calendar）
/// </summary>
/// <param name="http">APIにつながる HttpClient（DIで自動的に渡される）</param>
/// <param name="logger">ログ出力先（DIで自動的に渡される）</param>
public class CalendarApiClient(HttpClient http, ILogger<CalendarApiClient> logger) : ApiClientBase(http, logger)
{
    #region 公開メソッド

    /// <summary>
    /// 1か月分のカレンダー情報を取得
    /// </summary>
    /// <param name="year">年</param>
    /// <param name="month">月</param>
    /// <returns>カレンダー情報</returns>
    public Task<ApiResult<CalendarMonthResponse>> GetMonthAsync(int year, int month)
    {
        return SendAsync<CalendarMonthResponse>(() => Http.GetAsync($"api/calendar?year={year}&month={month}"), "カレンダーの取得");
    }

    #endregion
}
