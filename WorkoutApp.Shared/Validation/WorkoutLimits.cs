namespace WorkoutApp.Shared.Validation;

/// <summary>
/// 入力できる値の上限・下限
/// ※入力チェック（DTO）・DB設定・画面の選択肢で同じ値を使うため1か所に集約
/// </summary>
public static class WorkoutLimits
{
    #region 文字数

    /// <summary>
    /// 種目名の最大文字数
    /// </summary>
    public const int NameMaxLength = 50;

    /// <summary>
    /// URLの最大文字数
    /// </summary>
    public const int UrlMaxLength = 2000;

    /// <summary>
    /// メモの最大文字数
    /// </summary>
    public const int MemoMaxLength = 500;

    #endregion

    #region 数値

    /// <summary>
    /// セット数の最小値
    /// </summary>
    public const int MinSetCount = 1;

    /// <summary>
    /// セット数の最大値（1種目で10セットまで）
    /// </summary>
    public const int MaxSetCount = 10;

    /// <summary>
    /// 回数の最小値
    /// </summary>
    public const int MinReps = 1;

    /// <summary>
    /// 回数の最大値
    /// </summary>
    public const int MaxReps = 1000;

    /// <summary>
    /// 重量（kg）の最小値
    /// </summary>
    public const double MinWeight = 0.1;

    /// <summary>
    /// 重量（kg）の最大値
    /// </summary>
    public const double MaxWeight = 1000;

    #endregion
}
