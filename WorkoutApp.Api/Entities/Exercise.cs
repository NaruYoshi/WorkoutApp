using WorkoutApp.Shared.Enums;

namespace WorkoutApp.Api.Entities;

/// <summary>
/// 種目（Exercise テーブルの1行）
/// ※記録はこの種目を ExerciseId でたどり、種目名・区分・部位はここの値を使う
/// </summary>
public class Exercise
{
    #region プロパティ

    /// <summary>
    /// 種目ID（自動採番）
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// 持ち主のユーザーID（AspNetUsers.Id への外部キー）
    /// ※ログイン機能を入れる前の種目は null。起動時に持ち主を設定（OrphanDataClaimer）
    /// </summary>
    public string? UserId { get; set; }

    /// <summary>
    /// 種目名（1〜50文字）
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// 区分（DBには "Machine" などの文字列で保存）
    /// </summary>
    public Category Category { get; set; }

    /// <summary>
    /// 部位（DBには "Chest" などの文字列で保存）
    /// </summary>
    public BodyPart BodyPart { get; set; }

    /// <summary>
    /// 初めて記録を追加したときのセット（ナビゲーション。件数がセット数で、1〜10件）
    /// </summary>
    public List<ExerciseDefaultSet> DefaultSets { get; set; } = [];

    /// <summary>
    /// 参考URL（記録を追加したときの初期値にもなる）
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// 種目のメモ
    /// </summary>
    public string? Memo { get; set; }

    /// <summary>
    /// 削除済みかどうか（論理削除）
    /// ※過去の記録からたどれるよう、削除しても行は残す
    /// </summary>
    public bool IsDeleted { get; set; }

    #endregion
}
