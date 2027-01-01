using System.ComponentModel.DataAnnotations;
using WorkoutApp.Shared.Validation;

namespace WorkoutApp.Shared.Dtos;

#region 画面の入力フォーム

/// <summary>
/// ⑦ ログインの入力内容
/// </summary>
public class LoginForm
{
    #region プロパティ

    /// <summary>
    /// メールアドレス
    /// </summary>
    [Required(ErrorMessage = "メールアドレスを入力してください")]
    [EmailAddress(ErrorMessage = AccountRules.InvalidEmailMessage)]
    public string Email { get; set; } = "";

    /// <summary>
    /// パスワード
    /// </summary>
    [Required(ErrorMessage = "パスワードを入力してください")]
    public string Password { get; set; } = "";

    #endregion
}

/// <summary>
/// ⑧ 新規登録の入力内容
/// ※パスワードのルールは API（Identity）と同じ AccountRules で確認
/// </summary>
public class RegisterForm : IValidatableObject
{
    #region プロパティ

    /// <summary>
    /// メールアドレス
    /// </summary>
    [Required(ErrorMessage = "メールアドレスを入力してください")]
    [EmailAddress(ErrorMessage = AccountRules.InvalidEmailMessage)]
    [StringLength(AccountRules.EmailMaxLength, ErrorMessage = "メールアドレスは{1}文字以内で入力してください")]
    public string Email { get; set; } = "";

    /// <summary>
    /// パスワード
    /// </summary>
    [Required(ErrorMessage = "パスワードを入力してください")]
    [StringLength(AccountRules.PasswordMaxLength, ErrorMessage = "パスワードは{1}文字以内で入力してください")]
    public string Password { get; set; } = "";

    /// <summary>
    /// パスワード（確認用）
    /// </summary>
    [Required(ErrorMessage = "確認用のパスワードを入力してください")]
    [Compare(nameof(Password), ErrorMessage = "パスワードが一致しません")]
    public string ConfirmPassword { get; set; } = "";

    #endregion

    #region 入力チェック

    /// <summary>
    /// パスワードのルール（文字数・英字・数字）を確認
    /// </summary>
    /// <param name="validationContext">入力チェックの情報</param>
    /// <returns>エラーの一覧</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // 未入力は [Required] のメッセージだけにする
        if (string.IsNullOrEmpty(Password))
        {
            yield break;
        }

        foreach (string message in AccountRules.CheckPassword(Password))
        {
            yield return new ValidationResult(message, [nameof(Password)]);
        }
    }

    #endregion
}

#endregion
