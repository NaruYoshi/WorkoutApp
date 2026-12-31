namespace WorkoutApp.Api.Entities;

/// <summary>
/// 種目の初期値の1セット（ExerciseDefaultSets テーブルの1行）
/// ※その種目を初めて記録するときは、このセットを元に記録のセットを作る
/// </summary>
public class ExerciseDefaultSet : ISetRow
{
    #region プロパティ

    /// <summary>
    /// セットID（自動採番）
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// 種目ID（外部キー）
    /// </summary>
    public int ExerciseId { get; set; }

    /// <summary>
    /// 何セット目かを表す数字（1セット目なら 1）
    /// ※同じ種目の中に同じ番号は2つ作れない（一意索引）
    /// </summary>
    public int SetNumber { get; set; }

    /// <summary>
    /// 回数（1〜1000）
    /// </summary>
    public int Reps { get; set; }

    /// <summary>
    /// 重量（kg、自重の種目は null 可）
    /// </summary>
    public double? Weight { get; set; }

    #endregion
}
