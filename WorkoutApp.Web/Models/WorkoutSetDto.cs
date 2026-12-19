namespace WorkoutApp.Web.Models;

/// <summary>
/// APIから受け取るトレーニング記録
/// </summary>
/// <param name="Id">記録ID</param>
/// <param name="ExerciseName">種目名</param>
/// <param name="Weight">重量（kg）</param>
/// <param name="Reps">回数</param>
/// <param name="PerformedOn">実施日</param>
public record WorkoutSetDto(int Id, string ExerciseName, double Weight, int Reps, DateOnly PerformedOn);