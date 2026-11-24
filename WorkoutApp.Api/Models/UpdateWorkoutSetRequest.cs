namespace WorkoutApp.Api.Models;

/// <summary>
/// トレーニング記録の更新リクエスト
/// </summary>
/// <param name="ExerciseName">種目名</param>
/// <param name="Weight">重量（kg）</param>
/// <param name="Reps">回数</param>
public record UpdateWorkoutSetRequest(string ExerciseName, double Weight, int Reps);