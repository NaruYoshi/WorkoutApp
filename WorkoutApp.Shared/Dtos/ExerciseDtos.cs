using System.ComponentModel.DataAnnotations;
using WorkoutApp.Shared.Enums;
using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Shared.Dtos;

#region レスポンス

/// <summary>
/// 種目の情報（APIが返す形）
/// </summary>
/// <param name="Id">種目ID</param>
/// <param name="Name">種目名</param>
/// <param name="Category">区分</param>
/// <param name="BodyPart">部位</param>
/// <param name="Url">参考URL</param>
/// <param name="Memo">種目のメモ</param>
/// <param name="DefaultSets">初めて記録を追加したときのセット（セット数ぶん、SetNumber の順）</param>
public record ExerciseResponse(
    int Id,
    string Name,
    Category Category,
    BodyPart BodyPart,
    string? Url,
    string? Memo,
    IReadOnlyList<SetResponse> DefaultSets);

#endregion

#region リクエスト

/// <summary>
/// 種目の登録・更新で受け取る内容
/// ※画面のフォームにもそのままつなげるため、{ get; set; } のクラスにする
/// </summary>
public class SaveExerciseRequest : IValidatableObject
{
    #region プロパティ

    /// <summary>
    /// 種目名
    /// </summary>
    [Required(ErrorMessage = "トレーニング名を入力してください")]
    [StringLength(WorkoutLimits.NameMaxLength, ErrorMessage = "トレーニング名は{1}文字以内で入力してください")]
    public string Name { get; set; } = "";

    /// <summary>
    /// 区分
    /// ※未選択を判定できるよう null 許容にする
    /// </summary>
    [Required(ErrorMessage = "区分を選んでください")]
    [EnumDataType(typeof(Category), ErrorMessage = "区分が正しくありません")]
    public Category? Category { get; set; }

    /// <summary>
    /// 部位
    /// </summary>
    [Required(ErrorMessage = "部位を選んでください")]
    [EnumDataType(typeof(BodyPart), ErrorMessage = "部位が正しくありません")]
    public BodyPart? BodyPart { get; set; }

    /// <summary>
    /// 参考URL（任意）
    /// </summary>
    [StringLength(WorkoutLimits.UrlMaxLength, ErrorMessage = "URLは{1}文字以内で入力してください")]
    [HttpUrl]
    public string? Url { get; set; }

    /// <summary>
    /// 種目のメモ（任意）
    /// </summary>
    [StringLength(WorkoutLimits.MemoMaxLength, ErrorMessage = "メモは{1}文字以内で入力してください")]
    public string? Memo { get; set; }

    /// <summary>
    /// 初めて記録を追加したときのセット（1セット目から順に並べる。件数がセット数）
    /// </summary>
    public List<SetRequest> DefaultSets { get; set; } = [];

    #endregion

    #region 入力チェック

    /// <summary>
    /// セットの一覧と、区分による重量の必須を確認
    /// ※各項目の属性チェックがすべて通ったあとに呼ばれる
    /// </summary>
    /// <param name="validationContext">チェック対象の情報</param>
    /// <returns>エラーの一覧（なければ空）</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // セットの件数・番号・各セットの値
        var errors = SetListValidation.Validate(DefaultSets, nameof(DefaultSets)).ToList();

        // 自重以外の区分では、各セットの重量が必須
        if (Category is Enums.Category category)
        {
            errors.AddRange(SetListValidation.ValidateWeightRequired(DefaultSets, category, nameof(DefaultSets)));
        }

        return errors;
    }

    #endregion
}

#endregion
