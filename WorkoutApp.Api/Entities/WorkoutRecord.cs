namespace WorkoutApp.Api.Entities;

/// <summary>
/// トレーニング記録（WorkoutRecords テーブルの1行）
/// ※「ある日に、ある種目をやった」を表し、セットは WorkoutRecordSet に持つ
/// </summary>
public class WorkoutRecord
{
    #region プロパティ

    /// <summary>
    /// 記録ID（自動採番。同じ日の並び順 = 登録順にも使う）
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// 実施日
    /// </summary>
    public DateOnly Date { get; set; }

    /// <summary>
    /// 種目ID（外部キー）
    /// </summary>
    public int ExerciseId { get; set; }

    /// <summary>
    /// 種目（ナビゲーション。種目名・区分・部位はここからたどる）
    /// </summary>
    public Exercise Exercise { get; set; } = null!;

    /// <summary>
    /// この記録の参考URL（追加時は種目のURLが入る）
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// この記録だけのメモ（追加時は空）
    /// </summary>
    public string? Memo { get; set; }

    /// <summary>
    /// セットの一覧（ナビゲーション）
    /// </summary>
    public List<WorkoutRecordSet> Sets { get; set; } = [];

    #endregion
}
