namespace WorkoutApp.Api.Entities;

/// <summary>
/// 1セットの値を持つ行（記録のセット・種目の初期値のセットで共通）
/// ※SetNumber で突き合わせて更新する処理（SetSync）を共通にするため
/// </summary>
public interface ISetRow
{
    /// <summary>
    /// 何セット目かを表す数字（1セット目なら 1）
    /// </summary>
    int SetNumber { get; set; }

    /// <summary>
    /// 回数（1〜1000）
    /// </summary>
    int Reps { get; set; }

    /// <summary>
    /// 重量（kg、自重の種目は null 可）
    /// </summary>
    double? Weight { get; set; }
}
