using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Shared.Dtos;

/// <summary>
/// 1か月分のカレンダー情報（APIが返す形）
/// </summary>
/// <param name="Year">年</param>
/// <param name="Month">月</param>
/// <param name="TrainingDays">その月のトレーニング日数（同じ日に何件あっても1日）</param>
/// <param name="Days">記録がある日の一覧（日付の順）</param>
public record CalendarMonthResponse(
    int Year,
    int Month,
    int TrainingDays,
    IReadOnlyList<CalendarDayResponse> Days);

/// <summary>
/// 記録がある1日分の情報（APIが返す形）
/// </summary>
/// <param name="Date">日付</param>
/// <param name="BodyParts">その日に鍛えた部位（重複なし、enum の順）</param>
public record CalendarDayResponse(DateOnly Date, IReadOnlyList<BodyPart> BodyParts);
