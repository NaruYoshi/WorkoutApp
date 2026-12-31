using System.ComponentModel.DataAnnotations;
using WorkoutApp.Shared.Enums;
using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Shared.Dtos;

#region レスポンス

/// <summary>
/// その日の記録一覧の1行（APIが返す形）
/// </summary>
/// <param name="Id">記録ID</param>
/// <param name="ExerciseName">種目名（種目の今の名前）</param>
/// <param name="Category">区分（種目のもの）</param>
/// <param name="BodyPart">部位（種目のもの）</param>
/// <param name="SetCount">セット数</param>
public record RecordSummaryResponse(
    int Id,
    string ExerciseName,
    Category Category,
    BodyPart BodyPart,
    int SetCount);

/// <summary>
/// 記録1件の詳細（APIが返す形）
/// </summary>
/// <param name="Id">記録ID</param>
/// <param name="Date">実施日</param>
/// <param name="ExerciseId">種目ID</param>
/// <param name="ExerciseName">種目名（種目の今の名前）</param>
/// <param name="Category">区分（種目のもの）</param>
/// <param name="BodyPart">部位（種目のもの）</param>
/// <param name="Url">この記録の参考URL</param>
/// <param name="Memo">この記録だけのメモ</param>
/// <param name="ExerciseMemo">種目のメモ（表示のみ）</param>
/// <param name="Sets">セットの一覧（SetNumber の順）</param>
public record RecordDetailResponse(
    int Id,
    DateOnly Date,
    int ExerciseId,
    string ExerciseName,
    Category Category,
    BodyPart BodyPart,
    string? Url,
    string? Memo,
    string? ExerciseMemo,
    IReadOnlyList<SetResponse> Sets);

#endregion

#region リクエスト

/// <summary>
/// 記録の追加で受け取る内容
/// ※セットは前回の記録（なければ種目の初期値）から作るため、日付と種目だけを受け取る
/// </summary>
public class CreateRecordRequest
{
    /// <summary>
    /// 実施日
    /// </summary>
    [Required(ErrorMessage = "日付を指定してください")]
    public DateOnly? Date { get; set; }

    /// <summary>
    /// 種目ID
    /// </summary>
    [Required(ErrorMessage = "種目を指定してください")]
    public int? ExerciseId { get; set; }
}

/// <summary>
/// 記録の更新で受け取る内容（記録とセットをまとめて置き換え）
/// ※区分・部位は種目のものを使うため送らない
/// </summary>
public class UpdateRecordRequest : IValidatableObject
{
    #region プロパティ

    /// <summary>
    /// この記録の参考URL（任意）
    /// </summary>
    [StringLength(WorkoutLimits.UrlMaxLength, ErrorMessage = "URLは{1}文字以内で入力してください")]
    [HttpUrl]
    public string? Url { get; set; }

    /// <summary>
    /// この記録だけのメモ（任意）
    /// </summary>
    [StringLength(WorkoutLimits.MemoMaxLength, ErrorMessage = "メモは{1}文字以内で入力してください")]
    public string? Memo { get; set; }

    /// <summary>
    /// セットの一覧（1セット目から順に並べる）
    /// </summary>
    public List<SetRequest> Sets { get; set; } = [];

    #endregion

    #region 入力チェック

    /// <summary>
    /// セットの件数・番号・各セットの値をまとめて確認
    /// ※重量の必須はリクエストに区分がないため、ここでは確認しない（HasMissingWeight を使う）
    /// </summary>
    /// <param name="validationContext">チェック対象の情報</param>
    /// <returns>エラーの一覧（なければ空）</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        return SetListValidation.Validate(Sets, nameof(Sets));
    }

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 種目の区分から見て、重量が空のセットがあるかどうかを判定
    /// ※リクエストに区分がないため、API（サービス）と画面がそれぞれ種目の区分を渡して使う
    /// </summary>
    /// <param name="category">記録の種目の区分</param>
    /// <returns>自重以外の種目で重量が空のセットがあれば true</returns>
    public bool HasMissingWeight(Category category)
    {
        return SetListValidation.HasMissingWeight(Sets, category);
    }

    #endregion
}

#endregion
