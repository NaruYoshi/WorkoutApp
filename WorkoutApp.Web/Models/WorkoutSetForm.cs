using System.ComponentModel.DataAnnotations;

namespace WorkoutApp.Web.Models;

/// <summary>
/// トレーニング記録の入力フォーム
/// </summary>
public class WorkoutSetForm
{
    #region プロパティ

    /// <summary>
    /// 種目名
    /// </summary>
    [Required(ErrorMessage = "種目名を入力してください")]
    [StringLength(50, ErrorMessage = "種目名は50文字以内で入力してください")]
    public string ExerciseName { get; set; } = "";

    /// <summary>
    /// 重量（kg）
    /// </summary>
    [Required(ErrorMessage = "重量を入力してください")]
    [Range(0.1, 1000, ErrorMessage = "重量は0.1〜1000kgで入力してください")]
    public double? Weight { get; set; }

    /// <summary>
    /// 回数
    /// </summary>
    [Required(ErrorMessage = "回数を入力してください")]
    [Range(1, 1000, ErrorMessage = "回数は1〜1000回で入力してください")]
    public int? Reps { get; set; }

    /// <summary>
    /// 実施日（初期値は今日）
    /// </summary>
    [Required(ErrorMessage = "実施日を入力してください")]
    public DateOnly? PerformedOn { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    #endregion
}