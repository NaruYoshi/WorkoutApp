namespace WorkoutApp.Shared.Dtos;

/// <summary>
/// 1セットの内容（APIが返す形）
/// ※記録のセットと、種目の初期値のセットで共通
/// </summary>
/// <param name="SetNumber">何セット目かを表す数字（1セット目なら 1）</param>
/// <param name="Reps">回数</param>
/// <param name="Weight">重量（kg、自重の種目は null 可）</param>
public record SetResponse(int SetNumber, int Reps, double? Weight);

/// <summary>
/// 1セットの内容（APIが受け取る形）
/// ※記録のセットと、種目の初期値のセットで共通
/// ※値の確認は親の DTO の Validate から SetListValidation でまとめて行う
/// </summary>
public class SetRequest
{
    /// <summary>
    /// 何セット目かを表す数字（1セット目なら 1）
    /// </summary>
    public int SetNumber { get; set; }

    /// <summary>
    /// 回数
    /// </summary>
    public int? Reps { get; set; }

    /// <summary>
    /// 重量（kg、自重の種目は空欄可）
    /// </summary>
    public double? Weight { get; set; }
}
