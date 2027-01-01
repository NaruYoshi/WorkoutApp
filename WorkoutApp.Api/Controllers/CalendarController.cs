using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using WorkoutApp.Api.Identity;
using WorkoutApp.Api.Services;
using WorkoutApp.Shared.Dtos;

namespace WorkoutApp.Api.Controllers;

/// <summary>
/// カレンダーのAPI（/api/calendar）
/// </summary>
/// <param name="service">カレンダーの集計機能 (DIで自動的に渡される)</param>
[ApiController]
[Route("api/[controller]")]
public class CalendarController(ICalendarService service) : ControllerBase
{
    #region 取得

    /// <summary>
    /// 1か月分のトレーニング日数と、日ごとの部位を取得
    /// 例：GET /api/calendar?year=2026&amp;month=12
    /// </summary>
    /// <param name="year">年（必須、1〜9999）</param>
    /// <param name="month">月（必須、1〜12）</param>
    /// <returns>200 とカレンダー情報（年・月がないか範囲外なら 400）</returns>
    [HttpGet]
    public async Task<ActionResult<CalendarMonthResponse>> GetMonth(
        [FromQuery, Required(ErrorMessage = "年を指定してください"), Range(1, 9999, ErrorMessage = "年は{1}〜{2}で指定してください")] int? year,
        [FromQuery, Required(ErrorMessage = "月を指定してください"), Range(1, 12, ErrorMessage = "月は{1}〜{2}で指定してください")] int? month)
    {
        return Ok(await service.GetMonthAsync(User.GetUserId(), year!.Value, month!.Value));
    }

    #endregion
}
