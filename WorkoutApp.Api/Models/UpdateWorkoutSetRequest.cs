using System.ComponentModel.DataAnnotations;

namespace WorkoutApp.Api.Models;

/// <summary>
/// トレーニング記録の更新リクエスト
/// </summary>
/// <param name="ExerciseName">種目名</param>
/// <param name="Weight">重量（kg）</param>
/// <param name="Reps">回数</param>
/// <param name="PerformedOn">トレーニング実施日</param>
public record UpdateWorkoutSetRequest(
    [Required(ErrorMessage = "種目名を入力してください")]
    [StringLength(50, ErrorMessage = "種目名は50文字以内で入力してください")]
    string ExerciseName,

    [Range(0.1, 1000, ErrorMessage = "重量は0.1〜1000kgで入力してください")]
    double Weight,

    [Range(1, 1000, ErrorMessage = "回数は1〜1000回で入力してください")]
    int Reps,
    
    [Required(ErrorMessage = "実施日を入力してください")]
    DateOnly? PerformedOn);