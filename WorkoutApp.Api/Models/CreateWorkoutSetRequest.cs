namespace WorkoutApp.Api.Models;

/// <summary>
/// トレーニング記録の登録リクエスト
/// </summary>
/// <param name="ExerciseName">種目名</param>
/// <param name="Weight">重量（kg）</param>
/// <param name="Reps">回数</param>
public record CreateWorkoutSetRequest(string ExerciseName, double Weight, int Reps);