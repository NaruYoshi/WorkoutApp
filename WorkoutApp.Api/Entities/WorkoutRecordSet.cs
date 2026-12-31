namespace WorkoutApp.Api.Entities;

/// <summary>
/// 記録の1セット（WorkoutRecordSets テーブルの1行）
/// </summary>
public class WorkoutRecordSet : ISetRow
{
    #region プロパティ

    /// <summary>
    /// セットID（自動採番）
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// 記録ID（外部キー。記録を消すとセットも一緒に消える）
    /// </summary>
    public int WorkoutRecordId { get; set; }

    /// <summary>
    /// 何セット目かを表す数字（1セット目なら 1）
    /// ※同じ記録の中に同じ番号は2つ作れない（一意索引）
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
